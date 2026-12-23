using System.Security.Cryptography;
using LocalCashbook.Core.Contracts;
using LocalCashbook.Core.Storage;
using Microsoft.Data.Sqlite;

namespace LocalCashbook.Core.Tests.Storage;

/// <summary>The rules that the database keeps even when the code above it is wrong.</summary>
public sealed class SchemaTests : IDisposable
{
    // The worked example from the requirements document.
    private const string Example =
        """
        INSERT INTO transactions (id, date, type, amount, wallet_id, to_wallet_id, category_id, note, fee_of) VALUES
          (1, '2027-01-01', 'income',   5000000, 1, NULL, $gaji,    'Gaji',           NULL),
          (2, '2027-01-02', 'transfer',  300000, 1, 2,    NULL,     'Isi e-wallet',   NULL),
          (3, '2027-01-02', 'expense',     1000, 1, NULL, $admin,   'Biaya transfer', 2),
          (4, '2027-01-03', 'expense',    45000, 2, NULL, $makan,   'Makan',          NULL),
          (5, '2027-01-05', 'expense',  1200000, 1, NULL, $tinggal, 'Sewa kamar',     NULL),
          (6, '2027-01-06', 'expense',    50000, 3, NULL, $jalan,   'Bensin',         NULL)
        """;

    private readonly TemporaryFolder _folder = new();
    private readonly SqliteConnection _connection;

    public SchemaTests()
    {
        _connection = LedgerFile.Create(_folder.Data.PathOf("ledger-1.db"), RandomNumberGenerator.GetBytes(WrappedKey.DataKeyLength));
        Migrations.Apply(_connection);
        StartingData.Insert(
            _connection,
            [new("Bank", WalletKind.Bank, 2_000_000), new("E-wallet", WalletKind.Ewallet, 0), new("Tunai", WalletKind.Cash, 200_000)]);
        _connection.Execute(
            Example,
            ("$gaji", Category("Gaji", "income")),
            ("$admin", Category("Biaya admin", "expense")),
            ("$makan", Category("Makan", "expense")),
            ("$tinggal", Category("Tempat tinggal", "expense")),
            ("$jalan", Category("Transportasi", "expense")));
    }

    private IEnumerable<long> Balances => _connection.Query("SELECT balance FROM wallet_balances ORDER BY id", row => row.GetInt64(0));

    public void Dispose()
    {
        _connection.Dispose();
        _folder.Dispose();
    }

    [Fact]
    public void Balances_match_the_worked_example() => Assert.Equal([5_499_000, 255_000, 150_000], Balances);

    [Fact]
    public void A_transfer_and_its_fee_are_deleted_and_restored_together()
    {
        _connection.Execute("UPDATE transactions SET deleted_at = '2027-01-08' WHERE id = 2 OR fee_of = 2");
        Assert.Equal([5_800_000, -45_000, 150_000], Balances);

        _connection.Execute("UPDATE transactions SET deleted_at = NULL WHERE id = 2 OR fee_of = 2");
        Assert.Equal([5_499_000, 255_000, 150_000], Balances);

        _connection.Execute("DELETE FROM transactions WHERE id = 2");
        Assert.Equal(0, _connection.Number("SELECT count(*) FROM transactions WHERE id = 3"));
    }

    [Theory]
    [InlineData("a zero amount", "('2027-01-07', 'expense', 0, 1, NULL, 1)")]
    [InlineData("an amount with a fraction", "('2027-01-07', 'expense', 10.5, 1, NULL, 1)")]
    [InlineData("30 February", "('2027-02-30', 'expense', 5, 1, NULL, 1)")]
    [InlineData("a date in another format", "('7-1-2027', 'expense', 5, 1, NULL, 1)")]
    [InlineData("income in an expense category", "('2027-01-07', 'income', 5, 1, NULL, 1)")]
    [InlineData("an expense without a category", "('2027-01-07', 'expense', 5, 1, NULL, NULL)")]
    [InlineData("an unknown wallet", "('2027-01-07', 'expense', 5, 99, NULL, 1)")]
    [InlineData("a transfer to the same wallet", "('2027-01-07', 'transfer', 5, 1, 1, NULL)")]
    [InlineData("a transfer without a destination", "('2027-01-07', 'transfer', 5, 1, NULL, NULL)")]
    [InlineData("a transfer with a category", "('2027-01-07', 'transfer', 5, 1, 2, 1)")]
    public void The_database_refuses(string what, string values)
    {
        var error = Assert.Throws<SqliteException>(() => _connection.Execute(
            $"INSERT INTO transactions (date, type, amount, wallet_id, to_wallet_id, category_id) VALUES {values}"));
        Assert.True(error.SqliteErrorCode == SQLitePCL.raw.SQLITE_CONSTRAINT, $"{what}: {error.Message}");
    }

    [Theory]
    [InlineData("INSERT INTO wallets (name, kind) VALUES ('bank', 'bank')")]
    [InlineData("INSERT INTO categories (name, type) VALUES ('MAKAN', 'expense')")]
    [InlineData("DELETE FROM wallets WHERE id = 1")]
    [InlineData("DELETE FROM categories WHERE name = 'Makan'")]
    public void Names_stay_unique_and_used_rows_cannot_be_deleted(string sql) =>
        Assert.Throws<SqliteException>(() => _connection.Execute(sql));

    [Fact]
    public void Built_in_categories_match_the_requirements()
    {
        var names = _connection.Query(
            "SELECT name, type, is_system FROM categories ORDER BY id",
            row => $"{row.GetString(1)}{(row.GetBoolean(2) ? " system" : string.Empty)}: {row.GetString(0)}");

        Assert.Equal(
            [
                "expense: Makan", "expense: Transportasi", "expense: Tempat tinggal", "expense: Tagihan dan internet",
                "expense: Belanja", "expense: Kesehatan", "expense: Pendidikan", "expense: Hiburan", "expense: Sosial",
                "expense: Lainnya", "income: Gaji", "income: Proyek lepas", "income: Hadiah", "income: Lainnya",
                "expense system: Biaya admin", "expense system: Tidak tercatat", "income system: Tidak tercatat",
            ],
            names);
    }

    [Fact]
    public void Every_wallet_kind_can_be_stored()
    {
        foreach (var kind in Enum.GetValues<WalletKind>())
        {
            var text = WalletKindText.ToDatabase(kind);
            _connection.Execute("INSERT INTO wallets (name, kind) VALUES ($name, $kind)", ("$name", $"Dompet {kind}"), ("$kind", text));
            Assert.Equal(kind, WalletKindText.FromDatabase(text));
        }
    }

    private long Category(string name, string type) =>
        _connection.Number("SELECT id FROM categories WHERE name = $name AND type = $type", ("$name", name), ("$type", type));
}

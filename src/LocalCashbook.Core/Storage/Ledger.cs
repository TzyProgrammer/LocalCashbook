using System.Globalization;
using LocalCashbook.Core.Contracts;
using LocalCashbook.Core.Rules;
using Microsoft.Data.Sqlite;

namespace LocalCashbook.Core.Storage;

/// <summary>
/// The transactions. An admin fee is a line of its own that points at its transfer, and everything here treats
/// the two as one.
/// </summary>
public sealed class Ledger : ILedger
{
    private const string EntryColumns =
        """
        t.id, t.date, t.type, t.amount, t.wallet_id, t.to_wallet_id, t.category_id, t.note, t.fee_of,
        COALESCE((SELECT f.amount FROM transactions f WHERE f.fee_of = t.id), 0)
        """;

    /// <summary>What each transaction changed, seen from one wallet, or from all of them when $wallet is empty.</summary>
    private const string Changes =
        """
        WITH changes AS (
          SELECT *, CASE
              WHEN type = 'income' THEN amount
              WHEN type = 'expense' THEN -amount
              WHEN $wallet IS NULL THEN 0
              WHEN to_wallet_id = $wallet THEN amount
              ELSE -amount
            END AS change
          FROM transactions
          WHERE deleted_at IS NULL AND date <= $to AND ($wallet IS NULL OR $wallet IN (wallet_id, to_wallet_id))
        )
        """;

    /// <summary>What has been in the trash long enough. A fee follows its transfer by itself.</summary>
    private const string Expired = "fee_of IS NULL AND date(deleted_at, $kept) <= $today";

    private static readonly string Kept = string.Create(CultureInfo.InvariantCulture, $"+{DeletedEntry.DaysKept} days");

    private readonly LedgerStore _store;
    private readonly TimeProvider _time;
    private Action<SqliteConnection>? _undo;

    public Ledger(LedgerStore store, TimeProvider? time = null)
    {
        ArgumentNullException.ThrowIfNull(store);
        _store = store;
        _time = time ?? TimeProvider.System;

        // The old amounts and notes in it must not stay in memory after locking.
        store.StateChanged += (_, _) => _undo = null;
    }

    public Task<LedgerPage> GetAsync(LedgerFilter filter)
    {
        ArgumentNullException.ThrowIfNull(filter);
        return _store.QueryAsync(connection => GetPage(connection, filter));
    }

    public Task<Entry> GetEntryAsync(long id) => _store.QueryAsync(connection => Find(connection, id));

    public Task<long?> GetLastWalletAsync() => _store.QueryAsync<long?>(connection => connection.Query(
        "SELECT wallet_id FROM transactions WHERE deleted_at IS NULL AND type <> 'transfer' AND fee_of IS NULL ORDER BY id DESC LIMIT 1",
        row => row.GetInt64(0)) is [var wallet] ? wallet : null);

    public Task<Outcome<Entry>> AddAsync(NewEntry entry) => ChangeAsync(
        connection => FindProblem(connection, entry, currentCategory: null),
        connection => Add(connection, ToEntry(entry)));

    public Task<Outcome<Entry>> AddTransferAsync(NewTransfer transfer) => ChangeAsync(
        _ => FindProblem(transfer),
        connection => Add(connection, ToEntry(transfer)));

    public Task<Outcome<Entry>> UpdateAsync(long id, NewEntry entry) => ChangeAsync(
        connection => FindProblem(connection, entry, Find(connection, id).CategoryId),
        connection => Replace(connection, ToEntry(entry) with { Id = id }));

    public Task<Outcome<Entry>> UpdateTransferAsync(long id, NewTransfer transfer) => ChangeAsync(
        _ => FindProblem(transfer),
        connection => Replace(connection, ToEntry(transfer) with { Id = id }));

    public Task DeleteAsync(long id) => ChangeAsync(
        _ => null,
        connection =>
        {
            var entry = Find(connection, id);
            var main = entry.FeeOf ?? entry.Id;
            SetDeletedAt(connection, main, TextOf(_time.GetLocalNow()));
            return (main, c => SetDeletedAt(c, main, null));
        });

    public Task<IReadOnlyList<DeletedEntry>> GetTrashAsync() => _store.QueryAsync<IReadOnlyList<DeletedEntry>>(connection => connection.Query(
        $"""
        SELECT {EntryColumns}, date(t.deleted_at, $kept)
        FROM transactions t
        WHERE t.deleted_at IS NOT NULL AND t.fee_of IS NULL
        ORDER BY t.deleted_at DESC, t.id DESC
        """,
        row => new DeletedEntry(ReadEntry(row), row.GetFieldValue<DateOnly>(10)),
        ("$kept", Kept)));

    public Task RestoreAsync(long id) => _store.ChangeAsync(connection => SetDeletedAt(connection, id, null));

    public async Task ClearTrashAsync()
    {
        (string, object?)[] now = [("$kept", Kept), ("$today", _time.Today())];
        if (await _store.QueryAsync(connection => connection.Number($"SELECT count(*) FROM transactions WHERE {Expired}", now)) > 0)
        {
            await _store.ChangeAsync(connection => connection.Execute($"DELETE FROM transactions WHERE {Expired}", now));
        }
    }

    public async Task UndoAsync()
    {
        if (_undo is { } undo)
        {
            await _store.ChangeAsync(connection =>
            {
                undo(connection);
                return true;
            });
            _undo = null;
        }
    }

    private static LedgerPage GetPage(SqliteConnection connection, LedgerFilter filter)
    {
        var (search, words) = SearchWords.ToSql(filter.Search);
        (string, object?)[] scope = [("$wallet", filter.WalletId), ("$to", filter.Period.To)];

        var opening = connection.Number(
            "SELECT COALESCE(SUM(opening_balance), 0) FROM wallets WHERE $wallet IS NULL OR id = $wallet",
            ("$wallet", filter.WalletId));
        var balance = opening + connection.Number($"{Changes} SELECT COALESCE(SUM(change), 0) FROM changes", scope);

        // The balance after each line counts every earlier transaction, also the ones that the filter hides.
        var rows = connection.Query(
            $"""
            {Changes},
            lines AS (
              SELECT c.*, SUM(c.change) OVER (ORDER BY c.date, COALESCE(c.fee_of, c.id), c.id) AS balance,
                     concat_ws(char(10), c.note, COALESCE(k.name, 'Transfer'), w.name, o.name) AS words
              FROM changes c
              JOIN wallets w ON w.id = c.wallet_id
              LEFT JOIN wallets o ON o.id = c.to_wallet_id
              LEFT JOIN categories k ON k.id = c.category_id
            )
            SELECT {EntryColumns}, t.balance
            FROM lines t
            WHERE date >= $from AND ($type IS NULL OR type = $type) AND {search}
            ORDER BY date DESC, COALESCE(fee_of, id) DESC, id DESC
            """,
            row => new LedgerRow(ReadEntry(row), opening + row.GetInt64(10)),
            [.. scope, ("$from", filter.Period.From), ("$type", filter.Type is { } type ? EntryTypeText.ToDatabase(type) : null), .. words]);

        return new LedgerPage(rows, Sum(rows, EntryType.Income), Sum(rows, EntryType.Expense), balance);
    }

    private static long Sum(List<LedgerRow> rows, EntryType type) =>
        rows.Where(row => row.Entry.Type == type).Sum(row => row.Entry.Amount);

    private static Entry Find(SqliteConnection connection, long id) =>
        connection.Query($"SELECT {EntryColumns} FROM transactions t WHERE t.id = $id", ReadEntry, ("$id", id)).Single();

    private static Entry ReadEntry(SqliteDataReader row)
    {
        return new Entry(
            row.GetInt64(0),
            row.GetFieldValue<DateOnly>(1),
            EntryTypeText.FromDatabase(row.GetString(2)),
            row.GetInt64(3),
            row.GetInt64(4),
            NumberOrNull(5),
            NumberOrNull(6),
            row.GetString(7),
            NumberOrNull(8),
            row.GetInt64(9));

        long? NumberOrNull(int column) => row.IsDBNull(column) ? null : row.GetInt64(column);
    }

    private static Entry ToEntry(NewEntry entry) =>
        new(0, entry.Date, entry.Type, entry.Amount, entry.WalletId, null, entry.CategoryId, entry.Note.Trim(), null, 0);

    private static Entry ToEntry(NewTransfer transfer) =>
        new(0, transfer.Date, EntryType.Transfer, transfer.Amount, transfer.FromWalletId, transfer.ToWalletId, null, transfer.Note.Trim(), null, transfer.Fee);

    internal static (long Id, Action<SqliteConnection> Undo) Add(SqliteConnection connection, Entry entry)
    {
        var id = connection.Number(
            """
            INSERT INTO transactions (date, type, amount, wallet_id, to_wallet_id, category_id, note)
            VALUES ($date, $type, $amount, $wallet, $to, $category, $note)
            RETURNING id
            """,
            ValuesOf(entry));
        SaveFee(connection, entry with { Id = id });
        return (id, c => c.Execute("DELETE FROM transactions WHERE id = $id", ("$id", id)));
    }

    private static (long Id, Action<SqliteConnection> Undo) Replace(SqliteConnection connection, Entry entry)
    {
        var before = Find(connection, entry.Id);
        Write(connection, entry);
        return (entry.Id, c => Write(c, before));
    }

    private static void Write(SqliteConnection connection, Entry entry)
    {
        connection.Execute(
            """
            UPDATE transactions
            SET date = $date, type = $type, amount = $amount, wallet_id = $wallet, to_wallet_id = $to, category_id = $category, note = $note
            WHERE id = $id
            """,
            [.. ValuesOf(entry), ("$id", entry.Id)]);
        SaveFee(connection, entry);
    }

    private static (string, object?)[] ValuesOf(Entry entry) =>
    [
        ("$date", entry.Date),
        ("$type", EntryTypeText.ToDatabase(entry.Type)),
        ("$amount", entry.Amount),
        ("$wallet", entry.WalletId),
        ("$to", entry.ToWalletId),
        ("$category", entry.CategoryId),
        ("$note", entry.Note),
    ];

    /// <summary>Makes the line with the admin fee match its transfer: added, changed, or removed.</summary>
    private static void SaveFee(SqliteConnection connection, Entry transfer)
    {
        if (transfer.Fee == 0)
        {
            connection.Execute("DELETE FROM transactions WHERE fee_of = $id", ("$id", transfer.Id));
            return;
        }

        (string, object?)[] fee = [("$id", transfer.Id), ("$date", transfer.Date), ("$amount", transfer.Fee), ("$wallet", transfer.WalletId)];
        if (connection.Execute("UPDATE transactions SET date = $date, amount = $amount, wallet_id = $wallet WHERE fee_of = $id", fee) == 0)
        {
            connection.Execute(
                """
                INSERT INTO transactions (date, type, amount, wallet_id, category_id, note, fee_of)
                SELECT $date, 'expense', $amount, $wallet, id, $note, $id
                FROM categories WHERE is_system AND name IN ($category, $translated) AND type = 'expense'
                """,
                [.. fee, ("$note", StartingData.FeeNote), ("$category", StartingData.FeeCategory.Indonesian), ("$translated", StartingData.FeeCategory.English)]);
        }
    }

    /// <param name="time">From <see cref="TextOf"/>, or <see langword="null"/> to take it out of the trash.</param>
    internal static int SetDeletedAt(SqliteConnection connection, long id, string? time) => connection.Execute(
        "UPDATE transactions SET deleted_at = $time WHERE id = $id OR fee_of = $id", ("$time", time), ("$id", id));

    /// <param name="time">On the clock of the owner.</param>
    internal static string TextOf(DateTimeOffset time) => time.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);

    private Rejection? FindProblem(SqliteConnection connection, NewEntry entry, long? currentCategory)
    {
        if (entry.Date > _time.Today())
        {
            return Rejection.DateInFuture;
        }

        if (entry.Amount <= 0)
        {
            return Rejection.AmountNotPositive;
        }

        var categories = connection.Query(
            "SELECT type, archived FROM categories WHERE id = $id",
            row => (Type: EntryTypeText.FromDatabase(row.GetString(0)), IsArchived: row.GetBoolean(1)),
            ("$id", entry.CategoryId));
        return categories switch
        {
            [] => Rejection.CategoryMissing,
            [var category] when category.Type != entry.Type => Rejection.CategoryWrongType,

            // An old transaction may keep the archived category that it already has.
            [{ IsArchived: true }] when entry.CategoryId != currentCategory => Rejection.CategoryArchived,
            _ => null,
        };
    }

    private Rejection? FindProblem(NewTransfer transfer) => transfer switch
    {
        _ when transfer.Date > _time.Today() => Rejection.DateInFuture,
        { Amount: <= 0 } or { Fee: < 0 } => Rejection.AmountNotPositive,
        _ when transfer.FromWalletId == transfer.ToWalletId => Rejection.SameWallet,
        _ => null,
    };

    /// <summary>Saves a change, unless there is a problem with it, and remembers how to take it back.</summary>
    private async Task<Outcome<Entry>> ChangeAsync(
        Func<SqliteConnection, Rejection?> findProblem,
        Func<SqliteConnection, (long Id, Action<SqliteConnection> Undo)> change)
    {
        var (outcome, undo) = await _store.ChangeAsync<(Outcome<Entry>, Action<SqliteConnection>?)>(connection =>
        {
            if (findProblem(connection) is { } reason)
            {
                return (new(null, reason), null);
            }

            var (id, undo) = change(connection);
            return (new(Find(connection, id), null), undo);
        });

        if (undo is not null && _store.State == VaultState.Unlocked)
        {
            _undo = undo;
        }

        return outcome;
    }
}

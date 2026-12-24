using LocalCashbook.Core.Contracts;
using LocalCashbook.Core.Rules;
using Microsoft.Data.Sqlite;

namespace LocalCashbook.Core.Storage;

/// <summary>
/// Half a year of someone who does not exist, with a salary, a rented room, and a lot of noodles. The same day always
/// has the same transactions. They are something to read on the screen, so they are in Indonesian.
/// </summary>
internal static class SampleData
{
    // The numbers of the wallets below, in the same order.
    private const long Bank = 1;
    private const long Ewallet = 2;
    private const long Cash = 3;

    /// <summary>Together with the current one, these are the months that the dashboard compares.</summary>
    private const int MonthsBefore = 5;

    private const string Food = "Makan";
    private const string Transport = "Transportasi";
    private const string Bills = "Tagihan dan internet";
    private const string Shopping = "Belanja";
    private const string Health = "Kesehatan";
    private const string Education = "Pendidikan";
    private const string Fun = "Hiburan";
    private const string Social = "Sosial";
    private const string Freelance = "Proyek lepas";

    private static readonly Sample[] EveryMonth =
    [
        new(1, "Gaji", "Gaji", 5_000_000, Bank, EntryType.Income),
        new(2, string.Empty, "Isi e-wallet", 500_000, Bank, EntryType.Transfer, Ewallet, Fee: 1_000),
        new(5, "Tempat tinggal", "Sewa kamar", 1_200_000, Bank),
        new(8, string.Empty, "Tarik tunai", 350_000, Bank, EntryType.Transfer, Cash),
        new(10, Bills, "Internet rumah", 175_000, Bank),
        new(12, Bills, "Token listrik", 100_000, Ewallet),
        new(16, string.Empty, "Isi e-wallet", 500_000, Bank, EntryType.Transfer, Ewallet, Fee: 1_000),
        new(22, string.Empty, "Tarik tunai", 350_000, Bank, EntryType.Transfer, Cash),
    ];

    /// <summary>What makes one month different from the next. After six months, it starts again.</summary>
    private static readonly Sample[][] SomeMonths =
    [
        [new(6, Social, "Kondangan", 150_000, Cash), new(13, Health, "Periksa gigi", 250_000, Bank), new(19, Education, "Buku jaringan", 98_000, Ewallet), new(24, Fun, "Langganan musik", 55_000, Ewallet)],
        [new(9, Freelance, "Servis laptop", 350_000, Bank, EntryType.Income), new(14, Fun, "Bioskop", 45_000, Ewallet), new(23, Shopping, "Sepatu", 289_000, Bank)],
        [new(4, Health, "Obat flu", 38_500, Ewallet), new(7, Social, "Patungan kado", 50_000, Cash), new(13, Education, "Kursus daring", 320_000, Bank), new(18, Transport, "Parkir", 5_000, Cash)],
        [new(9, Freelance, "Pasang jaringan kantor", 850_000, Bank, EntryType.Income), new(11, Fun, "Main futsal", 35_000, Cash), new(20, Shopping, "Baju kerja", 215_000, Bank)],
        [new(6, Health, "Vitamin", 64_000, Ewallet), new(15, Transport, "Servis motor", 185_000, Bank), new(21, Social, "Sumbangan", 100_000, Cash)],
        [new(3, "Hadiah", "Hadiah lomba", 500_000, Bank, EntryType.Income), new(8, Fun, "Bioskop", 45_000, Ewallet), new(17, Shopping, "Panci dan wajan", 178_000, Bank)],
    ];

    private static readonly (string Note, long Amount)[] Meals =
    [
        ("Nasi padang", 25_000), ("Soto ayam", 20_000), ("Mi ayam", 18_000), ("Nasi goreng", 22_000), ("Kopi susu", 18_000), ("Gado-gado", 17_000),
        ("Ayam geprek", 20_000), ("Martabak", 35_000), ("Bakso", 20_000), ("Sarapan lontong", 15_000), ("Ikan bakar", 38_000),
    ];

    private static readonly long[] Groceries = [128_500, 143_000, 156_500, 137_000];

    public static IReadOnlyList<NewWallet> Wallets { get; } =
        [new("Bank", WalletKind.Bank, 2_000_000), new("E-wallet", WalletKind.Ewallet, 250_000), new("Tunai", WalletKind.Cash, 300_000)];

    public static void Insert(SqliteConnection connection, DateTimeOffset now)
    {
        var today = DateOnly.FromDateTime(now.DateTime);
        var categories = connection.Query(
            "SELECT name, type, id FROM categories",
            row => (Key: (row.GetString(0), EntryTypeText.FromDatabase(row.GetString(1))), Id: row.GetInt64(2))).ToDictionary(category => category.Key, category => category.Id);

        using var transaction = connection.BeginTransaction();
        for (var day = Period.MonthOf(today).From.AddMonths(-MonthsBefore); day <= today; day = day.AddDays(1))
        {
            foreach (var sample in On(day))
            {
                Add(sample, day);
            }

            if (day.DayOfWeek == DayOfWeek.Sunday)
            {
                connection.Execute(
                    "INSERT INTO balance_checks (wallet_id, checked_on, actual_balance) SELECT id, $day, balance FROM wallet_balances",
                    ("$day", day));
            }
        }

        // Something to find in the trash.
        foreach (var (daysAgo, meal) in ((int, int)[])[(9, 7), (2, 4)])
        {
            var id = Add(Meal(meal, Ewallet), today.AddDays(-daysAgo));
            Ledger.SetDeletedAt(connection, id, Ledger.TextOf(now.AddDays(-daysAgo)));
        }

        transaction.Commit();

        long Add(Sample sample, DateOnly day) => Ledger.Add(connection, new Entry(
            0,
            day,
            sample.Type,
            sample.Amount,
            sample.Wallet,
            sample.ToWallet,
            sample.Type == EntryType.Transfer ? null : categories[(sample.Category, sample.Type)],
            sample.Category == "Gaji" ? $"{sample.Note} {DateText.MonthName(day)}" : sample.Note,
            null,
            sample.Fee)).Id;
    }

    private static IEnumerable<Sample> On(DateOnly day)
    {
        // Counting the days since long ago gives a different menu every day, without any luck involved.
        var number = day.DayNumber;
        foreach (var sample in EveryMonth.Concat(SomeMonths[day.Month % SomeMonths.Length]).Where(sample => sample.Day == day.Day))
        {
            yield return sample;
        }

        yield return Meal(number * 3, number % 2 == 0 ? Ewallet : Cash);
        if (number % 5 < 3)
        {
            // Never the same as the other one, because the difference is always less than the length of the menu.
            yield return Meal((number * 3) + 1 + (number % (Meals.Length - 1)), Ewallet);
        }

        switch (day.DayOfWeek)
        {
            case DayOfWeek.Monday or DayOfWeek.Thursday:
                yield return new Sample(day.Day, Transport, "Bensin", number % 3 == 0 ? 35_000 : 30_000, Cash);
                break;
            case DayOfWeek.Saturday:
                yield return new Sample(day.Day, Shopping, "Belanja mingguan", Groceries[number / 7 % Groceries.Length], Bank);
                break;
        }
    }

    private static Sample Meal(int number, long wallet)
    {
        var (note, amount) = Meals[number % Meals.Length];
        return new Sample(0, Food, note, amount, wallet);
    }

    /// <param name="Day">The day of the month.</param>
    private sealed record Sample(
        int Day, string Category, string Note, long Amount, long Wallet, EntryType Type = EntryType.Expense, long? ToWallet = null, long Fee = 0);
}

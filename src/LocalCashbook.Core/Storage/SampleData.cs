using LocalCashbook.Core.Contracts;
using LocalCashbook.Core.Rules;
using Microsoft.Data.Sqlite;

namespace LocalCashbook.Core.Storage;

/// <summary>
/// Half a year of someone who does not exist, with a salary, a rented room, and a lot of noodles. The same day always
/// has the same transactions, whatever the language is.
/// </summary>
internal static class SampleData
{
    // The numbers of the wallets below, in the same order.
    private const long Bank = 1;
    private const long Ewallet = 2;
    private const long Cash = 3;

    /// <summary>Together with the current one, these are the months that the dashboard compares.</summary>
    private const int MonthsBefore = 5;

    private static readonly Sample[] EveryMonth =
    [
        new(1, StartingData.Salary, new("Gaji", "Salary"), 5_000_000, Bank, EntryType.Income),
        new(2, null, new("Isi e-wallet", "Top up e-wallet"), 500_000, Bank, EntryType.Transfer, Ewallet, Fee: 1_000),
        new(5, StartingData.Housing, new("Sewa kamar", "Room rent"), 1_200_000, Bank),
        new(8, null, new("Tarik tunai", "Cash withdrawal"), 350_000, Bank, EntryType.Transfer, Cash),
        new(10, StartingData.Bills, new("Internet rumah", "Home internet"), 175_000, Bank),
        new(12, StartingData.Bills, new("Token listrik", "Electricity"), 100_000, Ewallet),
        new(16, null, new("Isi e-wallet", "Top up e-wallet"), 500_000, Bank, EntryType.Transfer, Ewallet, Fee: 1_000),
        new(22, null, new("Tarik tunai", "Cash withdrawal"), 350_000, Bank, EntryType.Transfer, Cash),
    ];

    /// <summary>What makes one month different from the next. After six months, it starts again.</summary>
    private static readonly Sample[][] SomeMonths =
    [
        [
            new(6, StartingData.Social, new("Kondangan", "Wedding gift"), 150_000, Cash),
            new(13, StartingData.Health, new("Periksa gigi", "Dentist"), 250_000, Bank),
            new(19, StartingData.Education, new("Buku jaringan", "Networking book"), 98_000, Ewallet),
            new(24, StartingData.Fun, new("Langganan musik", "Music subscription"), 55_000, Ewallet),
        ],
        [
            new(9, StartingData.Freelance, new("Servis laptop", "Laptop repair"), 350_000, Bank, EntryType.Income),
            new(14, StartingData.Fun, new("Bioskop", "Cinema"), 45_000, Ewallet),
            new(23, StartingData.Shopping, new("Sepatu", "Shoes"), 289_000, Bank),
        ],
        [
            new(4, StartingData.Health, new("Obat flu", "Flu medicine"), 38_500, Ewallet),
            new(7, StartingData.Social, new("Patungan kado", "Shared present"), 50_000, Cash),
            new(13, StartingData.Education, new("Kursus daring", "Online course"), 320_000, Bank),
            new(18, StartingData.Transport, new("Parkir", "Parking"), 5_000, Cash),
        ],
        [
            new(9, StartingData.Freelance, new("Pasang jaringan kantor", "Office network setup"), 850_000, Bank, EntryType.Income),
            new(11, StartingData.Fun, new("Main futsal", "Futsal"), 35_000, Cash),
            new(20, StartingData.Shopping, new("Baju kerja", "Work clothes"), 215_000, Bank),
        ],
        [
            new(6, StartingData.Health, new("Vitamin", "Vitamins"), 64_000, Ewallet),
            new(15, StartingData.Transport, new("Servis motor", "Motorbike service"), 185_000, Bank),
            new(21, StartingData.Social, new("Sumbangan", "Donation"), 100_000, Cash),
        ],
        [
            new(3, StartingData.Gifts, new("Hadiah lomba", "Contest prize"), 500_000, Bank, EntryType.Income),
            new(8, StartingData.Fun, new("Bioskop", "Cinema"), 45_000, Ewallet),
            new(17, StartingData.Shopping, new("Panci dan wajan", "Pots and pans"), 178_000, Bank),
        ],
    ];

    private static readonly (BuiltInName Note, long Amount)[] Meals =
    [
        (new("Nasi padang", "Nasi padang"), 25_000), (new("Soto ayam", "Chicken soto"), 20_000), (new("Mi ayam", "Chicken noodles"), 18_000),
        (new("Nasi goreng", "Fried rice"), 22_000), (new("Kopi susu", "Milk coffee"), 18_000), (new("Gado-gado", "Gado-gado"), 17_000),
        (new("Ayam geprek", "Smashed fried chicken"), 20_000), (new("Martabak", "Martabak"), 35_000), (new("Bakso", "Meatball soup"), 20_000),
        (new("Sarapan lontong", "Rice cake breakfast"), 15_000), (new("Ikan bakar", "Grilled fish"), 38_000),
    ];

    private static readonly long[] Groceries = [128_500, 143_000, 156_500, 137_000];

    public static IReadOnlyList<NewWallet> Wallets =>
        [new("Bank", WalletKind.Bank, 2_000_000), new("E-wallet", WalletKind.Ewallet, 250_000), new(StartingData.Cash.Current, WalletKind.Cash, 300_000)];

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
            sample.Category is null ? null : categories[(sample.Category.Current, sample.Type)],
            sample.Category == StartingData.Salary ? $"{sample.Note.Current} {DateText.MonthName(day)}" : sample.Note.Current,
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
                yield return new Sample(day.Day, StartingData.Transport, new("Bensin", "Petrol"), number % 3 == 0 ? 35_000 : 30_000, Cash);
                break;
            case DayOfWeek.Saturday:
                yield return new Sample(day.Day, StartingData.Shopping, new("Belanja mingguan", "Weekly groceries"), Groceries[number / 7 % Groceries.Length], Bank);
                break;
        }
    }

    private static Sample Meal(int number, long wallet)
    {
        var (note, amount) = Meals[number % Meals.Length];
        return new Sample(0, StartingData.Food, note, amount, wallet);
    }

    /// <param name="Day">The day of the month.</param>
    /// <param name="Category">Empty for a transfer.</param>
    private sealed record Sample(
        int Day, BuiltInName? Category, BuiltInName Note, long Amount, long Wallet, EntryType Type = EntryType.Expense, long? ToWallet = null, long Fee = 0);
}

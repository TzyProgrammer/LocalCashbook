using System.Globalization;
using System.Text;
using LocalCashbook.Core.Contracts;
using LocalCashbook.Core.Rules;
using static LocalCashbook.Core.Rules.Languages;

namespace LocalCashbook.Core.Reporting;

/// <summary>
/// The words in a report. They are here instead of with the words of the screens, because the files and the
/// preview on the screen have to say the same.
/// </summary>
public static class ReportText
{
    public const string Unknown = "\u2013";

    private const int Five = 5;

    public static string Income => Say("Masuk", "Income");

    public static string Expense => Say("Keluar", "Expenses");

    public static string Difference => Say("Selisih", "Difference");

    public static string SavingsRate => Say("Rasio tabungan", "Savings rate");

    public static string AveragePerDay => Say("Rata-rata keluar per hari", "Average spent per day");

    public static string Overview => Say("Ringkasan", "Summary");

    public static string PerCategory => Say("Per kategori", "Per category");

    public static string Details => Say("Rincian", "Details");

    public static string ExpensePerCategory => Say("Pengeluaran per kategori", "Expenses per category");

    public static string IncomePerCategory => Say("Pemasukan per kategori", "Income per category");

    public static string NoExpense => Say("Tidak ada pengeluaran di periode ini.", "There are no expenses in this period.");

    public static string NoIncome => Say("Tidak ada pemasukan di periode ini.", "There is no income in this period.");

    public static string Date => Say("Tanggal", "Date");

    public static string Type => Say("Jenis", "Type");

    public static string Amount => Say("Nominal", "Amount");

    public static string Wallet => Say("Dompet", "Wallet");

    public static string Category => Say("Kategori", "Category");

    public static string Note => Say("Catatan", "Note");

    public static string Share => Say("Bagian", "Share");

    public static string Total => Say("Jumlah", "Total");

    public static string Title(Period period) => Say($"Laporan keuangan {Name(period)}", $"Financial report for {Name(period)}");

    /// <summary>LocalCashbook 2027-03, LocalCashbook 2027, or LocalCashbook 2027-01-25 sampai 2027-02-03.</summary>
    public static string FileName(Period period)
    {
        ArgumentNullException.ThrowIfNull(period);
        var days = period switch
        {
            { IsMonth: true } => period.From.ToString("yyyy-MM", CultureInfo.InvariantCulture),
            { IsYear: true } => period.From.ToString("yyyy", CultureInfo.InvariantCulture),
            _ => $"{Sortable(period.From)} {Say("sampai", "to")} {Sortable(period.To)}",
        };
        return $"LocalCashbook {days}";
    }

    /// <summary>1 Maret 2027 sampai 18 Maret 2027: exactly the days that were counted.</summary>
    public static string Days(Dashboard data)
    {
        ArgumentNullException.ThrowIfNull(data);
        return $"{DateText.Full(data.Period.From)} {Say("sampai", "to")} {DateText.Full(data.LastDay)}";
    }

    /// <summary>Pemasukan bulan ini Rp5.000.000 dan pengeluarannya Rp3.675.000. Sisanya Rp1.325.000, atau 26,5% dari pemasukan.</summary>
    public static string Summary(Dashboard data)
    {
        ArgumentNullException.ThrowIfNull(data);
        var (income, expense) = (AmountText.Rupiah(data.Totals.Income), AmountText.Rupiah(data.Totals.Expense));
        var when = data.Period switch
        {
            { IsMonth: true } => Say("bulan ini", "this month"),
            { IsYear: true } => Say("tahun ini", "this year"),
            _ => Say("di periode ini", "in this period"),
        };
        var text = (data.Totals.Income, data.Totals.Expense) switch
        {
            (0, 0) => Say($"tidak ada pemasukan maupun pengeluaran {when}.", $"there was no income and no spending {when}."),
            (0, _) => Say($"tidak ada pemasukan {when}. Pengeluarannya {expense}.", $"there was no income {when}. The expenses were {expense}."),
            (_, 0) => Say($"pemasukan {when} {income}, dan tidak ada pengeluaran.", $"the income {when} was {income}, and there were no expenses."),
            _ => Say(
                $"pemasukan {when} {income} dan pengeluarannya {expense}. {DescribeRest(data.Totals)}",
                $"the income {when} was {income} and the expenses were {expense}. {DescribeRest(data.Totals)}"),
        };
        var until = DateText.DateAndMonth(data.LastDay);
        return Capitalize(data.LastDay < data.Period.To ? Say($"sampai {until}, {text}", $"up to {until}, {text}") : text);
    }

    /// <summary>Dibanding Februari, pemasukan sama dan pengeluaran turun 5,2% (Rp200.000).</summary>
    /// <returns><see langword="null"/> when nothing was recorded in the period before.</returns>
    public static IReadOnlyList<Phrase>? Comparison(Dashboard data)
    {
        ArgumentNullException.ThrowIfNull(data);
        if (data.Previous is not { } previous)
        {
            return null;
        }

        var earlier = DateText.Range(previous.Period, data.Period.To.Year);
        var income = Change(data.Totals.Income, previous.Totals.Income, isMoreBetter: true);
        var expense = Change(data.Totals.Expense, previous.Totals.Expense, isMoreBetter: false);
        return Say<IReadOnlyList<Phrase>>(
            [new($"Dibanding {earlier}, pemasukan "), .. income, new(" dan pengeluaran "), .. expense, new(".")],
            [new($"Compared with {earlier}, income is "), .. income, new(" and expenses are "), .. expense, new(".")]);
    }

    public static string LargestTitle(Dashboard data)
    {
        ArgumentNullException.ThrowIfNull(data);
        return data.Largest.Count == Five ? Say("Lima pengeluaran terbesar", "Five largest expenses") : Say("Pengeluaran terbesar", "Largest expenses");
    }

    public static string SavingsRateOf(Totals totals)
    {
        ArgumentNullException.ThrowIfNull(totals);
        return totals.SavingsRate is { } rate ? AmountText.Percent(rate) : Unknown;
    }

    public static string BalanceOn(DateOnly day) => Say($"Saldo {DateText.Full(day)}", $"Balance on {DateText.Full(day)}");

    public static string TypeOf(EntryType type) => type switch
    {
        EntryType.Income => Say("Masuk", "Income"),
        EntryType.Expense => Say("Keluar", "Expense"),
        _ => "Transfer",
    };

    /// <summary>Bank, or Bank ke E-wallet for a transfer.</summary>
    public static string WalletOf(ReportLine line)
    {
        ArgumentNullException.ThrowIfNull(line);
        return line.ToWallet is { } to ? Say($"{line.Wallet} ke {to}", $"{line.Wallet} to {to}") : line.Wallet;
    }

    public static string CategoryOf(ReportLine line)
    {
        ArgumentNullException.ThrowIfNull(line);
        return line.Category ?? TypeOf(EntryType.Transfer);
    }

    public static string MadeOn(DateOnly day) => Say($"Dibuat {DateText.Full(day)}", $"Made on {DateText.Full(day)}");

    public static string PageOf(int number, int count) =>
        Say(FormattableString.Invariant($"Halaman {number} dari {count}"), FormattableString.Invariant($"Page {number} of {count}"));

    /// <summary>Leaves out the invisible characters that may not occur in a file for Excel.</summary>
    internal static string Clean(string text) => string.Concat(text.EnumerateRunes().Where(rune => !Rune.IsControl(rune)));

    /// <summary>naik 17,0% (Rp850.000), or sama. Only the first words say whether it is good news.</summary>
    private static IEnumerable<Phrase> Change(long now, long before, bool isMoreBetter)
    {
        if (now == before)
        {
            return [new(Say("sama", "the same"))];
        }

        var direction = now > before ? Say("naik", "up") : Say("turun", "down");
        var difference = AmountText.Rupiah(Math.Abs(now - before));
        var trend = now > before == isMoreBetter ? Trend.Better : Trend.Worse;
        return before == 0
            ? [new($"{direction} {difference}", trend)]
            : [new($"{direction} {AmountText.Percent((decimal)Math.Abs(now - before) / before)}", trend), new($" ({difference})")];
    }

    private static string Name(Period period) => DateText.Range(period, knownYear: 0);

    private static string DescribeRest(Totals totals) => totals switch
    {
        { Difference: > 0 } => Say(
            $"Sisanya {AmountText.Rupiah(totals.Difference)}, atau {SavingsRateOf(totals)} dari pemasukan.",
            $"{AmountText.Rupiah(totals.Difference)} was left, or {SavingsRateOf(totals)} of the income."),
        { Difference: 0 } => Say("Keduanya sama, jadi tidak ada sisa.", "They are equal, so nothing was left."),
        _ => Say(
            $"Pengeluarannya lebih besar {AmountText.Rupiah(-totals.Difference)}.",
            $"The expenses were {AmountText.Rupiah(-totals.Difference)} higher."),
    };

    private static string Sortable(DateOnly day) => day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    private static string Capitalize(string sentence) => char.ToUpperInvariant(sentence[0]) + sentence[1..];
}

using System.Globalization;
using System.Text;
using LocalCashbook.Core.Contracts;
using LocalCashbook.Core.Rules;

namespace LocalCashbook.Core.Reporting;

/// <summary>
/// The words in a report. They are here instead of with the words of the screens, because the files and the
/// preview on the screen have to say the same.
/// </summary>
public static class ReportText
{
    public const string Income = "Masuk";
    public const string Expense = "Keluar";
    public const string Difference = "Selisih";
    public const string SavingsRate = "Rasio tabungan";
    public const string AveragePerDay = "Rata-rata keluar per hari";
    public const string Unknown = "\u2013";

    public const string Overview = "Ringkasan";
    public const string PerCategory = "Per kategori";
    public const string Details = "Rincian";

    public const string ExpensePerCategory = "Pengeluaran per kategori";
    public const string IncomePerCategory = "Pemasukan per kategori";
    public const string NoExpense = "Tidak ada pengeluaran di periode ini.";
    public const string NoIncome = "Tidak ada pemasukan di periode ini.";

    public const string Date = "Tanggal";
    public const string Type = "Jenis";
    public const string Amount = "Nominal";
    public const string Wallet = "Dompet";
    public const string Category = "Kategori";
    public const string Note = "Catatan";
    public const string Share = "Bagian";
    public const string Total = "Jumlah";
    public const string Transfer = "Transfer";

    private const string Same = "sama";
    private const int Five = 5;

    public static string Title(Period period) => $"Laporan keuangan {Name(period)}";

    /// <summary>LocalCashbook 2027-03, LocalCashbook 2027, or LocalCashbook 2027-01-25 sampai 2027-02-03.</summary>
    public static string FileName(Period period)
    {
        ArgumentNullException.ThrowIfNull(period);
        var days = period switch
        {
            { IsMonth: true } => period.From.ToString("yyyy-MM", CultureInfo.InvariantCulture),
            { IsYear: true } => period.From.ToString("yyyy", CultureInfo.InvariantCulture),
            _ => $"{Sortable(period.From)} sampai {Sortable(period.To)}",
        };
        return $"LocalCashbook {days}";
    }

    /// <summary>1 Maret 2027 sampai 18 Maret 2027: exactly the days that were counted.</summary>
    public static string Days(Dashboard data)
    {
        ArgumentNullException.ThrowIfNull(data);
        return $"{DateText.Full(data.Period.From)} sampai {DateText.Full(data.LastDay)}";
    }

    /// <summary>Pemasukan bulan ini Rp5.000.000 dan pengeluarannya Rp3.675.000. Sisanya Rp1.325.000, atau 26,5% dari pemasukan.</summary>
    public static string Summary(Dashboard data)
    {
        ArgumentNullException.ThrowIfNull(data);
        var (income, expense) = data.Totals;
        var when = data.Period switch
        {
            { IsMonth: true } => "bulan ini",
            { IsYear: true } => "tahun ini",
            _ => "di periode ini",
        };
        var text = (income, expense) switch
        {
            (0, 0) => $"tidak ada pemasukan maupun pengeluaran {when}.",
            (0, _) => $"tidak ada pemasukan {when}. Pengeluarannya {AmountText.Rupiah(expense)}.",
            (_, 0) => $"pemasukan {when} {AmountText.Rupiah(income)}, dan tidak ada pengeluaran.",
            _ => $"pemasukan {when} {AmountText.Rupiah(income)} dan pengeluarannya {AmountText.Rupiah(expense)}. {DescribeRest(data.Totals)}",
        };
        return Capitalize(data.LastDay < data.Period.To ? $"sampai {DateText.DateAndMonth(data.LastDay)}, {text}" : text);
    }

    /// <summary>Dibanding Februari, pemasukan sama dan pengeluaran turun 5,2% (Rp200.000).</summary>
    /// <returns><see langword="null"/> when nothing was recorded in the period before.</returns>
    public static string? Comparison(Dashboard data)
    {
        ArgumentNullException.ThrowIfNull(data);
        return data.Previous is { } previous
            ? $"Dibanding {DateText.Range(previous.Period, data.Period.To.Year)}, pemasukan {Change(data.Totals.Income, previous.Totals.Income)} dan pengeluaran {Change(data.Totals.Expense, previous.Totals.Expense)}."
            : null;
    }

    /// <summary>naik 17,0% (Rp850.000), or sama</summary>
    public static string Change(long now, long before)
    {
        if (now == before)
        {
            return Same;
        }

        var difference = Math.Abs(now - before);
        var direction = now > before ? "naik" : "turun";
        return before == 0
            ? $"{direction} {AmountText.Rupiah(difference)}"
            : $"{direction} {AmountText.Percent((decimal)difference / before)} ({AmountText.Rupiah(difference)})";
    }

    public static string LargestTitle(Dashboard data)
    {
        ArgumentNullException.ThrowIfNull(data);
        return data.Largest.Count == Five ? "Lima pengeluaran terbesar" : "Pengeluaran terbesar";
    }

    public static string SavingsRateOf(Totals totals)
    {
        ArgumentNullException.ThrowIfNull(totals);
        return totals.SavingsRate is { } rate ? AmountText.Percent(rate) : Unknown;
    }

    public static string BalanceOn(DateOnly day) => $"Saldo {DateText.Full(day)}";

    public static string TypeOf(EntryType type) => type switch
    {
        EntryType.Income => Income,
        EntryType.Expense => Expense,
        _ => Transfer,
    };

    /// <summary>Bank, or Bank ke E-wallet for a transfer.</summary>
    public static string WalletOf(ReportLine line)
    {
        ArgumentNullException.ThrowIfNull(line);
        return line.ToWallet is { } to ? $"{line.Wallet} ke {to}" : line.Wallet;
    }

    public static string CategoryOf(ReportLine line)
    {
        ArgumentNullException.ThrowIfNull(line);
        return line.Category ?? Transfer;
    }

    internal static string MadeOn(DateOnly day) => $"Dibuat dengan LocalCashbook pada {DateText.Full(day)}";

    /// <summary>Leaves out the invisible characters that may not occur in a file for Word or Excel.</summary>
    internal static string Clean(string text) => string.Concat(text.EnumerateRunes().Where(rune => !Rune.IsControl(rune)));

    private static string Name(Period period) => DateText.Range(period, knownYear: 0);

    private static string DescribeRest(Totals totals) => totals switch
    {
        { Difference: > 0 } => $"Sisanya {AmountText.Rupiah(totals.Difference)}, atau {SavingsRateOf(totals)} dari pemasukan.",
        { Difference: 0 } => "Keduanya sama, jadi tidak ada sisa.",
        _ => $"Pengeluarannya lebih besar {AmountText.Rupiah(-totals.Difference)}.",
    };

    private static string Sortable(DateOnly day) => day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    private static string Capitalize(string sentence) => char.ToUpperInvariant(sentence[0]) + sentence[1..];
}

using System.Globalization;
using LocalCashbook.Core.Contracts;
using LocalCashbook.Core.Rules;
using LocalCashbook.Core.Storage;

// Every word on the screen lives in this file, grouped by screen, so the wording can be checked in one place.
namespace LocalCashbook.App;

internal static class CommonStrings
{
    public const string AppName = "LocalCashbook";
    public const string WindowTitle = DataFolder.IsForDevelopment ? $"{AppName} (data uji coba)" : AppName;
    public const string Back = "Kembali";
    public const string Next = "Lanjut";
    public const string Close = "Tutup";
    public const string Total = "Jumlah";
    public const string Save = "Simpan";
    public const string Cancel = "Batal";
    public const string NotWritten = "Belum tersimpan karena datanya gagal ditulis. Periksa sisa ruang di laptop, lalu coba lagi.";
    public const string Cut = "Potong";
    public const string Copy = "Salin";
    public const string Paste = "Tempel";

    public const string AlreadyOpenTitle = "LocalCashbook sudah terbuka";
    public const string AlreadyOpenText = "Lanjutkan di jendela yang sudah ada. Aplikasi hanya bisa dibuka satu kali supaya data tidak ditulis dari dua tempat.";

    public static readonly string PasswordTooShort = $"Kata sandi minimal {PasswordRules.MinimumLength} karakter.";
    public const string PasswordsDiffer = "Kedua kata sandi belum sama.";

    public static string Crash(string logPath) =>
        $"Terjadi kesalahan, jadi aplikasi ditutup. Transaksi yang sudah tersimpan tetap aman.\n\nCatatan kesalahannya ada di:\n{logPath}";

    public static string Rupiah(long amount) => $"Rp{AmountText.Format(amount)}";

    public static string WalletKind(WalletKind kind) => kind switch
    {
        Core.Contracts.WalletKind.Bank => "Rekening bank",
        Core.Contracts.WalletKind.Ewallet => "Dompet digital",
        Core.Contracts.WalletKind.Cash => "Uang tunai",
        _ => throw new ArgumentOutOfRangeException(nameof(kind)),
    };
}

internal static class SetupStrings
{
    public const string PasswordTitle = "Buat kata sandi";
    public const string PasswordText = "Kata sandi ini mengenkripsi seluruh data di laptopmu. Tidak ada server, jadi tidak ada yang bisa mengatur ulang untukmu.";
    public static readonly string PasswordLabel = $"Kata sandi, minimal {PasswordRules.MinimumLength} karakter";
    public const string RepeatLabel = "Ulangi kata sandi";

    public const string RecoveryTitle = "Catat kunci pemulihan";
    public const string RecoveryText = "Kunci ini satu-satunya jalan masuk kalau kamu lupa kata sandi, dan hanya ditampilkan sekali. Tulis di kertas atau simpan di pengelola kata sandi, bukan di laptop ini.";
    public const string Copied = "Tersalin";
    public const string CopyFailed = "Belum tersalin, coba lagi";
    public const string LastGroupLabel = "Ketik kelompok terakhir untuk memastikan sudah tercatat";
    public const string LastGroupPlaceholder = "4 karakter";
    public const string LastGroupWrong = "Belum cocok. Ketik empat karakter dari kelompok terakhir.";

    public const string WalletsTitle = "Isi saldo awal";
    public const string WalletsText = "Tulis uang yang kamu punya hari ini. Nominal boleh ditulis 200rb atau 2jt.";
    public const string WalletHeader = "Dompet";
    public const string KindHeader = "Jenis";
    public const string BalanceHeader = "Saldo awal";
    public const string AddWallet = "Tambah dompet";
    public const string WalletNamePlaceholder = "Nama dompet";
    public const string DefaultBank = "Bank";
    public const string DefaultEwallet = "E-wallet";
    public const string DefaultCash = "Tunai";
    public const string WalletNameMissing = "Ada dompet yang belum punya nama.";
    public const string Start = "Mulai mencatat";
    public const string Working = "Menyiapkan buku kas...";
    public const string CreateFailed = "Buku kas belum bisa dibuat karena datanya gagal ditulis. Periksa sisa ruang di laptop, lalu coba lagi.";

    public static string WalletNameTwice(string name) => $"Ada dua dompet bernama {name}. Beri nama yang berbeda.";

    public static string BalanceUnreadable(string wallet) => $"Saldo awal {wallet} belum terbaca. Tulis misalnya 200rb, 2jt, atau 250.000.";

    public static string BalanceOf(string wallet) => $"Saldo awal {wallet}";

    public static string RemoveWallet(string wallet) => $"Hapus dompet {wallet}";
}

internal static class LockStrings
{
    public const string Password = "Kata sandi";
    public static readonly string PasswordPlaceholder = $"Minimal {PasswordRules.MinimumLength} karakter";
    public const string PasswordMissing = "Ketik kata sandinya dulu.";
    public static readonly string PasswordWrong = $"Kata sandi salah. Periksa Caps Lock, lalu coba lagi. Setelah {Vault.AttemptsBeforePause} kali salah, ada jeda 1 menit.";
    public const string Open = "Buka buku kas";
    public const string UseRecoveryKey = "Lupa kata sandi? Pakai kunci pemulihan";
    public const string UsePassword = "Kembali memakai kata sandi";

    public const string RecoveryKey = "Kunci pemulihan";
    public const string RecoveryKeyPlaceholder = "Enam kelompok berisi 4 karakter";
    public const string RecoveryKeyHint = "Isi 24 karakter yang kamu catat saat pertama memakai aplikasi. Setelah cocok, buat kata sandi baru.";
    public const string RecoveryKeyIncomplete = "Kunci pemulihan belum lengkap. Periksa lagi keenam kelompoknya.";
    public const string RecoveryKeyWrong = "Kunci pemulihan tidak cocok. Periksa lagi keenam kelompoknya.";
    public const string CheckKey = "Periksa kunci";

    public static readonly string NewPassword = $"Kata sandi baru, minimal {PasswordRules.MinimumLength} karakter";
    public const string RepeatNewPassword = "Ulangi kata sandi baru";
    public const string NewPasswordHint = "Kunci pemulihannya cocok. Kata sandi lama tidak berlaku lagi setelah kamu menyimpan yang baru.";
    public const string SaveAndOpen = "Simpan dan buka buku kas";

    public const string Unreadable = "Buku kas tidak bisa dibuka. Filenya rusak atau sedang dipakai program lain.";
    public const string NewerVersion = "Data ini ditulis oleh LocalCashbook versi yang lebih baru. Pasang versi terbaru untuk membukanya.";
    public const string Footer = "Data tersimpan terenkripsi di laptop ini dan tidak pernah dikirim ke internet.";

    public const string UnreadableTitle = "File data tidak lengkap";
    public const string UnreadableText = "Aplikasi menemukan data LocalCashbook di laptop ini, tetapi ada file yang hilang atau rusak. Jangan hapus isi folder ini, karena datanya mungkin masih bisa diselamatkan.";
    public const string OpenFolder = "Buka folder data";

    public static string BookOf(int year) => string.Create(CultureInfo.InvariantCulture, $"Buku kas tahun {year}");

    public static string AutoLockHint(TimeSpan delay) =>
        string.Create(CultureInfo.InvariantCulture, $"Terkunci otomatis setelah {delay.TotalMinutes:0} menit tidak dipakai.");

    public static string Paused(TimeSpan left) => string.Create(
        CultureInfo.InvariantCulture,
        $"Kata sandi sudah {Vault.AttemptsBeforePause} kali salah. Coba lagi dalam {Math.Ceiling(left.TotalSeconds):0} detik.");
}

internal static class ShellStrings
{
    public const string Menu = "Menu utama";
    public const string Ledger = "Buku kas";
    public const string Dashboard = "Dashboard";
    public const string Reports = "Laporan";
    public const string Catalog = "Dompet dan kategori";
    public const string Settings = "Pengaturan";
    public const string LockNow = "Kunci sekarang";

    public const string ComingSoon = "Layar ini dibuat di tahap berikutnya.";
}

internal static class PeriodStrings
{
    public const string Mode = "Periode";
    public const string PerMonth = "Per bulan";
    public const string PerYear = "Per tahun";
    public const string AnyRange = "Rentang bebas";
    public const string Previous = "Periode sebelumnya";
    public const string Next = "Periode berikutnya";
    public const string From = "Dari tanggal";
    public const string To = "Sampai tanggal";
    public const string Until = "sampai";
    public const string Unreadable = "Tanggal tidak terbaca. Tulis misalnya 18, 18/3, atau 18 Maret 2027.";

    public static string Reversed(DateOnly from, DateOnly to) =>
        $"Tanggal akhir {DateText.Compact(to)} lebih awal dari tanggal awal {DateText.Compact(from)}.";

    public static string NotYet(DateOnly from) => $"{DateText.Compact(from)} belum terjadi, jadi belum ada yang bisa dihitung.";
}

internal static class DashboardStrings
{
    public const string Income = "Masuk";
    public const string Expense = "Keluar";
    public const string Difference = "Selisih";
    public const string SavingsRate = "Rasio tabungan";
    public const string AveragePerDay = "Rata-rata keluar per hari";
    public const string Unknown = "\u2013";

    public const string PerDay = "Pengeluaran per hari";
    public const string PerWeek = "Pengeluaran per minggu";
    public const string PerMonth = "Pengeluaran per bulan";
    public const string Today = "hari ini";
    public const string NoSpending = "Belum ada pengeluaran di periode ini.";

    public const string PerCategory = "Pengeluaran per kategori";
    public const string Category = "Kategori";
    public const string Amount = "Nominal";
    public const string Share = "Bagian";
    public const string Changed = "Perubahan";
    public const string Same = "sama";
    public const string New = "baru";

    public const string Months = "Per bulan, dalam juta";
    public const string FiveLargest = "Lima pengeluaran terbesar";
    public const string Largest = "Pengeluaran terbesar";
    public const string Note = "Catatan";
    public const string Date = "Tanggal";

    public static string Highest(string when, long amount) => $"Tertinggi {when}: {CommonStrings.Rupiah(amount)}";

    public static string LargestCategory(string category, decimal share) => $"{category} paling besar, {AmountText.Percent(share, 0)} dari semua pengeluaran";

    public static string OtherCategories(int count) => $"{AmountText.Format(count)} kategori lain";

    public static string ComparedTo(string earlier) => $"Dibanding {earlier}";

    public static string MoreThanBefore(long amount) => $"{AmountText.Format(amount)} lebih";

    public static string LessThanBefore(long amount) => $"{AmountText.Format(amount)} kurang";

    public static string Balance(long amount) => $"Saldo {AmountText.Format(amount)}";

    public static string BalanceOn(DateOnly day, string wallets) => $"Per {DateText.DateAndMonth(day)}: {wallets}";

    public static string UntilToday(DateOnly today) => $"*sampai tanggal {AmountText.Format(today.Day)}";

    public static string Described(string what, long amount) => $"{what}: {CommonStrings.Rupiah(amount)}";

    public static string WithoutSpending(string when) => $"{when}: tidak ada pengeluaran";

    public static string NotYet(string when) => $"{when}: belum terjadi";

    public static string DescribedMonth(string month, bool isIncome, long amount) => $"{month}, {(isIncome ? "masuk" : "keluar")} {CommonStrings.Rupiah(amount)}";

    /// <summary>Dibanding 1 sampai 18 Februari, masuk naik 17,0% (Rp850.000) dan keluar sama.</summary>
    public static string Compared(string earlier, Totals now, Totals before) =>
        $"{ComparedTo(earlier)}, masuk {Change(now.Income, before.Income)} dan keluar {Change(now.Expense, before.Expense)}.";

    public static string NothingToCompare(string earlier) => $"Belum ada catatan {earlier} untuk dibandingkan.";

    public static string ChartDescription(string title, string details) => $"Grafik: {title}. {details}";

    private static string Change(long now, long before)
    {
        if (now == before)
        {
            return Same;
        }

        var difference = Math.Abs(now - before);
        var direction = now > before ? "naik" : "turun";
        return before == 0
            ? $"{direction} {CommonStrings.Rupiah(difference)}"
            : $"{direction} {AmountText.Percent((decimal)difference / before)} ({CommonStrings.Rupiah(difference)})";
    }
}

internal static class CatalogStrings
{
    public const string AddWallet = SetupStrings.AddWallet;
    public const string Wallet = SetupStrings.WalletHeader;
    public const string WalletName = SetupStrings.WalletNamePlaceholder;
    public const string Kind = SetupStrings.KindHeader;
    public const string OpeningBalance = SetupStrings.BalanceHeader;
    public const string Balance = "Saldo sekarang";
    public const string CheckedOn = "Terakhir disamakan";
    public const string NeverChecked = "Belum pernah";
    public const string Edit = "Ubah";

    public const string Categories = "Kategori";
    public const string CategoriesText = "Kategori yang diarsipkan hilang dari pilihan, tetapi transaksi lamanya tetap utuh.";
    public const string Expenses = "Pengeluaran";
    public const string Incomes = "Pemasukan";
    public const string AddCategory = "Tambah kategori";
    public const string Category = "Kategori";
    public const string CategoryName = "Nama kategori";
    public const string Usage = "Dipakai";
    public const string Unused = "Belum dipakai";
    public const string Archived = "Diarsipkan";
    public const string Archive = "Arsipkan";
    public const string Unarchive = "Pakai lagi";
    public const string Automatic = "Terisi otomatis";

    public const string AddWalletHint = "Isi saldo awal 0 kalau uangnya akan dipindahkan dari dompet lain.";
    public const string EditWalletHint = "Mengubah saldo awal ikut mengubah semua saldo setelahnya.";
    public const string EditCategoryHint = "Nama baru juga dipakai di semua transaksi lamanya.";
    public const string NameMissing = "Beri nama dulu.";

    public static string EditLabel(string name) => $"Ubah {name}";

    public static string Used(int transactions) => transactions == 0 ? Unused : LedgerStrings.Count(transactions);

    public static string WalletSaved(string name) => $"Dompet {name} tersimpan.";

    public static string CategoryAdded(string name) => $"Kategori {name} ditambahkan.";

    public static string CategoryRenamed(string name) => $"Nama kategorinya sekarang {name}.";

    public static string CategoryArchived(string name) => $"{name} diarsipkan. Transaksi lamanya tetap ada.";

    public static string CategoryUnarchived(string name) => $"{name} bisa dipilih lagi.";

    public static string WalletNameTaken(string name) => $"Sudah ada dompet bernama {name}.";

    public static string CategoryNameTaken(string name) => $"Kategori {name} sudah ada. Kalau sedang diarsipkan, tekan Pakai lagi di barisnya.";
}

internal static class ReconcileStrings
{
    public const string Title = "Samakan saldo";
    public const string Text = "Hitung uang yang benar-benar ada di tiap dompet, lalu tulis di kolom kuning.";
    public const string Wallet = "Dompet";
    public const string Recorded = "Di aplikasi";
    public const string Actual = "Sebenarnya";
    public const string Difference = "Selisih";
    public const string Match = "Cocok";
    public const string NotReadable = "Belum terbaca";
    public const string Save = "Samakan";
    public const string Unreadable = "Ada nominal yang belum terbaca. Contoh: 94000 atau 94rb.";
    public const string NothingToRecord = "Semua dompet sudah cocok. Tidak ada yang perlu dicatat.";
    public const string Done = "Saldo di aplikasi sekarang sama dengan uang yang sebenarnya.";

    public static string ActualIn(string wallet) => $"Uang sebenarnya di {wallet}";

    public static string Missing(long amount) => $"{AmountText.Format(amount)} kurang";

    public static string LeftOver(long amount) => $"{AmountText.Format(amount)} lebih";

    /// <summary>What is about to be recorded, so nobody is surprised by it afterwards.</summary>
    public static string Announcement(long missing, long leftOver)
    {
        var expense = $"{CommonStrings.Rupiah(missing)} sebagai pengeluaran";
        var income = $"{CommonStrings.Rupiah(leftOver)} sebagai pemasukan";
        return (missing, leftOver) switch
        {
            (0, 0) => NothingToRecord,
            (_, 0) => WillRecord(expense),
            (0, _) => WillRecord(income),
            _ => WillRecord($"{expense} dan {income}"),
        };

        static string WillRecord(string what) => $"Aplikasi akan mencatat {what}, dengan kategori Tidak tercatat.";
    }
}

internal static class LedgerStrings
{
    public const string Date = "Tanggal";
    public const string Category = "Kategori";
    public const string Note = "Catatan";
    public const string Wallet = "Dompet";
    public const string Income = "Masuk";
    public const string Expense = "Keluar";
    public const string Balance = "Saldo";
    public const string Transfer = "Transfer";

    public const string IncomeAmount = "Nominal masuk";
    public const string ExpenseAmount = "Nominal keluar";
    public const string TransferAmount = "Nominal transfer";
    public const string TransferAmountPlaceholder = "Nominal, misalnya 500rb";
    public const string Fee = "Biaya admin";
    public const string FeePlaceholder = "Biaya";
    public const string RouteLabel = "Dari dompet, ke dompet";
    public const string Rows = "Daftar transaksi";
    public const string Suggestions = "Saran kategori";

    public const string PreviousMonth = "Bulan sebelumnya";
    public const string NextMonth = "Bulan berikutnya";
    public const string AllMonths = "Semua bulan";
    public const string AllWallets = "Semua dompet";
    public const string AllTypes = "Semua jenis";
    public const string FilterWallet = "Saring dompet";
    public const string FilterType = "Saring jenis";
    public const string Search = "Cari transaksi";
    public const string SearchPlaceholder = "Cari catatan, kategori, tanggal";
    public const string ClearSearch = "Kosongkan pencarian";

    public const string Undo = "Urungkan";
    public const string Edit = "Ubah";
    public const string Delete = "Hapus";
    public const string WriteTransfer = "Transfer antardompet";

    public const string Ready = "Baris kuning siap diisi. Nominal boleh ditulis 25rb atau 1,2jt.";
    public const string EmptyLedger = "Buku kas masih kosong. Tulis transaksi pertamamu di baris kuning, misalnya Makan 25rb.";
    public const string NothingFound = "Tidak ada transaksi yang cocok. Coba kata lain, atau kosongkan pencarian dan saringannya.";
    public const string TransferHint = "Transfer tidak dihitung sebagai pengeluaran. Hanya biaya adminnya yang masuk kolom Keluar.";
    public const string EditHint = "Ubah di baris kuning, lalu tekan Enter untuk menyimpan. Tekan Esc untuk batal.";
    public const string FeeSelected = "Biaya admin ini satu paket dengan transfernya, jadi keduanya diubah atau dihapus bersama.";
    public const string Undone = "Dibatalkan. Buku kas kembali seperti semula.";

    public const string DateUnreadable = "Tanggal tidak terbaca. Tulis misalnya 18, 18/3, atau 18 Maret.";
    public const string AmountUnreadable = "Nominal tidak terbaca. Contoh: 25000, 25rb, atau 1,2jt.";
    public const string AmountMissing = "Tulis nominal di kolom Masuk atau Keluar. Nominal harus lebih dari nol.";
    public const string CategoryMissing = "Pilih kategori dulu, misalnya Makan.";
    public const string CategoryArchived = "Kategori ini sudah diarsipkan. Pilih kategori lain.";
    public const string TransferAmountMissing = "Tulis nominal transfer dulu, misalnya 500rb.";
    public const string FeeUnreadable = "Biaya admin tidak terbaca. Contoh: 1000 atau 1rb.";

    public const string Filtered = "sesuai saringan";

    private const string ConfirmHint = "Tekan Enter atau Simpan.";

    public static string Count(int transactions) => $"{AmountText.Format(transactions)} transaksi";

    public static string UntilDay(DateOnly date) => $"sampai {DateText.DayAndMonth(date)}";

    public static string Route(string from, string to) => $"{from} ke {to}";

    /// <summary>The columns for income and expenses stay empty for a transfer, so its amount goes with the note.</summary>
    public static string TransferNote(string note, long amount) => note.Length == 0 ? CommonStrings.Rupiah(amount) : $"{note}, {CommonStrings.Rupiah(amount)}";

    /// <summary>What a transfer is usually called, so the owner does not have to write it down.</summary>
    public static string DefaultTransferNote(Wallet from, Wallet to) => (from.Kind, to.Kind) switch
    {
        (_, WalletKind.Ewallet) => $"Isi {to.Name}",
        (_, WalletKind.Cash) => "Tarik tunai",
        (WalletKind.Cash, WalletKind.Bank) => "Setor tunai",
        _ => "Pindah dana",
    };

    public static string IncomePreview(long amount, string wallet) => $"Masuk {CommonStrings.Rupiah(amount)} ke {wallet}. {ConfirmHint}";

    public static string ExpensePreview(long amount, string wallet) => $"Keluar {CommonStrings.Rupiah(amount)} dari {wallet}. {ConfirmHint}";

    public static string TransferPreview(long amount, string route, long fee) => $"Transfer {CommonStrings.Rupiah(amount)}, {route}{WithFee(fee)}. {ConfirmHint}";

    public static string Selected(string what, long amount, DateOnly date) => $"{what}, {CommonStrings.Rupiah(amount)}, {DateText.DayAndMonth(date)}.";

    public static string Saved(string what, EntryType type, long amount, long fee) => type switch
    {
        EntryType.Income => $"Tersimpan. {what}, masuk {CommonStrings.Rupiah(amount)}.",
        EntryType.Expense => $"Tersimpan. {what}, keluar {CommonStrings.Rupiah(amount)}.",
        _ => $"Tersimpan. {what}, {CommonStrings.Rupiah(amount)}{WithFee(fee)}.",
    };

    public static string Deleted(string what) => $"{what} dihapus.";

    public static string DeletedWithFee(string what) => $"{what} dihapus bersama biaya adminnya.";

    public static string DateInFuture(DateOnly date) => $"{DateText.DayAndMonth(date)} belum terjadi. Buku kas hanya mencatat yang sudah terjadi.";

    public static string CategoryUnknown(string text) => $"Kategori \"{text}\" belum ada. Pilih dari daftar, atau tambahkan di halaman Dompet dan kategori.";

    public static string CategoryIsForExpenses(string category) => $"{category} adalah kategori pengeluaran. Tulis nominalnya di kolom Keluar.";

    public static string CategoryIsForIncome(string category) => $"{category} adalah kategori pemasukan. Tulis nominalnya di kolom Masuk.";

    private static string WithFee(long fee) => fee == 0 ? string.Empty : $", biaya {CommonStrings.Rupiah(fee)}";
}

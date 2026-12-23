using System.Globalization;
using LocalCashbook.Core.Contracts;
using LocalCashbook.Core.Rules;

// Every word on the screen lives in this file, grouped by screen, so the wording can be checked in one place.
namespace LocalCashbook.App;

internal static class CommonStrings
{
    public const string AppName = "LocalCashbook";
    public const string Back = "Kembali";
    public const string Next = "Lanjut";
    public const string Close = "Tutup";
    public const string Total = "Jumlah";
    public const string Cut = "Potong";
    public const string Copy = "Salin";
    public const string Paste = "Tempel";

    public const string AlreadyOpenTitle = "LocalCashbook sudah terbuka";
    public const string AlreadyOpenText = "Lanjutkan di jendela yang sudah ada. Aplikasi hanya bisa dibuka satu kali supaya data tidak ditulis dari dua tempat.";

    public static readonly string PasswordTooShort = $"Kata sandi minimal {PasswordRules.MinimumLength} karakter.";
    public const string PasswordsDiffer = "Kedua kata sandi belum sama.";

    public static string Crash(string logPath) =>
        $"Terjadi kesalahan, jadi aplikasi ditutup. Transaksi yang sudah tersimpan tetap aman.\n\nCatatan kesalahannya ada di:\n{logPath}";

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
    public static readonly string PasswordWrong = $"Kata sandi salah. Periksa Caps Lock, lalu coba lagi. Setelah {Core.Storage.Vault.AttemptsBeforePause} kali salah, ada jeda 1 menit.";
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
        $"Kata sandi sudah {Core.Storage.Vault.AttemptsBeforePause} kali salah. Coba lagi dalam {Math.Ceiling(left.TotalSeconds):0} detik.");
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

    public const string Save = "Simpan";
    public const string Cancel = "Batal";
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
    public const string NotWritten = "Belum tersimpan karena datanya gagal ditulis. Periksa sisa ruang di laptop, lalu coba lagi.";

    public const string DateUnreadable = "Tanggal tidak terbaca. Tulis misalnya 18, 18/3, atau 18 Maret.";
    public const string AmountUnreadable = "Nominal tidak terbaca. Contoh: 25000, 25rb, atau 1,2jt.";
    public const string AmountMissing = "Tulis nominal di kolom Masuk atau Keluar. Nominal harus lebih dari nol.";
    public const string CategoryMissing = "Pilih kategori dulu, misalnya Makan.";
    public const string CategoryArchived = "Kategori ini sudah diarsipkan. Pilih kategori lain.";
    public const string TransferAmountMissing = "Tulis nominal transfer dulu, misalnya 500rb.";
    public const string FeeUnreadable = "Biaya admin tidak terbaca. Contoh: 1000 atau 1rb.";

    public const string Filtered = "sesuai saringan";

    private const string ConfirmHint = "Tekan Enter atau Simpan.";

    public static string Rupiah(long amount) => $"Rp{AmountText.Format(amount)}";

    public static string Count(int transactions) => $"{AmountText.Format(transactions)} transaksi";

    public static string UntilDay(DateOnly date) => $"sampai {DateText.DayAndMonth(date)}";

    public static string Route(string from, string to) => $"{from} ke {to}";

    /// <summary>The columns for income and expenses stay empty for a transfer, so its amount goes with the note.</summary>
    public static string TransferNote(string note, long amount) => note.Length == 0 ? Rupiah(amount) : $"{note}, {Rupiah(amount)}";

    /// <summary>What a transfer is usually called, so the owner does not have to write it down.</summary>
    public static string DefaultTransferNote(Wallet from, Wallet to) => (from.Kind, to.Kind) switch
    {
        (_, WalletKind.Ewallet) => $"Isi {to.Name}",
        (_, WalletKind.Cash) => "Tarik tunai",
        (WalletKind.Cash, WalletKind.Bank) => "Setor tunai",
        _ => "Pindah dana",
    };

    public static string IncomePreview(long amount, string wallet) => $"Masuk {Rupiah(amount)} ke {wallet}. {ConfirmHint}";

    public static string ExpensePreview(long amount, string wallet) => $"Keluar {Rupiah(amount)} dari {wallet}. {ConfirmHint}";

    public static string TransferPreview(long amount, string route, long fee) => $"Transfer {Rupiah(amount)}, {route}{WithFee(fee)}. {ConfirmHint}";

    public static string Selected(string what, long amount, DateOnly date) => $"{what}, {Rupiah(amount)}, {DateText.DayAndMonth(date)}.";

    public static string Saved(string what, EntryType type, long amount, long fee) => type switch
    {
        EntryType.Income => $"Tersimpan. {what}, masuk {Rupiah(amount)}.",
        EntryType.Expense => $"Tersimpan. {what}, keluar {Rupiah(amount)}.",
        _ => $"Tersimpan. {what}, {Rupiah(amount)}{WithFee(fee)}.",
    };

    public static string Deleted(string what) => $"{what} dihapus.";

    public static string DeletedWithFee(string what) => $"{what} dihapus bersama biaya adminnya.";

    public static string DateInFuture(DateOnly date) => $"{DateText.DayAndMonth(date)} belum terjadi. Buku kas hanya mencatat yang sudah terjadi.";

    public static string CategoryUnknown(string text) => $"Kategori \"{text}\" belum ada. Pilih salah satu dari daftar.";

    public static string CategoryIsForExpenses(string category) => $"{category} adalah kategori pengeluaran. Tulis nominalnya di kolom Keluar.";

    public static string CategoryIsForIncome(string category) => $"{category} adalah kategori pemasukan. Tulis nominalnya di kolom Masuk.";

    private static string WithFee(long fee) => fee == 0 ? string.Empty : $", biaya {Rupiah(fee)}";
}

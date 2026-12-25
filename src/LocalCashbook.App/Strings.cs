using System.Globalization;
using System.Reflection;
using LocalCashbook.Core.Contracts;
using LocalCashbook.Core.Reporting;
using LocalCashbook.Core.Rules;
using LocalCashbook.Core.Storage;
using static LocalCashbook.Core.Rules.Languages;

// Every word on the screen lives in this file, grouped by screen, so the wording can be checked in one place. The
// Indonesian text always comes first, and the English one second.
namespace LocalCashbook.App;

internal static class CommonStrings
{
    public const string AppName = "LocalCashbook";

    public static string WindowTitle => DataFolder.IsForDevelopment ? Say($"{AppName} (data uji coba)", $"{AppName} (test data)") : AppName;

    public static string DemoTitle => Say($"{AppName} (mode demo)", $"{AppName} (demo)");

    public static string Back => Say("Kembali", "Back");

    public static string Next => Say("Lanjut", "Next");

    public static string Close => Say("Tutup", "Close");

    public static string Total => Say("Jumlah", "Total");

    public static string Save => Say("Simpan", "Save");

    public static string Cancel => Say("Batal", "Cancel");

    public static string NotWritten => Say(
        "Belum tersimpan karena datanya gagal ditulis. Periksa sisa ruang di laptop, lalu coba lagi.",
        "Not saved, because the data could not be written. Check the free space on the laptop, then try again.");

    public static string Cut => Say("Potong", "Cut");

    public static string Copy => Say("Salin", "Copy");

    public static string Paste => Say("Tempel", "Paste");

    public static string Copied => Say("Tersalin", "Copied");

    public static string CopyFailed => Say("Belum tersalin, coba lagi", "Not copied, try again");

    public static string AlreadyOpenTitle => Say("LocalCashbook sudah terbuka", "LocalCashbook is already open");

    public static string AlreadyOpenText => Say(
        "Lanjutkan di jendela yang sudah ada. Aplikasi hanya bisa dibuka satu kali supaya data tidak ditulis dari dua tempat.",
        "Continue in the window that is already there. The application only opens once, so the data is never written from two places.");

    public static string PasswordTooShort => Say(
        $"Kata sandi minimal {PasswordRules.MinimumLength} karakter.",
        $"A password needs at least {PasswordRules.MinimumLength} characters.");

    public static string PasswordsDiffer => Say("Kedua kata sandi belum sama.", "The two passwords are not the same yet.");

    public static string Crash(string logPath) => Say(
        $"Terjadi kesalahan, jadi aplikasi ditutup. Transaksi yang sudah tersimpan tetap aman.\n\nCatatan kesalahannya ada di:\n{logPath}",
        $"Something went wrong, so the application has closed. Everything that was saved is still safe.\n\nThe details of the error are in:\n{logPath}");

    public static string Rupiah(long amount) => AmountText.Rupiah(amount);

    public static string WalletKind(WalletKind kind) => kind switch
    {
        Core.Contracts.WalletKind.Bank => Say("Rekening bank", "Bank account"),
        Core.Contracts.WalletKind.Ewallet => Say("Dompet digital", "Digital wallet"),
        Core.Contracts.WalletKind.Cash => Say("Uang tunai", "Cash"),
        _ => throw new ArgumentOutOfRangeException(nameof(kind)),
    };
}

internal static class SetupStrings
{
    /// <summary>The name of the other language, in that language, for whoever cannot read this one.</summary>
    public static string OtherLanguage => Say(SettingsStrings.English, SettingsStrings.Indonesian);

    public static string PasswordTitle => Say("Buat kata sandi", "Create a password");

    public static string PasswordText => Say(
        "Kata sandi ini mengenkripsi seluruh data di laptopmu. Tidak ada server, jadi tidak ada yang bisa mengatur ulang untukmu.",
        "This password encrypts all data on your laptop. There is no server, so nobody can reset it for you.");

    public static string PasswordLabel => Say(
        $"Kata sandi, minimal {PasswordRules.MinimumLength} karakter",
        $"Password, at least {PasswordRules.MinimumLength} characters");

    public static string RepeatLabel => Say("Ulangi kata sandi", "Repeat the password");

    public static string RecoveryTitle => Say("Catat kunci pemulihan", "Save the recovery key");

    public static string RecoveryText => Say(
        "Kunci ini satu-satunya jalan masuk kalau kamu lupa kata sandi, dan hanya ditampilkan sekali. Tulis di kertas atau simpan di pengelola kata sandi, bukan di laptop ini.",
        "This key is the only way in when you forget the password, and it is only shown once. Write it on paper or keep it in a password manager, not on this laptop.");

    public static string LastGroupLabel => Say("Ketik kelompok terakhir untuk memastikan sudah tercatat", "Type the last group to confirm that you have written it down");

    public static string LastGroupPlaceholder => Say("4 karakter", "4 characters");

    public static string LastGroupWrong => Say(
        "Belum cocok. Ketik empat karakter dari kelompok terakhir.",
        "That does not match yet. Type the four characters of the last group.");

    public static string WalletsTitle => Say("Isi saldo awal", "Fill in what you have");

    public static string WalletsText => Say(
        "Tulis uang yang kamu punya hari ini. Nominal boleh ditulis 200rb atau 2jt.",
        "Write down the money that you have today. An amount can be written as 200k or 2m.");

    public static string WalletHeader => Say("Dompet", "Wallet");

    public static string KindHeader => Say("Jenis", "Type");

    public static string BalanceHeader => Say("Saldo awal", "Opening balance");

    public static string AddWallet => Say("Tambah dompet", "Add a wallet");

    public static string WalletNamePlaceholder => Say("Nama dompet", "Name of the wallet");

    public static string DefaultBank => "Bank";

    public static string DefaultEwallet => "E-wallet";

    public static string DefaultCash => Say("Tunai", "Cash");

    public static string WalletNameMissing => Say("Ada dompet yang belum punya nama.", "One of the wallets has no name yet.");

    public static string Start => Say("Mulai mencatat", "Start");

    public static string Working => Say("Menyiapkan buku kas...", "Preparing the cashbook...");

    public static string Demo => Say("Coba dulu dengan data contoh", "Try it with sample data first");

    public static string Restore => Say("Sudah punya backup? Pulihkan datanya", "Have a backup? Restore your data");

    public static string CreateFailed => Say(
        "Buku kas belum bisa dibuat karena datanya gagal ditulis. Periksa sisa ruang di laptop, lalu coba lagi.",
        "The cashbook could not be created, because the data could not be written. Check the free space on the laptop, then try again.");

    public static string WalletNameTwice(string name) => Say(
        $"Ada dua dompet bernama {name}. Beri nama yang berbeda.",
        $"There are two wallets named {name}. Give them different names.");

    public static string BalanceUnreadable(string wallet) => Say(
        $"Saldo awal {wallet} belum terbaca. Tulis misalnya 200rb, 2jt, atau 250.000.",
        $"The opening balance of {wallet} is not clear yet. Write for example 200k, 2m, or 250,000.");

    public static string BalanceOf(string wallet) => Say($"Saldo awal {wallet}", $"Opening balance of {wallet}");

    public static string RemoveWallet(string wallet) => Say($"Hapus dompet {wallet}", $"Remove the wallet {wallet}");
}

internal static class LockStrings
{
    public static string Password => Say("Kata sandi", "Password");

    public static string PasswordPlaceholder => Say(
        $"Minimal {PasswordRules.MinimumLength} karakter",
        $"At least {PasswordRules.MinimumLength} characters");

    public static string PasswordMissing => Say("Ketik kata sandinya dulu.", "Type the password first.");

    public static string PasswordWrong => Say(
        $"Kata sandi salah. Periksa Caps Lock, lalu coba lagi. Setelah {Vault.AttemptsBeforePause} kali salah, ada jeda 1 menit.",
        $"Wrong password. Check Caps Lock, then try again. After {Vault.AttemptsBeforePause} wrong ones, there is a pause of 1 minute.");

    public static string Open => Say("Buka buku kas", "Open the cashbook");

    public static string UseRecoveryKey => Say("Lupa kata sandi? Pakai kunci pemulihan", "Forgot the password? Use the recovery key");

    public static string UsePassword => Say("Kembali memakai kata sandi", "Go back to the password");

    public static string AutoLockHint => Say(
        "Aplikasi terkunci sendiri kalau sedang tidak dipakai.",
        "The application locks itself while nobody is using it.");

    public static string RecoveryKey => Say("Kunci pemulihan", "Recovery key");

    public static string RecoveryKeyPlaceholder => Say("Enam kelompok berisi 4 karakter", "Six groups of 4 characters");

    public static string RecoveryKeyHint => Say(
        "Isi 24 karakter yang kamu catat saat pertama memakai aplikasi. Setelah cocok, buat kata sandi baru.",
        "Fill in the 24 characters that you wrote down on the first day. When they match, you can create a new password.");

    public static string RecoveryKeyIncomplete => Say(
        "Kunci pemulihan belum lengkap. Periksa lagi keenam kelompoknya.",
        "The recovery key is not complete yet. Check the six groups again.");

    public static string RecoveryKeyWrong => Say(
        "Kunci pemulihan tidak cocok. Periksa lagi keenam kelompoknya.",
        "The recovery key does not match. Check the six groups again.");

    public static string CheckKey => Say("Periksa kunci", "Check the key");

    public static string NewPassword => Say(
        $"Kata sandi baru, minimal {PasswordRules.MinimumLength} karakter",
        $"New password, at least {PasswordRules.MinimumLength} characters");

    public static string RepeatNewPassword => Say("Ulangi kata sandi baru", "Repeat the new password");

    public static string NewPasswordHint => Say(
        "Kunci pemulihannya cocok. Kata sandi lama tidak berlaku lagi setelah kamu menyimpan yang baru.",
        "The recovery key matches. The old password stops working once you save the new one.");

    public static string SaveAndOpen => Say("Simpan dan buka buku kas", "Save and open the cashbook");

    public static string Unreadable => Say(
        "Buku kas tidak bisa dibuka. Filenya rusak atau sedang dipakai program lain.",
        "The cashbook cannot be opened. The file is damaged, or another program is using it.");

    public static string NewerVersion => Say(
        "Data ini ditulis oleh LocalCashbook versi yang lebih baru. Pasang versi terbaru untuk membukanya.",
        "This data was written by a newer version of LocalCashbook. Install the latest version to open it.");

    public static string Footer => Say(
        "Data tersimpan terenkripsi di laptop ini dan tidak pernah dikirim ke internet.",
        "The data is stored encrypted on this laptop, and is never sent over the internet.");

    public static string UnreadableTitle => Say("File data tidak lengkap", "The data files are not complete");

    public static string UnreadableText => Say(
        "Aplikasi menemukan data LocalCashbook di laptop ini, tetapi ada file yang hilang atau rusak. Jangan hapus isi folder ini, karena datanya mungkin masih bisa diselamatkan.",
        "There is LocalCashbook data on this laptop, but a file is missing or damaged. Do not delete anything in this folder, because the data can perhaps still be rescued.");

    public static string OpenFolder => Say("Buka folder data", "Open the data folder");

    public static string Restore => Say("Pulihkan dari backup", "Restore from a backup");

    public static string BookOf(int year) => Say(
        string.Create(CultureInfo.InvariantCulture, $"Buku kas tahun {year}"),
        string.Create(CultureInfo.InvariantCulture, $"Cashbook of {year}"));

    public static string Paused(TimeSpan left)
    {
        var seconds = Math.Ceiling(left.TotalSeconds).ToString("0", CultureInfo.InvariantCulture);
        return Say(
            $"Kata sandi sudah {Vault.AttemptsBeforePause} kali salah. Coba lagi dalam {seconds} detik.",
            $"The password was wrong {Vault.AttemptsBeforePause} times. Try again in {seconds} seconds.");
    }
}

internal static class ShellStrings
{
    public static string Menu => Say("Menu utama", "Main menu");

    public static string Ledger => Say("Buku kas", "Cashbook");

    public static string Dashboard => "Dashboard";

    public static string Reports => Say("Laporan", "Reports");

    public static string Catalog => Say("Dompet dan kategori", "Wallets and categories");

    public static string Settings => Say("Pengaturan", "Settings");

    public static string LockNow => Say("Kunci sekarang", "Lock now");

    public static string LeaveDemo => Say("Keluar dari demo", "Leave the demo");

    public static string Demo => Say(
        "Ini mode demo. Semua datanya karangan, dan yang kamu ubah di sini tidak disimpan.",
        "This is a demo. All of the data is made up, and nothing that you change here is saved.");

    public static string Later => Say("Nanti", "Later");

    public static string BackupFailed => Say(
        "Backup otomatis gagal dibuat. Periksa sisa ruang di laptop, lalu kunci dan buka lagi aplikasinya.",
        "The automatic backup failed. Check the free space on the laptop, then lock and open the application again.");

    public static string NeverCopied => Say(
        "Backup-mu belum pernah disalin ke luar laptop. Kalau laptopnya rusak, catatannya ikut hilang.",
        "Your backup has never been copied off this laptop. If the laptop breaks, your records are gone too.");

    public static string CopyDue => Say(
        "Sudah seminggu sejak backup terakhir disalin ke luar laptop.",
        "It has been a week since the last backup was copied off this laptop.");
}

internal static class FileStrings
{
    public static string Pdf => Say("Dokumen PDF", "PDF document");

    public static string Excel => Say("Buku kerja Excel", "Excel workbook");

    public static string Backup => Say("Backup LocalCashbook", "LocalCashbook backup");
}

internal static class ReportStrings
{
    public static string Kind => Say("Jenis file", "Type of file");

    public static string Pdf => "PDF";

    public static string PdfText => Say("Halaman A4 yang siap dibaca atau dicetak", "A4 pages, ready to read or print");

    public static string Excel => "Excel";

    public static string ExcelText => Say("Tiga lembar yang bisa dihitung ulang", "Three sheets that you can calculate with");

    public static string Lock => Say("Kunci dengan kata sandi", "Lock with a password");

    public static string NotLocked => Say(
        "Siapa pun yang memegang filenya bisa membaca isinya.",
        "Anyone who has the file can read what is in it.");

    public static string Locked => Say(
        "File hanya bisa dibuka dengan kata sandi ini. Kata sandinya tidak disimpan, jadi kalau lupa, buat lagi laporannya.",
        "The file only opens with this password. It is not stored anywhere, so if you forget it, just make the report again.");

    public static string Password => Say(
        $"Kata sandi laporan, minimal {PasswordRules.MinimumReportLength} karakter",
        $"Password of the report, at least {PasswordRules.MinimumReportLength} characters");

    public static string RepeatPassword => Say("Ulangi kata sandi laporan", "Repeat the password of the report");

    public static string PasswordTooShort => Say(
        $"Kata sandi laporan minimal {PasswordRules.MinimumReportLength} karakter.",
        $"The password of a report needs at least {PasswordRules.MinimumReportLength} characters.");

    public static string SavePdf => Say("Simpan laporan PDF", "Save the PDF report");

    public static string SaveExcel => Say("Simpan laporan Excel", "Save the Excel report");

    public static string Saving => Say("Menyimpan laporan...", "Saving the report...");

    public static string Open => Say("Buka file", "Open the file");

    public static string NotWritten => Say(
        "Laporan belum tersimpan karena filenya gagal ditulis. Periksa sisa ruang dan izin folder itu, atau pilih folder lain.",
        "The report was not saved, because the file could not be written. Check the free space and the permissions of that folder, or choose another one.");

    public static string Months => Say("Masuk dan keluar per bulan, dalam juta", "Income and expenses per month, in millions");

    public static string MonthsKey => Say(
        "Batang biru untuk masuk, batang merah untuk keluar.",
        "Blue bars are income, and red bars are expenses.");

    public static string Preview => Say("Pratinjau laporan", "Preview of the report");

    public static string Sheets => Say("Lembar", "Sheets");

    public static string Saved(string file, string folder, bool isLocked) => isLocked
        ? Say($"Tersimpan dan terkunci sebagai {file} di folder {folder}.", $"Saved and locked as {file} in the folder {folder}.")
        : Say($"Tersimpan sebagai {file} di folder {folder}.", $"Saved as {file} in the folder {folder}.");

    public static string InUse(string file) => Say(
        $"{file} sedang terbuka di program lain. Tutup dulu di sana, lalu simpan lagi.",
        $"{file} is open in another program. Close it there first, then save again.");

    public static string SheetNote(int transactions) => Say(
        $"Lembar {ReportText.Details} memuat {LedgerStrings.Count(transactions)}. Nominalnya tersimpan sebagai angka, jadi bisa dihitung ulang di Excel.",
        $"The sheet {ReportText.Details} has {LedgerStrings.Count(transactions)}. The amounts are stored as numbers, so you can calculate with them in Excel.");
}

internal static class SettingsStrings
{
    // Always in the language itself, so everybody finds their own.
    public const string Indonesian = "Bahasa Indonesia";
    public const string English = "English";

    /// <summary>The version without the number of the commit, which comes after a plus sign.</summary>
    private static readonly string Version =
        typeof(App).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()!.InformationalVersion.Split('+')[0];

    public static string Security => Say("Keamanan", "Security");

    public static string Password => Say("Kata sandi", "Password");

    public static string PasswordText => Say(
        "Dipakai untuk membuka aplikasi dan mengenkripsi data.",
        "Opens the application, and encrypts the data.");

    public static string ChangePassword => Say("Ganti kata sandi", "Change the password");

    public static string AutoLock => Say("Kunci otomatis", "Automatic lock");

    public static string AutoLockText => Say(
        "Aplikasi terkunci sendiri saat tidak dipakai atau saat laptop tidur.",
        "The application locks itself when nobody is using it, and when the laptop goes to sleep.");

    public static string RecoveryKey => Say("Kunci pemulihan", "Recovery key");

    public static string RenewRecoveryKey => Say("Buat kunci baru", "Make a new key");

    public static string Backup => "Backup";

    public static string Automatic => Say("Backup otomatis", "Automatic backup");

    public static string Restore => Say("Pulihkan data", "Restore data");

    public static string Elsewhere => Say("Salinan di luar laptop", "A copy outside the laptop");

    public static string CopyNow => Say("Salin sekarang", "Copy now");

    public static string Reminder => Say("Pengingat mingguan", "Weekly reminder");

    public static string ReminderText => Say(
        "Mengingatkan setiap minggu untuk menyalin backup ke luar laptop.",
        "Reminds you every week to copy a backup off this laptop.");

    public static string On => Say("Aktif", "On");

    public static string Off => Say("Mati", "Off");

    public static string Look => Say("Tampilan", "Appearance");

    public static string Theme => Say("Tema", "Theme");

    public static string ThemeText => Say("Kertas untuk siang hari, Karbon untuk malam hari.", "Paper for the day, Carbon for the night.");

    public static string Light => Say("Kertas", "Paper");

    public static string Dark => Say("Karbon", "Carbon");

    public static string FollowSystem => Say("Ikuti sistem", "Follow the system");

    public static string Language => Say("Bahasa", "Language");

    public static string LanguageText => Say(
        "Berlaku di semua halaman, laporan, dan kategori bawaan. Catatan yang kamu tulis sendiri tidak berubah.",
        "For all pages, reports, and built-in categories. What you have written yourself does not change.");

    public static string Data => "Data";

    public static string Demo => Say("Mode demo", "Demo");

    public static string DemoText => Say(
        "Menampilkan data contoh, misalnya untuk tangkapan layar. Data aslimu terkunci dan tidak berubah.",
        "Shows sample data, for a screenshot for example. Your own data is locked, and does not change.");

    public static string ShowTrash => Say("Lihat isi", "Look inside");

    public static string About => Say(
        $"{CommonStrings.AppName} {Version}. Aplikasi ini tidak pernah memakai internet, jadi cek sendiri versi barunya di github.com/TzyProgrammer/LocalCashbook.",
        $"{CommonStrings.AppName} {Version}. This application never uses the internet, so look for new versions yourself at github.com/TzyProgrammer/LocalCashbook.");

    public static string PasswordChanged => Say(
        "Kata sandi sudah diganti. Backup yang lama tetap dibuka dengan kata sandi lama.",
        "The password has been changed. Older backups still open with the old one.");

    public static string RecoveryKeyRenewed => Say(
        "Kunci pemulihan baru sudah berlaku. Kunci lama hanya masih berguna untuk backup yang lama.",
        "The new recovery key works from now on. The old one is only useful for older backups.");

    public static string CopyFailed => Say(
        "Salinan belum dibuat karena filenya gagal ditulis. Periksa flashdisk atau foldernya, lalu coba lagi.",
        "No copy was made, because the file could not be written. Check the USB stick or the folder, then try again.");

    private static string CopyAdvice => Say(
        "Simpan di flashdisk atau hard disk eksternal supaya data aman kalau laptop rusak.",
        "Keep it on a USB stick or an external drive, so the data survives when the laptop breaks.");

    public static string TrashText(int transactions) => transactions == 0
        ? Say(
            $"Kosong. Transaksi yang dihapus disimpan di sini selama {DeletedEntry.DaysKept} hari.",
            $"Empty. Deleted transactions are kept here for {DeletedEntry.DaysKept} days.")
        : Say(
            $"{LedgerStrings.Count(transactions)}. Dihapus permanen {DeletedEntry.DaysKept} hari setelah masuk ke sini.",
            $"{LedgerStrings.Count(transactions)}. Deleted for good {DeletedEntry.DaysKept} days after they came here.");

    public static string LocksAfter(int minutes) => Say(
        $"Setelah {AmountText.Format(minutes)} menit",
        minutes == 1 ? "After 1 minute" : $"After {AmountText.Format(minutes)} minutes");

    public static string RecoveryKeyText(DateOnly? madeOn)
    {
        var warning = Say(
            "Kunci lama tidak berlaku lagi setelah kamu membuat yang baru.",
            "The old key stops working once you make a new one.");
        return madeOn is { } date ? Say($"Dibuat {DateText.Full(date)}. {warning}", $"Made on {DateText.Full(date)}. {warning}") : warning;
    }

    public static string AutomaticText(DateTimeOffset? newest, DateOnly today)
    {
        var kept = Say("Tujuh salinan terakhir disimpan di laptop ini.", "The last seven copies are kept on this laptop.");
        return newest is { } moment
            ? Say($"Terakhir {DateText.Moment(moment, today)}. {kept}", $"Last one {DateText.Moment(moment, today)}. {kept}")
            : Say($"Dibuat setiap kali aplikasi terkunci atau ditutup. {kept}", $"Made whenever the application is locked or closed. {kept}");
    }

    public static string ElsewhereText(DateTimeOffset? copiedAt, DateOnly today) => copiedAt is { } moment
        ? Say($"Terakhir disalin {DateText.Moment(moment, today)}. {CopyAdvice}", $"Last copied {DateText.Moment(moment, today)}. {CopyAdvice}")
        : Say($"Belum pernah disalin. {CopyAdvice}", $"Never copied. {CopyAdvice}");

    public static string Copied(string folder) => Say($"Salinan tersimpan di {folder}.", $"The copy is in {folder}.");

    public static string CopiedToSameDrive(string folder) => Say(
        $"Salinan tersimpan di {folder}. Drive-nya sama dengan data aslinya, jadi salin juga ke flashdisk supaya aman kalau laptop rusak.",
        $"The copy is in {folder}. That is the same drive as the data itself, so make another copy on a USB stick in case the laptop breaks.");
}

internal static class PasswordStrings
{
    public static string Title => SettingsStrings.ChangePassword;

    public static string Current => Say("Kata sandi sekarang", "Current password");

    public static string Save => Say("Ganti", "Change");

    public static string CurrentMissing => Say("Ketik kata sandi yang sekarang dulu.", "Type the current password first.");

    public static string CurrentWrong => Say(
        "Kata sandi yang sekarang salah. Periksa Caps Lock, lalu coba lagi.",
        "The current password is wrong. Check Caps Lock, then try again.");

    public static string SameAsBefore => Say(
        "Kata sandi barunya masih sama dengan yang lama.",
        "The new password is still the same as the old one.");
}

internal static class RecoveryKeyStrings
{
    public static string Title => Say("Buat kunci pemulihan baru", "Make a new recovery key");

    public static string Text => Say(
        "Tulis kunci ini di kertas atau simpan di pengelola kata sandi, bukan di laptop ini. Kunci lama tetap berlaku sampai kamu menekan Pakai kunci ini.",
        "Write this key on paper or keep it in a password manager, not on this laptop. The old key keeps working until you press Use this key.");

    public static string Save => Say("Pakai kunci ini", "Use this key");

    public static string PasswordMissing => Say(
        "Ketik kata sandimu untuk memastikan ini memang kamu.",
        "Type your password, to make sure that it is you.");

    public static string PasswordWrong => Say(
        "Kata sandi salah. Periksa Caps Lock, lalu coba lagi.",
        "Wrong password. Check Caps Lock, then try again.");
}

internal static class RestoreStrings
{
    public static string Title => Say("Pulihkan data dari backup", "Restore data from a backup");

    public static string Text => Say(
        "Transaksi, dompet, pengaturan, dan kata sandi kembali seperti saat backup itu dibuat.",
        "Transactions, wallets, settings, and the password go back to what they were when the backup was made.");

    public static string ReplacesCurrent => Say(
        "Data yang sekarang disimpan dulu sebagai backup, jadi bisa dikembalikan lagi.",
        "The current data is saved as a backup first, so you can always go back.");

    public static string List => Say("Daftar backup", "List of backups");

    public static string Nothing => Say(
        "Belum ada backup otomatis di laptop ini. Pilih file backup dari flashdisk atau tempat lain.",
        "There is no automatic backup on this laptop yet. Choose a backup file from a USB stick or another place.");

    public static string ChooseFile => Say("Pilih file lain", "Choose another file");

    public static string ChooseFirstFile => Say("Pilih file backup", "Choose a backup file");

    public static string Secret => Say("Kata sandi saat backup itu dibuat", "The password from when that backup was made");

    public static string SecretHint => Say(
        "Kalau lupa, kunci pemulihan dari waktu itu juga bisa dipakai.",
        "If you forgot it, the recovery key from that time works too.");

    public static string Restore => Say("Pulihkan", "Restore");

    public static string Restoring => Say("Memulihkan...", "Restoring...");

    public static string NotChosen => Say("Pilih backup-nya dulu.", "Choose a backup first.");

    public static string SecretMissing => LockStrings.PasswordMissing;

    public static string WrongSecret => Say(
        "Kata sandi ini tidak cocok. Pakai kata sandi atau kunci pemulihan yang berlaku saat backup itu dibuat.",
        "This password does not match. Use the password or the recovery key from when that backup was made.");

    public static string Damaged => Say(
        "Backup ini rusak, jadi tidak ada yang diubah. Pilih backup lain.",
        "This backup is damaged, so nothing has been changed. Choose another one.");

    public static string NewerVersion => Say(
        "Backup ini dibuat oleh LocalCashbook versi yang lebih baru. Pasang versi terbaru untuk memulihkannya.",
        "This backup was made by a newer version of LocalCashbook. Install the latest version to restore it.");

    public static string Failed => Say(
        "Backup belum dipulihkan karena filenya gagal dibaca atau ditulis. Periksa sisa ruang di laptop, lalu coba lagi.",
        "The backup was not restored, because a file could not be read or written. Check the free space on the laptop, then try again.");

    public static string NotABackup(string file) => Say(
        $"{file} bukan backup LocalCashbook, atau isinya rusak. Pilih file lain.",
        $"{file} is not a LocalCashbook backup, or it is damaged. Choose another file.");

    /// <summary>Hari ini, pukul 20.15, or 17 Maret, pukul 21.02 (sebelum dipulihkan), or salinan.lcbackup.</summary>
    public static string Describe(BackupInfo backup, DateOnly today)
    {
        var moment = DateText.Moment(backup.CreatedAt, today);
        return backup.Kind switch
        {
            BackupKind.Copy => $"{Path.GetFileName(backup.Path)}, {moment}",
            BackupKind.Replaced => Say($"{Capitalize(moment)} (sebelum dipulihkan)", $"{Capitalize(moment)} (before a restore)"),
            _ => Capitalize(moment),
        };
    }

    public static string Restored(BackupInfo backup, DateOnly today)
    {
        var moment = DateText.Moment(backup.CreatedAt, today);
        return Say($"Data sudah kembali seperti backup {moment}.", $"The data is back to the backup from {moment}.");
    }

    private static string Capitalize(string text) => char.ToUpperInvariant(text[0]) + text[1..];
}

internal static class TrashStrings
{
    public static string Title => Say("Tempat sampah", "Trash");

    public static string Text => Say(
        $"Transaksi yang dihapus disimpan di sini selama {DeletedEntry.DaysKept} hari. Selama itu masih bisa dipulihkan, dan saldonya ikut kembali.",
        $"Deleted transactions are kept here for {DeletedEntry.DaysKept} days. Until then you can restore them, and the balances follow.");

    public static string List => Say("Transaksi yang dihapus", "Deleted transactions");

    public static string Date => ReportText.Date;

    public static string What => Say("Transaksi", "Transaction");

    public static string Category => ReportText.Category;

    public static string Amount => ReportText.Amount;

    public static string GoneOn => Say("Hilang pada", "Gone on");

    public static string Restore => RestoreStrings.Restore;

    public static string Empty => Say("Tempat sampah kosong.", "The trash is empty.");

    public static string Restored(string what, long amount) => Say(
        $"{what}, {CommonStrings.Rupiah(amount)}, sudah kembali ke buku kas.",
        $"{what}, {CommonStrings.Rupiah(amount)}, is back in the cashbook.");
}

internal static class CalendarStrings
{
    public static string Open => Say("Buka kalender", "Open the calendar");

    public static string PreviousMonth => Say("Bulan sebelumnya", "Previous month");

    public static string NextMonth => Say("Bulan berikutnya", "Next month");

    public static string Today => Say("Hari ini", "Today");
}

internal static class PeriodStrings
{
    public static string Mode => Say("Periode", "Period");

    public static string PerMonth => Say("Per bulan", "Per month");

    public static string PerYear => Say("Per tahun", "Per year");

    public static string AnyRange => Say("Rentang bebas", "Any range");

    public static string Previous => Say("Periode sebelumnya", "Previous period");

    public static string Next => Say("Periode berikutnya", "Next period");

    public static string Month => Say("Bulan", "Month");

    public static string Year => Say("Tahun", "Year");

    public static string Dates => Say("Tanggal", "Dates");

    public static string From => Say("Dari tanggal", "From");

    public static string To => Say("Sampai tanggal", "To");

    public static string Until => Say("sampai", "to");

    public static string Unreadable => Say(
        "Tanggal tidak terbaca. Tulis misalnya 18, 18/3, atau 18 Maret 2027.",
        "This date is not clear. Write for example 18, 18/3, or 18 March 2027.");

    public static string Reversed(DateOnly from, DateOnly to) => Say(
        $"Tanggal akhir {DateText.Compact(to)} lebih awal dari tanggal awal {DateText.Compact(from)}.",
        $"The last date, {DateText.Compact(to)}, comes before the first one, {DateText.Compact(from)}.");

    public static string NotYet(DateOnly from) => Say(
        $"{DateText.Compact(from)} belum terjadi, jadi belum ada yang bisa dihitung.",
        $"{DateText.Compact(from)} is still to come, so there is nothing to count yet.");
}

internal static class DashboardStrings
{
    public static string PerDay => Say("Pengeluaran per hari", "Expenses per day");

    public static string PerWeek => Say("Pengeluaran per minggu", "Expenses per week");

    public static string PerMonth => Say("Pengeluaran per bulan", "Expenses per month");

    public static string Today => Say("hari ini", "today");

    public static string NoSpending => Say("Belum ada pengeluaran di periode ini.", "No expenses in this period yet.");

    public static string Changed => Say("Perubahan", "Change");

    public static string Same => Say("sama", "same");

    public static string New => Say("baru", "new");

    public static string Months => Say("Per bulan, dalam juta", "Per month, in millions");

    public static string Highest(string when, long amount) => Say(
        $"Tertinggi {when}: {CommonStrings.Rupiah(amount)}",
        $"Highest was {when}: {CommonStrings.Rupiah(amount)}");

    public static string LargestCategory(string category, decimal share) => Say(
        $"{category} paling besar, {AmountText.Percent(share, 0)} dari semua pengeluaran",
        $"{category} is the largest, with {AmountText.Percent(share, 0)} of all expenses");

    public static string OtherCategories(int count) => Say($"{AmountText.Format(count)} kategori lain", $"{AmountText.Format(count)} other categories");

    public static string ComparedTo(string earlier) => Say($"Dibanding {earlier}", $"Compared with {earlier}");

    public static string MoreThanBefore(long amount) => Say($"{AmountText.Format(amount)} lebih", $"{AmountText.Format(amount)} more");

    public static string LessThanBefore(long amount) => Say($"{AmountText.Format(amount)} kurang", $"{AmountText.Format(amount)} less");

    public static string Balance(long amount) => Say($"Saldo {AmountText.Format(amount)}", $"Balance {AmountText.Format(amount)}");

    public static string BalanceOn(DateOnly day, string wallets) => Say(
        $"Per {DateText.DateAndMonth(day)}: {wallets}",
        $"On {DateText.DateAndMonth(day)}: {wallets}");

    public static string UntilToday(DateOnly today) => Say(
        $"*sampai tanggal {AmountText.Format(today.Day)}",
        $"*until {DateText.DateAndMonth(today)}");

    public static string Described(string what, long amount) => $"{what}: {CommonStrings.Rupiah(amount)}";

    public static string WithoutSpending(string when) => Say($"{when}: tidak ada pengeluaran", $"{when}: no expenses");

    public static string NotYet(string when) => Say($"{when}: belum terjadi", $"{when}: still to come");

    public static string DescribedMonth(string month, bool isIncome, long amount) => Say(
        $"{month}, {(isIncome ? "masuk" : "keluar")} {CommonStrings.Rupiah(amount)}",
        $"{month}, {(isIncome ? "income" : "expenses")} {CommonStrings.Rupiah(amount)}");

    public static string NothingToCompare(string earlier) => Say(
        $"Belum ada catatan {earlier} untuk dibandingkan.",
        $"There are no records of {earlier} to compare with.");

    public static string ChartDescription(string title, string details) => Say($"Grafik: {title}. {details}", $"Chart: {title}. {details}");
}

internal static class CatalogStrings
{
    public static string AddWallet => SetupStrings.AddWallet;

    public static string Wallet => ReportText.Wallet;

    public static string WalletName => SetupStrings.WalletNamePlaceholder;

    public static string Kind => SetupStrings.KindHeader;

    public static string OpeningBalance => SetupStrings.BalanceHeader;

    public static string Balance => Say("Saldo sekarang", "Current balance");

    public static string CheckedOn => Say("Terakhir disamakan", "Last matched");

    public static string NeverChecked => Say("Belum pernah", "Never");

    public static string Edit => Say("Ubah", "Edit");

    public static string Categories => Say("Kategori", "Categories");

    public static string CategoriesText => Say(
        "Kategori yang diarsipkan hilang dari pilihan, tetapi transaksi lamanya tetap utuh.",
        "Archived categories disappear from the choices, but their old transactions stay as they are.");

    public static string Expenses => Say("Pengeluaran", "Expenses");

    public static string Incomes => Say("Pemasukan", "Income");

    public static string AddCategory => Say("Tambah kategori", "Add a category");

    public static string Category => ReportText.Category;

    public static string CategoryName => Say("Nama kategori", "Name of the category");

    public static string Usage => Say("Dipakai", "Used");

    public static string Unused => Say("Belum dipakai", "Not used yet");

    public static string Archived => Say("Diarsipkan", "Archived");

    public static string Archive => Say("Arsipkan", "Archive");

    public static string Unarchive => Say("Pakai lagi", "Use again");

    public static string Automatic => Say("Terisi otomatis", "Automatic");

    public static string AddWalletHint => Say(
        "Isi saldo awal 0 kalau uangnya akan dipindahkan dari dompet lain.",
        "Leave the opening balance at 0 when the money comes from another wallet.");

    public static string EditWalletHint => Say(
        "Mengubah saldo awal ikut mengubah semua saldo setelahnya.",
        "A different opening balance changes every balance after it.");

    public static string EditCategoryHint => Say(
        "Nama baru juga dipakai di semua transaksi lamanya.",
        "The new name also shows on all of its old transactions.");

    public static string NameMissing => Say("Beri nama dulu.", "Give it a name first.");

    public static string EditLabel(string name) => Say($"Ubah {name}", $"Edit {name}");

    public static string Used(int transactions) => transactions == 0 ? Unused : LedgerStrings.Count(transactions);

    public static string WalletSaved(string name) => Say($"Dompet {name} tersimpan.", $"The wallet {name} is saved.");

    public static string CategoryAdded(string name) => Say($"Kategori {name} ditambahkan.", $"The category {name} is added.");

    public static string CategoryRenamed(string name) => Say($"Nama kategorinya sekarang {name}.", $"The category is now called {name}.");

    public static string CategoryArchived(string name) => Say(
        $"{name} diarsipkan. Transaksi lamanya tetap ada.",
        $"{name} is archived. Its old transactions are still there.");

    public static string CategoryUnarchived(string name) => Say($"{name} bisa dipilih lagi.", $"{name} can be chosen again.");

    public static string WalletNameTaken(string name) => Say($"Sudah ada dompet bernama {name}.", $"There is already a wallet named {name}.");

    public static string CategoryNameTaken(string name) => Say(
        $"Kategori {name} sudah ada. Kalau sedang diarsipkan, tekan Pakai lagi di barisnya.",
        $"The category {name} already exists. If it is archived, press Use again on its line.");
}

internal static class ReconcileStrings
{
    public static string Title => Say("Samakan saldo", "Match balances");

    public static string Text => Say(
        "Hitung uang yang benar-benar ada di tiap dompet, lalu tulis di kolom kuning.",
        "Count the money that is really in each wallet, then write it in the yellow column.");

    public static string Wallet => ReportText.Wallet;

    public static string Recorded => Say("Di aplikasi", "In the app");

    public static string Actual => Say("Sebenarnya", "Counted");

    public static string Difference => ReportText.Difference;

    public static string Match => Say("Cocok", "Match");

    public static string NotReadable => Say("Belum terbaca", "Not clear yet");

    public static string Save => Say("Samakan", "Match");

    public static string Unreadable => Say(
        "Ada nominal yang belum terbaca. Contoh: 94000 atau 94rb.",
        "One of the amounts is not clear yet. For example: 94000 or 94k.");

    public static string NothingToRecord => Say(
        "Semua dompet sudah cocok. Tidak ada yang perlu dicatat.",
        "All wallets match. There is nothing to record.");

    public static string Done => Say(
        "Saldo di aplikasi sekarang sama dengan uang yang sebenarnya.",
        "The balances in the app are now the same as the real money.");

    public static string ActualIn(string wallet) => Say($"Uang sebenarnya di {wallet}", $"Money counted in {wallet}");

    public static string Missing(long amount) => DashboardStrings.LessThanBefore(amount);

    public static string LeftOver(long amount) => DashboardStrings.MoreThanBefore(amount);

    /// <summary>What is about to be recorded, so nobody is surprised by it afterwards.</summary>
    public static string Announcement(long missing, long leftOver)
    {
        var expense = Say($"{CommonStrings.Rupiah(missing)} sebagai pengeluaran", $"{CommonStrings.Rupiah(missing)} as an expense");
        var income = Say($"{CommonStrings.Rupiah(leftOver)} sebagai pemasukan", $"{CommonStrings.Rupiah(leftOver)} as income");
        return (missing, leftOver) switch
        {
            (0, 0) => NothingToRecord,
            (_, 0) => WillRecord(expense),
            (0, _) => WillRecord(income),
            _ => WillRecord(Say($"{expense} dan {income}", $"{expense} and {income}")),
        };

        static string WillRecord(string what) => Say(
            $"Aplikasi akan mencatat {what}, dengan kategori Tidak tercatat.",
            $"The app will record {what}, under the category Unrecorded.");
    }
}

internal static class LedgerStrings
{
    public static string Date => ReportText.Date;

    public static string Category => ReportText.Category;

    public static string Note => ReportText.Note;

    public static string Wallet => ReportText.Wallet;

    public static string Income => ReportText.TypeOf(EntryType.Income);

    public static string Expense => ReportText.TypeOf(EntryType.Expense);

    public static string Balance => Say("Saldo", "Balance");

    public static string Transfer => ReportText.TypeOf(EntryType.Transfer);

    public static string IncomeAmount => Say("Nominal masuk", "Income amount");

    public static string ExpenseAmount => Say("Nominal keluar", "Expense amount");

    public static string TransferAmount => Say("Nominal transfer", "Transfer amount");

    public static string TransferAmountPlaceholder => Say("Nominal, misalnya 500rb", "Amount, for example 500k");

    public static string Fee => Say("Biaya admin", "Fee");

    public static string FeePlaceholder => Say("Biaya", "Fee");

    public static string RouteLabel => Say("Dari dompet, ke dompet", "From wallet, to wallet");

    public static string Rows => Say("Daftar transaksi", "List of transactions");

    public static string Categories => Say("Daftar kategori", "List of categories");

    public static string OpenCategories => Say("Buka daftar kategori", "Open the list of categories");

    public static string PreviousMonth => CalendarStrings.PreviousMonth;

    public static string NextMonth => CalendarStrings.NextMonth;

    public static string AllMonths => Say("Semua bulan", "All months");

    public static string AllWallets => Say("Semua dompet", "All wallets");

    public static string AllTypes => Say("Semua jenis", "All types");

    public static string FilterWallet => Say("Saring dompet", "Filter by wallet");

    public static string FilterType => Say("Saring jenis", "Filter by type");

    public static string Search => Say("Cari transaksi", "Search transactions");

    public static string SearchPlaceholder => Say("Cari catatan, kategori, tanggal", "Search notes, categories, dates");

    public static string ClearSearch => Say("Kosongkan pencarian", "Clear the search");

    public static string Undo => Say("Urungkan", "Undo");

    public static string Edit => CatalogStrings.Edit;

    public static string Delete => Say("Hapus", "Delete");

    public static string WriteTransfer => Say("Transfer antardompet", "Transfer between wallets");

    public static string Ready => Say(
        "Baris kuning siap diisi. Nominal boleh ditulis 25rb atau 1,2jt.",
        "The yellow line is ready. An amount can be written as 25k or 1.2m.");

    public static string EmptyLedger => Say(
        "Buku kas masih kosong. Tulis transaksi pertamamu di baris kuning, misalnya Makan 25rb.",
        "The cashbook is still empty. Write your first transaction in the yellow line, for example Food 25k.");

    public static string NothingFound => Say(
        "Tidak ada transaksi yang cocok. Coba kata lain, atau kosongkan pencarian dan saringannya.",
        "No transactions match. Try another word, or clear the search and the filters.");

    public static string TransferHint => Say(
        "Transfer tidak dihitung sebagai pengeluaran. Hanya biaya adminnya yang masuk kolom Keluar.",
        "A transfer does not count as an expense. Only its fee goes in the Expense column.");

    public static string EditHint => Say(
        "Ubah di baris kuning, lalu tekan Enter untuk menyimpan. Tekan Esc untuk batal.",
        "Change it in the yellow line, then press Enter to save. Press Esc to cancel.");

    public static string FeeSelected => Say(
        "Biaya admin ini satu paket dengan transfernya, jadi keduanya diubah atau dihapus bersama.",
        "This fee belongs to its transfer, so both are changed or deleted together.");

    public static string Undone => Say("Dibatalkan. Buku kas kembali seperti semula.", "Undone. The cashbook is back to what it was.");

    public static string DateUnreadable => Say(
        "Tanggal tidak terbaca. Tulis misalnya 18, 18/3, atau 18 Maret.",
        "This date is not clear. Write for example 18, 18/3, or 18 March.");

    public static string AmountUnreadable => Say(
        "Nominal tidak terbaca. Contoh: 25000, 25rb, atau 1,2jt.",
        "This amount is not clear. For example: 25000, 25k, or 1.2m.");

    public static string AmountMissing => Say(
        "Tulis nominal di kolom Masuk atau Keluar. Nominal harus lebih dari nol.",
        "Write an amount in the Income or Expense column. It has to be more than zero.");

    public static string CategoryMissing => Say("Pilih kategori dulu, misalnya Makan.", "Choose a category first, for example Food.");

    public static string CategoryArchived => Say(
        "Kategori ini sudah diarsipkan. Pilih kategori lain.",
        "This category is archived. Choose another one.");

    public static string TransferAmountMissing => Say(
        "Tulis nominal transfer dulu, misalnya 500rb.",
        "Write the amount of the transfer first, for example 500k.");

    public static string FeeUnreadable => Say(
        "Biaya admin tidak terbaca. Contoh: 1000 atau 1rb.",
        "This fee is not clear. For example: 1000 or 1k.");

    public static string Filtered => Say("sesuai saringan", "matching the filter");

    private static string ConfirmHint => Say("Tekan Enter atau Simpan.", "Press Enter or Save.");

    public static string Count(int transactions) => Say(
        $"{AmountText.Format(transactions)} transaksi",
        transactions == 1 ? "1 transaction" : $"{AmountText.Format(transactions)} transactions");

    public static string UntilDay(DateOnly date) => Say($"sampai {DateText.DayAndMonth(date)}", $"until {DateText.DayAndMonth(date)}");

    public static string Route(string from, string to) => Say($"{from} ke {to}", $"{from} to {to}");

    /// <summary>The columns for income and expenses stay empty for a transfer, so its amount goes with the note.</summary>
    public static string TransferNote(string note, long amount) => note.Length == 0 ? CommonStrings.Rupiah(amount) : $"{note}, {CommonStrings.Rupiah(amount)}";

    /// <summary>What a transfer is usually called, so the owner does not have to write it down.</summary>
    public static string DefaultTransferNote(Wallet from, Wallet to) => (from.Kind, to.Kind) switch
    {
        (_, WalletKind.Ewallet) => Say($"Isi {to.Name}", $"Top up {to.Name}"),
        (_, WalletKind.Cash) => Say("Tarik tunai", "Cash withdrawal"),
        (WalletKind.Cash, WalletKind.Bank) => Say("Setor tunai", "Cash deposit"),
        _ => Say("Pindah dana", "Moved money"),
    };

    public static string IncomePreview(long amount, string wallet) => Say(
        $"Masuk {CommonStrings.Rupiah(amount)} ke {wallet}. {ConfirmHint}",
        $"{CommonStrings.Rupiah(amount)} into {wallet}. {ConfirmHint}");

    public static string ExpensePreview(long amount, string wallet) => Say(
        $"Keluar {CommonStrings.Rupiah(amount)} dari {wallet}. {ConfirmHint}",
        $"{CommonStrings.Rupiah(amount)} out of {wallet}. {ConfirmHint}");

    public static string TransferPreview(long amount, string route, long fee) => $"{Transfer} {CommonStrings.Rupiah(amount)}, {route}{WithFee(fee)}. {ConfirmHint}";

    public static string Selected(string what, long amount, DateOnly date) => $"{what}, {CommonStrings.Rupiah(amount)}, {DateText.DayAndMonth(date)}.";

    public static string Saved(string what, EntryType type, long amount, long fee) => type switch
    {
        EntryType.Income => Say($"Tersimpan. {what}, masuk {CommonStrings.Rupiah(amount)}.", $"Saved. {what}, income of {CommonStrings.Rupiah(amount)}."),
        EntryType.Expense => Say($"Tersimpan. {what}, keluar {CommonStrings.Rupiah(amount)}.", $"Saved. {what}, expense of {CommonStrings.Rupiah(amount)}."),
        _ => Say($"Tersimpan. {what}, {CommonStrings.Rupiah(amount)}{WithFee(fee)}.", $"Saved. {what}, {CommonStrings.Rupiah(amount)}{WithFee(fee)}."),
    };

    public static string Deleted(string what) => Say($"{what} dipindahkan ke tempat sampah.", $"{what} is in the trash now.");

    public static string DeletedWithFee(string what) => Say(
        $"{what} dan biaya adminnya dipindahkan ke tempat sampah.",
        $"{what} and its fee are in the trash now.");

    public static string DateInFuture(DateOnly date) => Say(
        $"{DateText.DayAndMonth(date)} belum terjadi. Buku kas hanya mencatat yang sudah terjadi.",
        $"{DateText.DayAndMonth(date)} is still to come. The cashbook only records what has already happened.");

    public static string CategoryUnknown(string text) => Say(
        $"Kategori \"{text}\" belum ada. Pilih dari daftar, atau tambahkan di halaman Dompet dan kategori.",
        $"There is no category \"{text}\" yet. Choose from the list, or add it on the page Wallets and categories.");

    public static string CategoryIsForExpenses(string category) => Say(
        $"{category} adalah kategori pengeluaran. Tulis nominalnya di kolom Keluar.",
        $"{category} is a category for expenses. Write the amount in the Expense column.");

    public static string CategoryIsForIncome(string category) => Say(
        $"{category} adalah kategori pemasukan. Tulis nominalnya di kolom Masuk.",
        $"{category} is a category for income. Write the amount in the Income column.");

    private static string WithFee(long fee) => fee == 0 ? string.Empty : Say($", biaya {CommonStrings.Rupiah(fee)}", $", fee {CommonStrings.Rupiah(fee)}");
}

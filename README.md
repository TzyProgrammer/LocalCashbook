# LocalCashbook

An offline desktop cashbook for personal income and expenses. One person, one computer, one encrypted file. No account, no server, no internet connection.

The interface is in Indonesian and in English. Amounts are in rupiah, because it is made for daily use in Indonesia.

![The ledger of one month, with a new transaction being typed in the yellow line](docs/images/ledger.png)

*The figures in every picture are made up. They come from the demo inside the application.*

## Status

All planned features are finished, and the first trial has been worked into them. The release candidate is being tested now, and version 1.0 is planned for 31 December 2026.

| Stage | Contents | State |
| --- | --- | --- |
| 1. Foundation | Encrypted ledger, password, recovery key, first run, automatic lock | Done |
| 2. Ledger | Recording, transfers, editing, undo, search, filters | Done |
| 3. Dashboard | Wallets, categories, matching balances, charts, analysis | Done |
| 4. Reports and backup | Reports, encrypted backup and restore, settings | Done |
| 5. Finishing | Trash, dark theme, demo, installer | Done |
| 6. After the first trial | English, calendar and category list, PDF instead of Word, reports with a password | Done |

What it has to do, and how that is checked, is in [docs/requirements.md](docs/requirements.md). How it is built, and why, is in [docs/design.md](docs/design.md).

## Installing

Download the file for your system from the [releases](https://github.com/TzyProgrammer/LocalCashbook/releases). Nothing else has to be installed.

| System | File | What to do |
| --- | --- | --- |
| Windows 10 and 11 | `…-win-x64-setup.exe` | Open it. It needs no administrator |
| Linux, experimental | `…-linux-x64.tar.gz` | Unpack it and run `LocalCashbook` |
| macOS 14 and newer, experimental | `…-osx-arm64.zip` for Apple silicon, `…-osx-x64.zip` for Intel | Unpack it and move the application to Applications |

The packages are not signed, because a certificate costs money every year. That is why the system asks for confirmation the first time:

- *Windows* shows "Windows protected your PC". Choose *More info*, then *Run anyway*.
- *Smart App Control*, which is on in some installations of Windows 11, can block the installer without offering *Run anyway*. It has no exception for a single application. It can only be turned off as a whole, in Windows Security under *App & browser control*, and that lowers the protection against every other program too.
- *macOS* refuses to open the application. Go to System Settings, Privacy & Security, and choose *Open Anyway*.

To make sure that a download is exactly the file from this page, compare it with `SHA256SUMS.txt`:

```powershell
Get-FileHash .\LocalCashbook-1.0.0-win-x64-setup.exe
```

A new version is installed over the old one. The application never looks for updates by itself, because it never uses the internet. Its own version is at the bottom of the settings. Removing the application leaves the ledger and its backups alone.

The application starts in Indonesian. *English* at the top right of the first screen changes that, and so does the language in the settings, at any time. The categories that came with the application change along. What somebody has written stays as it is.

To look around first, choose *Try it with sample data first* on the first screen. The demo has half a year of made-up transactions and keeps nothing.

## Recording a transaction

Everything is written in the yellow line, and the keyboard is enough: `foo` Enter, `Fried rice` Enter, `22k` Enter. The date and the wallet stay the same for the next one, amounts can be written as `22k` or `1.2m` (`22rb` or `1,2jt` in Indonesian), and the category already decides whether the amount is income or an expense.

With the mouse, a click on the date opens a calendar, and a click on the category opens a list with all of them.

| Key | What it does |
| --- | --- |
| Enter | Go to the next column, and save at the end |
| Arrow down | Open the calendar in the date, or the list in the category |
| Ctrl + N | Go to the yellow line |
| Ctrl + T | Move money between two wallets, with an admin fee if there is one |
| Ctrl + F | Search the notes, categories, wallets, and dates of every month |
| Ctrl + Z | Take back the last change |
| Ctrl + L | Lock |

In the list, the arrow keys choose a transaction, Enter changes it, and Delete moves it to the trash. From there it can be restored for 30 days.

## Seeing where the money goes

![The dashboard of one month, with the spending per day and per category](docs/images/dashboard.png)

The dashboard is about a month, a year, or any two dates. It shows income, expenses, the savings rate, the average per day, four charts, and the five largest expenses. A month that is not over yet is compared with the same days of the month before, so the difference means something from the first week.

A forgotten transaction does not spoil the figures for long. *Match balances* compares every wallet with the money that is really in it, and records what is missing or left over.

There are two themes, *Paper* for the day and *Carbon* for the night. This is the same page in the other theme, and in the other language:

![The same dashboard in the dark theme, in Indonesian](docs/images/dashboard-dark.png)

## Reports as PDF and Excel

![The pages of a PDF report next to the choices for it](docs/images/reports.png)

A report is about a month, a year, or any two dates, and the page shows what the file is going to look like.

- *PDF* gives A4 pages with a summary in words, the figures, the categories, two charts, and the five largest expenses.
- *Excel* gives a workbook with three sheets. The totals are formulas over the list of transactions, so they follow when something in that list is changed.

A report can get a password of its own. Then the file is encrypted with AES-256, in the way that Excel and PDF readers understand, and only opens with that password. The application does not keep it. Without a password, anyone who has the file can read it, and the page says so.

## Backup and restore

A backup is made by itself when the ledger is locked or closed, on every day that something has changed. The last seven are kept next to the ledger. That helps after a mistake, but not when the laptop breaks, so once a week the application asks to copy one to a USB stick or another disk.

A `.lcbackup` file is encrypted like the ledger itself, and opens with the password or the recovery key from the moment it was made. On another computer, choose *Have a backup? Restore your data* on the first screen. Restoring over an existing ledger saves that one first, so it can be taken back.

Every time the ledger is opened, the whole file is checked. A damaged one can be replaced by a backup right there, and is moved aside instead of deleted.

## What protects the data

![The locked application, asking for a password](docs/images/locked.png)

- The ledger is an SQLite database in SQLCipher 4 format, encrypted with AES-256 and a random data key.
- The data key is stored only in wrapped form (AES-256-GCM): once with a key made from the password, once with one made from the recovery key. Both are derived with Argon2id, using the second option recommended in RFC 9106 (64 MiB, 3 passes, 4 lanes).
- The password and the recovery key are never stored.
- The application locks itself after one, five, or fifteen minutes without input, and when Windows goes to sleep.
- The application contains no networking code. An automated check runs it on every change and fails if it tries to open an internet connection.
- A backup is encrypted too. Without the password, it only shows when it was made and how many transactions it has.
- Larger changes are written to a new file first and swapped in at the end, so a crash leaves the old data or the new data, never a mix.

It does not protect a computer that is already unlocked or infected with malware, and it does not protect a report that was saved without a password.

## Build and test

You need the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0).

```sh
dotnet run --project src/LocalCashbook.App
dotnet test
```

The tests include the complete application, used with only a keyboard. Set `SCREENSHOTS` to the full path of a folder to keep pictures of every screen they visit.

The rules and conventions of the project are in [CONTRIBUTING.md](CONTRIBUTING.md).

## How the code is organized

| Folder | Contents |
| --- | --- |
| `src/LocalCashbook.Core` | Data, money rules, and encryption. It does not know that a user interface exists. |
| `src/LocalCashbook.App` | The screens, built with [Avalonia](https://avaloniaui.net) and MVVM. |
| `tests` | Tests for both, run on Windows, Linux, and macOS for every change. |
| `installer` | What turns the application into something to install. |
| `tools` | The script that made the font for the reports. |
| `docs` | The requirements and the design. |

Your data is kept outside this folder: in `%LOCALAPPDATA%\LocalCashbook` on Windows, `~/.local/share/LocalCashbook` on Linux, and `~/Library/Application Support/LocalCashbook` on macOS.

A Debug build, which is what `dotnet run` and F5 start, keeps its own data in `LocalCashbook.Debug` next to that folder and says so in its title bar. Trying something out never touches the real ledger. To start over, close the application and delete that folder.

## License

The code is available under the [MIT license](LICENSE). The libraries, typeface, and icons it uses are listed in [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).

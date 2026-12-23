# LocalCashbook

An offline desktop cashbook for personal income and expenses. One person, one computer, one encrypted file. No account, no server, no internet connection.

The interface is in Indonesian, because it is made for daily use in Indonesia. The code and this page are in English.

![The ledger of one month, with a new transaction being typed in the yellow line](docs/images/ledger.png)

*The figures in every picture are made up.*

## Status

Work in progress. Version 1.0 is planned for 31 December 2026.

| Stage | Contents | State |
| --- | --- | --- |
| 1. Foundation | Encrypted ledger, password, recovery key, first run, automatic lock | Done |
| 2. Ledger | Recording, transfers, editing, undo, search, filters | Done |
| 3. Dashboard | Wallets, categories, matching balances, charts, analysis | Next |
| 4. Reports and backup | Excel, Word, encrypted backup and restore | Planned |
| 5. Finishing | Trash, dark theme, demo mode, installer | Planned |

## Recording a transaction

Everything is written in the yellow line, and the keyboard is enough: `mak` Enter, `Nasi padang` Enter, `25rb` Enter. The date and the wallet stay the same for the next one, amounts can be written as `25rb` or `1,2jt`, and the category already decides whether the amount is income or an expense.

| Key | What it does |
| --- | --- |
| Enter | Go to the next column, and save at the end |
| Ctrl + N | Go to the yellow line |
| Ctrl + T | Move money between two wallets, with an admin fee if there is one |
| Ctrl + F | Search the notes, categories, wallets, and dates of every month |
| Ctrl + Z | Take back the last change |
| Ctrl + L | Lock |

In the list, the arrow keys choose a transaction, Enter changes it, and Delete removes it.

## What protects the data

![The locked application, asking for a password](docs/images/locked.png)

- The ledger is an SQLite database in SQLCipher 4 format, encrypted with AES-256 and a random data key.
- The data key is stored only in wrapped form (AES-256-GCM): once with a key made from the password, once with one made from the recovery key. Both are derived with Argon2id, using the second option recommended in RFC 9106 (64 MiB, 3 passes, 4 lanes).
- The password and the recovery key are never stored.
- The application locks itself after five minutes without input, and when Windows goes to sleep.
- The application contains no networking code. An automated check runs it on every change and fails if it tries to open an internet connection.
- Larger changes are written to a new file first and swapped in at the end, so a crash leaves the old data or the new data, never a mix.

It does not protect a computer that is already unlocked or infected with malware.

## Build and test

You need the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0).

```sh
dotnet run --project src/LocalCashbook.App
dotnet test
```

The tests include the complete application, used with only a keyboard. Set `SCREENSHOTS` to a folder name to keep pictures of every screen they visit.

The rules and conventions of the project are in [CONTRIBUTING.md](CONTRIBUTING.md).

## How the code is organized

| Folder | Contents |
| --- | --- |
| `src/LocalCashbook.Core` | Data, money rules, and encryption. It does not know that a user interface exists. |
| `src/LocalCashbook.App` | The screens, built with [Avalonia](https://avaloniaui.net) and MVVM. |
| `tests` | Tests for both, run on Windows, Linux, and macOS for every change. |

Your data is kept outside this folder: in `%LOCALAPPDATA%\LocalCashbook` on Windows, `~/.local/share/LocalCashbook` on Linux, and `~/Library/Application Support/LocalCashbook` on macOS.

## License

The code is available under the [MIT license](LICENSE). The libraries, typeface, and icons it uses are listed in [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).

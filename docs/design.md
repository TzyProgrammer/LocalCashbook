# Design

How LocalCashbook is built, and why. What it has to do is in [requirements.md](requirements.md).

## Decisions

| Subject | Choice | Why |
| --- | --- | --- |
| Platform | .NET 10 and Avalonia | One code base for Windows, Linux, and macOS that looks the same everywhere, and lighter than Electron |
| Code | Two projects, Core and App | The rules for money can be tested without opening a window |
| Database | SQLite with plain SQL, without an ORM | There are five tables, and a balance is easier to follow as SQL |
| Encryption | SQLite3 Multiple Ciphers, in SQLCipher 4 format | An open format. Other tools can still read the ledger if this library disappears |
| Password | Argon2id, which opens one random data key | The password can be changed without writing the ledger again |
| Charts | Drawn by the application itself | The same drawing is used on the screen and in the PDF |
| Reports | ClosedXML for Excel. The PDF is the preview itself, drawn by Skia | No Microsoft Office is needed, and what the screen shows is exactly what the file has |
| Password of a report | Written here, after ISO 32000-2 for PDF and MS-OFFCRYPTO for Excel | The free libraries that can do it have a license that does not fit, or an old kind of encryption |
| Installer | Inno Setup | It needs no administrator, and GitHub already has it |

## Architecture

```mermaid
flowchart LR
    subgraph App["LocalCashbook.App"]
        Views --> ViewModels
        Views --> Charts
        ViewModels --> Charts
    end
    subgraph Core["LocalCashbook.Core"]
        Contracts --- Rules
        Contracts --> Storage
        Contracts --> Reporting
    end
    ViewModels --> Contracts
    Storage --> Ledger[("ledger-1.db, encrypted")]
    Storage --> Keys["keys.json"]
    Storage --> Backups["backups/*.lcbackup"]
    Reporting --> Files["report.pdf, report.xlsx"]
```

There is no arrow to the internet, because there is no code for it. Tests fail when Core refers to Avalonia, or when anything refers to a network library.

App only talks to Core through seven interfaces:

| Interface | Task |
| --- | --- |
| `IVault` | Password, recovery key, locking |
| `ILedger` | Recording, changing, deleting, searching, the trash |
| `ICatalog` | Wallets, categories, matching balances |
| `IInsights` | The figures and the content of the charts |
| `IReports` | Excel and PDF, with a password if there is one |
| `IBackups` | Making and restoring backups |
| `ISettings` | The choices of the owner |

A mistake of the user is not an exception. Core returns the reason why it refuses something, and App turns that into a sentence on the screen.

### One transaction

1. Someone presses Enter in the yellow line.
2. The view model turns `25rb` into 25000 and calls `ILedger.AddAsync`.
3. Core checks the rules, saves the transaction, and returns it.
4. The new line appears with its balance, the totals follow, and there is a button to undo.

All of this happens outside the thread that draws the window, so it never freezes.

## Data

A balance is never stored. It is always calculated from the opening balance and the transactions, so the two cannot disagree.

```mermaid
erDiagram
    wallets ||--o{ transactions : "pays or receives"
    categories |o--o{ transactions : "groups"
    transactions |o--o| transactions : "is the fee of"
    wallets ||--o{ balance_checks : "was compared"
    transactions |o--o{ balance_checks : "corrects"
    wallets {
        text name
        text kind
        integer opening_balance
    }
    categories {
        text name
        text type
        integer archived
    }
    transactions {
        text date
        text type
        integer amount
        text note
        text deleted_at
    }
    balance_checks {
        text checked_on
        integer actual_balance
    }
```

The database guards its own rules, whatever the code does: an amount is more than zero, a date exists, a category fits its type, a transfer goes to another wallet, and nothing that is in use can be deleted. The fifth table, `settings`, holds a few choices. The complete schema is in [`0001.sql`](../src/LocalCashbook.Core/Storage/Migrations/0001.sql). Every later version adds a numbered file and never changes an older one.

Deleting fills in `deleted_at`. A transaction with a date there does not count anywhere, except in the trash, where it stays for 30 days.

## Encryption

```mermaid
flowchart LR
    P["Password"] -- Argon2id --> K1["Key 1"]
    R["Recovery key"] -- Argon2id --> K2["Key 2"]
    K1 -- "AES-256-GCM" --> D["Data key, 256 random bits"]
    K2 -- "AES-256-GCM" --> D
    D -- "AES-256" --> L[("The ledger")]
```

`keys.json` holds the data key twice, wrapped once with each key. Without the password or the recovery key, nothing in it is of any use.

- Argon2id uses 64 MiB, 3 passes, and 4 lanes, the second option that RFC 9106 recommends. A test compares it with the vector in that document.
- AES-GCM also proves that nothing was changed, so a wrong password is noticed without touching the ledger.
- The recovery key has 24 characters from an alphabet of 31, about 119 bits. Characters that look alike are left out.
- After five wrong passwords there is a pause of one minute.
- Locking closes the database, wipes the data key from memory, and empties the window.
- A new recovery key also means a new data key, so the ledger is encrypted again. An old copy cannot open the new ledger.

### What it protects against

| It protects | It does not protect |
| --- | --- |
| A stolen laptop, disk, or backup | A computer that is unlocked while someone else uses it |
| Someone who looks at the files | A computer with malware |
| Leaving the laptop without locking it | A report that was saved without a password |
| Forgetting the password | Losing the password and the recovery key together |

### A report with a password

The password of a report has nothing to do with the one of the ledger, and is forgotten as soon as the page closes.

- *Excel* files get the encryption of Excel itself: AES-256 with a key that takes 100,000 rounds of SHA-512 to make, and a checksum over the whole file.
- *PDF* files get the AES-256 of PDF 2.0. Skia writes the pages, and Core writes that file again with every text and every stream encrypted.
- A locked file is encrypted in memory. The readable version never reaches the disk.
- Tests open both kinds with the right and the wrong password. The PDF is read by another library, and the Excel file by a reader that was written from the specification for the tests.

## Keeping the data safe

- SQLite writes with `synchronous=FULL`, so what the screen calls saved is on the disk.
- A large change is written to a new file first. Only when that is complete does `keys.json` point to it. Pulling the plug halfway leaves the old ledger.
- The whole file is checked every time it is opened.
- A backup is made when the ledger is locked, on days that something has changed. The last seven are kept.
- A `.lcbackup` file is a ZIP file with the encrypted ledger, its keys, and a manifest with a checksum of both.
- Restoring first saves what it replaces.
- Only one application can use a data folder at the same time.

## The window

There is one window with a menu on the left. The lock screen replaces all of it, so nothing is left behind it.

- *Themes:* Kertas (paper) and Karbon (carbon paper) are two sets of colours with the same names. A view only uses names. The choice is kept in a small file next to the ledger, because the lock screen already needs it.
- *Languages:* every text stands in the code in Indonesian and in English, next to each other. After a change, the whole screen is made again. The categories that came with the application are renamed in the ledger, as long as the owner has not changed them.
- *Reports:* the preview consists of real pages. The same pages are drawn into the PDF, always in the colours of paper.
- *Demo:* the same screens on a ledger in memory, filled with half a year of a person who does not exist. The real ledger is locked in the meantime, and afterwards it needs the password again.
- *Automatic lock:* the time of the last key press or mouse movement is compared with the clock, so it also works after the computer has slept.

## Tests

| Kind | What it does |
| --- | --- |
| Rules | The worked example, amounts and dates as people type them |
| Storage | The rules of the database, filters, the trash, restoring, damaged files, a full disk |
| Security | Wrong passwords, new keys, and whether anything can be read from the files |
| Reports | Opens the files again, also those with a password, and compares the totals with the dashboard |
| Screens | The complete application with only a keyboard, in both themes, in both languages, and in the smallest window |
| Speed | 20,000 transactions against the limits in the requirements, while nothing else is running |

They run on Windows, Linux, and macOS for every change. Another check starts the application on Linux and watches every connection it tries to make.

## Releases

A tag such as `v1.0.0` starts the [release workflow](../.github/workflows/release.yml). It runs all tests, makes the packages, installs and removes the one for Windows on a real Windows computer, and publishes everything with checksums. The packages contain .NET itself, so nothing else has to be installed.

| System | Package | Data folder |
| --- | --- | --- |
| Windows 10 and 11 | `…-win-x64-setup.exe` | `%LOCALAPPDATA%\LocalCashbook` |
| Linux | `…-linux-x64.tar.gz` | `~/.local/share/LocalCashbook` |
| macOS 14 and newer | `…-osx-arm64.zip`, `…-osx-x64.zip` | `~/Library/Application Support/LocalCashbook` |

Removing the application never removes the data folder.

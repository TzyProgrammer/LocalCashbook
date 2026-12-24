# Working on LocalCashbook

## Commands

```sh
dotnet build
dotnet test                                # everything, a few minutes
dotnet run --project src/LocalCashbook.App
dotnet format --verify-no-changes          # also checked on GitHub
```

`global.json` pins the .NET 10 SDK. Warnings are errors.

## Rules that must not be broken

- The application never opens a network connection. Do not add networking code, telemetry, or update checks.
- Never store the password, the recovery key, or the data key. Never write them, or any transaction, to a log.
- Never commit real financial data. Ledgers live outside this folder. Examples and tests use made-up figures.
- Only a Release build opens the real ledger. A Debug build has a data folder of its own; a test checks this.
- Do not start an empty ledger over files that cannot be read. Show the "unreadable" screen instead.
- Balances are always calculated from the transactions, never stored.
- Only delete a backup that the application made by itself. Any other file in that folder belongs to the owner.

## How the code is organized

- `src/LocalCashbook.Core` holds data, money rules, and encryption. It must not reference Avalonia; a test checks this.
- `src/LocalCashbook.App` holds the screens. It talks to Core only through the interfaces in `Contracts`.
- The database only changes through a new numbered file in `Storage/Migrations`. Never edit one that has been released.
- Money is a `long` in whole rupiah.

## Conventions

- Names, comments, and documentation are in English. Everything on the screen is in Indonesian and lives in `src/LocalCashbook.App/Strings.cs`. The words of a report are in `src/LocalCashbook.Core/Reporting/ReportText.cs`, because the file and its preview share them.
- Colours come from the names in `Themes/Colors.axaml`, never from a hex code in a view. Every new pair of text and background goes into `ThemeTests`.
- Every screen must work with only the keyboard, and show where the keyboard is. Tests in `LocalCashbook.App.Tests` drive the real window that way.
- An amount is never cut off, not even in the smallest window. `LayoutTests` checks every page.
- Package versions are locked. After changing `Directory.Packages.props`, run `dotnet restore` and commit the lock files. xunit.v3 stays on 3.x until Avalonia.Headless.XUnit supports 4.x.

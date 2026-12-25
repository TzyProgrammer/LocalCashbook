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
- The demo works on a ledger in memory. While it runs, the real one stays locked.

## How the code is organized

- `src/LocalCashbook.Core` holds data, money rules, and encryption. It must not reference Avalonia; a test checks this.
- `src/LocalCashbook.App` holds the screens. It talks to Core only through the interfaces in `Contracts`.
- The database only changes through a new numbered file in `Storage/Migrations`. Never edit one that has been released.
- Money is a `long` in whole rupiah.

## Conventions

- Names, comments, and documentation are in English. Everything on the screen is in Indonesian and in English, next to each other in `src/LocalCashbook.App/Strings.cs`. The words of a report are in `src/LocalCashbook.Core/Reporting/ReportText.cs`, because the file and its preview share them. `LanguageTests` goes through every screen and finds a text that is only there in one language.
- Colours come from the names in `Themes/Colors.axaml`, never from a hex code in a view, so every screen works in both themes. Every new pair of text and background goes into `ThemeTests`.
- Every screen must work with only the keyboard, and show where the keyboard is. Tests in `LocalCashbook.App.Tests` drive the real window that way.
- The language is one setting for the whole process. Tests of Core run at the same time, so they use `Languages.Keep`, which only counts for one test. Tests of the screens run one by one, and get the language from `RunningApp`.
- An amount or an explanation is never cut off, not even in the smallest window. `LayoutTests` checks every page.
- What has a limit in seconds is tested in `SpeedTests`, which runs alone and counts the fastest of a few tries. In the middle of other tests, such a limit says more about the computer than about the code.
- Package versions are locked. After changing `Directory.Packages.props`, run `dotnet restore` and commit the lock files. xunit.v3 stays on 3.x until Avalonia.Headless.XUnit supports 4.x.

## The pictures in the README

They are drawn by `ReadmeTests`, from the demo. After changing a screen, make them again and commit them:

```powershell
$env:SCREENSHOTS = "$PWD\docs\images"
dotnet test --project tests/LocalCashbook.App.Tests --filter-class "*ReadmeTests"
Remove-Item Env:SCREENSHOTS
```

## Making a release

1. Run the *Release* workflow by hand on GitHub. It only makes the packages, so they can be tried first.
2. Push a tag. `v1.0.0-rc.1` becomes a pre-release, and `v1.0.0` a release:

```sh
git tag v1.0.0
git push origin v1.0.0
```

The tag decides the version. In between, a build calls itself by the version in `Directory.Build.props`.

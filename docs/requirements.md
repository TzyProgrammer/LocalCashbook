# Requirements

What LocalCashbook has to do, and how each requirement is checked. The way it is built is in [design.md](design.md).

## Goal

One place to write down every income and expense, see where the money goes, and make a report of it, without an account, a server, or an internet connection. Version 1.0 is meant for daily use from 1 January 2027.

There is one user, on one computer, who owns the data. The code is public, the figures never are.

| Goal | It succeeded when |
| --- | --- |
| Know where the money goes | After January 2027, the balance in the application differs at most 1% from the real one |
| Recording feels light | One transaction is saved within 15 seconds, with only the keyboard |
| A report takes no work | A monthly report as PDF or Excel is one export, with exactly the totals on the screen |
| The data stays private | The files cannot be read without the password, and the application never opens an internet connection |

## Scope

| Area | In version 1.0 | Later, after a month of real use |
| --- | --- | --- |
| Recording | Income, expenses, and transfers between wallets. Search, filter, change, delete, undo | Recurring transactions, CSV import, photos of receipts |
| Wallets | Cash, bank accounts, and e-wallets, each with an opening balance | Debts, investments |
| Categories | A starting list that can be extended, renamed, and archived | Budgets |
| Analysis | Four charts and five figures | Unusual spending, savings goals |
| Reports | PDF and Excel, for a month, a year, or any two dates, with a password if the owner wants one | Own templates |
| Languages | Indonesian and English | |
| Security | Password, encryption, automatic lock, encrypted backup | Fingerprint |
| Platforms | Windows is tested by hand, Linux and macOS automatically | Linux and macOS by hand, signed installers |

Not planned: a phone application, synchronization, bank connections, several users, and currencies other than the rupiah.

## Functional requirements

| ID | Requirement | Accepted when | Tests |
| --- | --- | --- | --- |
| F-01 | Wallets with an opening balance | The opening balance is right before there is any transaction | `FirstRunTests`, `CatalogTests` |
| F-02 | Record income and expenses with a date, amount, wallet, category, and note | Saved within 15 seconds with the keyboard. Zero and negative amounts are refused | `LedgerTests`, `LedgerPageTests` |
| F-03 | Record one after the other, with the last date and wallet filled in | Ten transactions within 3 minutes | `LedgerPageTests` |
| F-04 | Transfers between wallets, with an admin fee if there is one | The total only goes down by the fee | `LedgerTests` |
| F-05 | Change and delete. What is deleted stays in the trash for 30 days | A transaction can be restored, and the balance is what it was | `TrashTests` in both projects |
| F-06 | Search and filter by date, wallet, category, type, and note | The list and its totals follow the filter | `LedgerFilterTests` |
| F-07 | Add, rename, and archive categories | Old transactions stay as they are | `CatalogTests`, `CatalogPageTests` |
| F-08 | A dashboard per period: income, expenses, difference, and the balance of each wallet | It matches the worked example below | `InsightsTests`, `DashboardPageTests` |
| F-09 | Charts and analysis | Everything in [Charts and reports](#charts-and-reports) is there | `InsightsTests`, `DashboardPageTests` |
| F-10 | Reports as PDF and Excel | The totals are those on the screen, and the files open normally in Excel, LibreOffice, and a PDF reader | `ReportsTests`, `ReportsPageTests` |
| F-11 | Lock with a password, and automatically after 5 minutes without input | Nothing is visible, and the files cannot be read, before the password is typed | `VaultTests`, `LockTests` |
| F-12 | A recovery key, made once during the first run | A forgotten password can be replaced | `VaultTests`, `LockTests` |
| F-13 | Encrypted backup in one file with a weekly reminder, and restore | A backup restored on a new computer has the same transactions and balances | `BackupsTests`, `RestoreTests` |
| F-14 | Match the balance with the real one, and record the difference | Both balances are the same afterwards | `CatalogTests`, `ReconcileTests` |
| F-15 | A demo with made-up data | Pictures and trials never need real data | `DemoStoreTests`, `DemoTests` |
| F-16 | A light and a dark theme | Every text can be read in both, and every click on a theme counts | `ThemeTests`, `LayoutTests` |
| F-17 | Choose a date from a calendar, and a category from a list | Both also work with only the keyboard, and typing stays possible | `ChoosingTests` |
| F-18 | A password for a report, for whoever wants one | The file only opens with that password, in other programs too, and the application does not keep it | `ReportsTests`, `PdfLockTests` |
| F-19 | Indonesian and English | No text stays behind in the other language, and what the owner has written does not change | `LanguageTests` in both projects |

The starting categories for expenses are Food, Transport, Housing, Bills and internet, Shopping, Health, Education, Entertainment, Social, and Other. For income they are Salary, Freelance work, Gifts, and Other. Two more are filled in by the application itself: Bank fees for the fee of a transfer, and Unrecorded for a difference that was found while matching balances. In Indonesian they are Makan, Transportasi, Tempat tinggal, and so on.

## Rules for the figures

A transfer between wallets is neither income nor an expense. Only its fee counts, so topping up an e-wallet never counts twice.

| Figure | Calculation |
| --- | --- |
| Amount | Whole rupiah, never rounded while adding up |
| Balance of a wallet | Opening balance + income − expenses + transfers in − transfers out |
| Difference of a period | Income − expenses |
| Savings rate | Difference ÷ income. A dash when there is no income |
| Average per day | Expenses ÷ the days of the period that have passed |
| Change from last month | Compared with the same days of the month before |

### Worked example

These made-up figures were the first test case.

| Date | Transaction | Bank | E-wallet | Cash |
| --- | --- | ---: | ---: | ---: |
| 1 January | Opening balance | 2,000,000 | 0 | 200,000 |
| 1 January | Salary | +5,000,000 | | |
| 2 January | Top up of 300,000, with a fee of 1,000 | −301,000 | +300,000 | |
| 3 January | Meal | | −45,000 | |
| 5 January | Rent | −1,200,000 | | |
| 6 January | Fuel | | | −50,000 |
| 6 January | Closing balance | 5,499,000 | 255,000 | 150,000 |

The dashboard has to show an income of 5,000,000, expenses of 1,296,000, a difference of 3,704,000, a savings rate of 74.1%, and an average of 216,000 per day. The closing balance of 5,904,000 has to be the opening balance of 2,200,000 plus the difference.

## Charts and reports

- *Charts:* spending per day, spending per category, the balance of all wallets, and income next to expenses per month.
- *Analysis:* savings rate, average per day, largest category, five largest expenses, and the change from the month before.
- *Excel:* three sheets with a summary, the categories, and every transaction. Amounts are numbers, so they can be used in formulas.
- *PDF:* A4 pages with a summary, a table with categories, two charts, and the five largest expenses. The logo, the date, and the number of the page are at the bottom.

A report without a password can be read by anyone who has the file, and the application says so.

## Quality requirements

The speed is measured with 20,000 transactions, which is ten a day for more than five years.

| ID | Subject | Target | How it is checked |
| --- | --- | --- | --- |
| NF-01 | Start | The lock screen appears within 3 seconds | Measured: 0.5 to 0.7 seconds on the development machine, and within 3 seconds on a Windows laptop that had just been restarted |
| NF-02 | Speed | Dashboard, search, and charts within 1 second | `SpeedTests` |
| NF-03 | Export | A report of a year within 5 seconds | `SpeedTests` |
| NF-04 | Offline | No outgoing connection at all, no telemetry, no update check | `ArchitectureTests`, and a check on GitHub that watches the running application |
| NF-05 | Encryption | AES-256 for the ledger and the backups. The password and the recovery key are never stored | `VaultTests`, `BackupsTests` |
| NF-06 | Durability | No damaged transactions after a power cut. Seven daily backups are kept | `BackupsTests`, and by killing the application while it saves |
| NF-07 | Platforms | Windows 10 and 11. Linux and macOS are experimental until someone has used them | Every change is tested on all three |
| NF-08 | Ease of use | Everything can be recorded with the keyboard. Text has a contrast of at least 4.5 to 1 | `LedgerPageTests`, `LayoutTests`, `ThemeTests` |
| NF-09 | Repository | No real data on GitHub. Ledgers are kept outside the project folder | `check-data-files.sh` |
| NF-10 | Cost | Nothing. The installers are made by GitHub Actions | |

What only a person can check was checked by hand on the release candidate, on a Windows laptop: F-03 with a clock, the reports in Excel and in a PDF reader, the lock after a sleep, and installing, updating, and removing. All 66 steps passed on 29 December 2026.

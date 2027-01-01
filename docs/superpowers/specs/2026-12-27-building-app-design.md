# Building management application, first version

Date: 2026-12-27
Status: approved 2026-12-27

## Intent

One 12-unit residential building is managed today in spreadsheets. The manager records costs and payments there and shares a report. The application replaces the spreadsheet as the place where records are kept, and lets each resident see their own balance and bills on their phone.

**Success:** the manager records a month in the application, and every resident sees a correct balance without asking. Entering the same inputs as the current spreadsheet for Azar 1405 gives the same balances, within rounding.

## Goals

- The manager records expenses and payments in the application.
- Each resident sees their own balance, their share of each expense, and their payments.
- Residents see building expenses, bill images, and the fund balance.

## Non-goals (first version)

Online payment, SMS, repair requests, contractor contacts, meetings and announcements, more than one building, a native mobile app, importing history from before the end of Aban 1405, choosing a hosting provider.

**Anti-goals:** recording a month takes longer than in the spreadsheet; a resident can see another unit's balance or payments; a shown balance that cannot be explained from the listed entries.

## Approaches

| Option | Trade-off |
|---|---|
| **ASP.NET Core Blazor Web App (picked)** | One C# project. Rich interaction needs an extra render mode on that page. |
| .NET API with React | Most freedom for screens and a later mobile app, but two projects in two languages. |
| Next.js | One project with many UI parts, but leaves .NET. |

## People

- **Manager:** records everything, manages units, people and passwords, sees all units. The manager can also be a resident and then has their own unit view.
- **Owner** and **tenant:** read-only view of their own account.

## Money rules

- Amounts are stored and calculated in whole rials. Each person chooses on the account menu whether amounts are shown and typed in rials or tomans (1 toman = 10 rials); rial is the default. Tomans are exact, with at most one decimal digit (`۱۲٬۳۴۵٫۶ تومان`), never rounded. Only `Domain/Currency.cs` converts. A form keeps the unit it was opened with: `docs/design/issue-83/notes.md`.
- Each unit has two accounts: **monthly** (paid by the tenant) and **project** (paid by the owner). In an owner-occupied or empty unit, the owner holds both.
- A negative balance means the unit owes; a positive balance means credit.
- An expense is **monthly** or **project**. It is either shared by all units according to each unit's weight (all weights start at 1) or charged to one unit.
- A shared expense is split when it is saved, and the split is stored. Changing weights later does not change past months. Rounding leftovers are spread one rial at a time so the shares add up to the expense.
- A payment names the unit and the account (monthly or project).
- Balance = opening balance + payments − shares.
- An expense is marked paid or unpaid. Residents are charged their share either way.
- Fund balance = opening fund balance + all payments − all paid expenses. There is one fund for both kinds.
- An expense belongs to the Jalali month of its date.

## Screens

Persian only, right to left, Jalali dates, usable on a phone browser.

| Who | Screen | Content |
|---|---|---|
| All | Sign in | Phone number and password |
| All | Change password | |
| Resident | Home | Balance (or both balances), payment instructions, this month's shares by category |
| Resident | My account | All shares and payments with running balance |
| Resident | Building | Expenses by month with bill images, fund balance |
| Manager | Overview | All units with both balances, unpaid expenses, fund balance |
| Manager | Expenses | Add, correct, cancel, mark paid, attach image |
| Manager | Payments | Add, correct, cancel |
| Manager | Units and people | Units, weights, owners, tenants, passwords |
| Manager | Settings | Categories, opening balances, payment instructions, backup download |

## Behavior to get right

- A resident reaches only their own unit's data, including by editing the address in the browser. The same holds for bill images: only signed-in users, and an expense charged to one unit is visible only to that unit and the manager.
- Entries are cancelled, not deleted. A cancelled entry no longer counts and stays visible to the manager.
- When a tenant changes, the old tenant's balance stays with that tenancy and the new tenant starts at zero. The old tenant can no longer sign in.
- Passwords are set by the manager and can be changed by the user. Repeated wrong passwords lock the account for a while.
- Bill uploads: JPG, PNG or PDF, at most 5 MB.
- Expense categories can be added and renamed. They start with the current list: public electricity, water, gas, telephone, cleaning, boiler room, elevator insurance and service, pump room, roof garden, lobby and yard, chiller, other.

## Technology

- ASP.NET Core Blazor Web App on the installed .NET 11 SDK, the latest version, static server-side rendering by default, ASP.NET Core Identity for sign-in.
- SQLite database; bill images stored as files. Runs in a Docker container. Hosting is decided later.
- Automated tests with `dotnet test`. The money rules and the access rules must be covered.

## Privacy

The repository, issues and designs contain no real names, phone numbers, card numbers, bill images or balances. Tests and mockups use invented data. Real data is typed in only on the running application.

## Proposed by Claude, please check

1. A new tenant starts at zero and the old balance does not move to them.
2. One fund for monthly and project money.
3. Cancel instead of delete.
4. You type opening balances on the Settings screen: monthly balances from the end of Aban 1405, and project balances from your shared-projects sheet.
5. Tenants also see project expenses on the Building screen.
6. Backup is a download you start yourself.

## Left to the builder

Database schema, project layout, component library, visual style (from the designer), and the Docker setup.

## Decisions on open questions (approved 2026-12-27)

1. The first manager account is created, and a forgotten manager password reset, by a command on the server.
2. One person may hold several units: one sign-in with a unit switcher.
3. A change of owner works like a change of tenant.
4. When a tenant arrives or leaves, the old monthly balance stays with whoever held it.
5. An expense is charged to whoever held the account on the expense date.
6. The manager can record a payment from a former tenant.
7. A new tenant does not see one-unit expenses from before their tenancy.
8. Weights are positive decimals with up to two places.
9. A corrected shared expense keeps the weights stored when it was first saved.
10. Correcting cancels the old entry and creates a linked replacement.
11. One bill image per expense, replaceable.
12. Entries dated before 1 Azar 1405 are refused.
13. The Building screen also shows fund totals: opening balance, all payments, all paid expenses.

Also: lockout after 5 wrong passwords for 15 minutes; rounding leftovers go in unit-number order; categories cannot be deleted; the backup holds the database and bill images.

## Order of work (approved 2026-12-27)

The UX design of all screens is made and approved before any development starts.

## Added at UX design approval

- The UX design is in Penpot page `issue-22` and `docs/design/issue-22/notes.md`. It is the approved design for all screens.
- Expenses and payments have an optional description.
- A password has at least 8 characters.
- The project account and project expenses are labelled `عمرانی` in the interface.

## Closing a month (approved 2026-12-31)

Design and texts: `docs/design/issue-77/notes.md`.

- The manager closes a month once it is over, in order from Azar 1405, and only while every unit has an owner. Unpaid expenses and debts do not prevent it. Closing changes no balance or fund total, and nothing is closed automatically.
- In a closed month these are refused: adding, correcting and cancelling an expense or payment; replacing a bill; any change of tenant or owner that would give a closed day another holder of an account. Once Azar 1405 is closed the opening balances and opening fund are fixed too.
- These stay possible: paid or unpaid, a missing bill, names, phones, passwords, weights, unit numbers, category names, the empty state and new units. They change no balance of a closed month.
- A correction of a person is also refused when a payment of a closed day would pass to someone else.
- A mistake in a closed month is corrected by reopening it. Only the last closed month can be reopened. Who closed or reopened a month, and when, is kept.
- The rule is one date, `ClosedMonths`. A form that depends on it asks inside its write transaction. `ManagerFormTests` lists every manager form as locked or allowed.
- The balances at the end of a month come from `UnitLedger.BalancesAt`.

## Monthly report for residents (approved 2026-12-31)

Design and texts: `docs/design/issue-78/notes.md`.

- Each closed month has a report at `/report` for each unit of a resident: for each of their accounts the balance at the start, their shares, their payments and the balance at the end; then the expenses of the building they may see, and the fund. Start + payments − shares = end, the end is the start of the next report, and it equals the running balance on "My account".
- It is calculated each time and never stored. An open, reopened or unknown month, and a unit that is not theirs, give the normal "not found" page, without a reason.
- Access follows the rules of the other resident pages (`ResidentUnits`, `ListedAccounts`, `ExpensesSeenBy`). A hidden one-unit expense is not in the total either. The total payments of the building for one month are never shown, because with one payer they are that unit's payment.
- An old monthly account that is settled at the start and the end of a month and has no entry in it is left out of that report. "My account" still lists it.
- The fund total and the paid or unpaid state are those of today, and say so.
- Home shows the newest report, marked new until 14 days after the last closing. No message is sent.
- Everything on the page is read in one read transaction (`ReadTogether`), so that a correction in between is seen as a whole or not at all.

The report as an Excel file (approved 2027-01-01). Design and texts: `docs/design/issue-85/notes.md`.

- `/report/file?month=1405-09&unit=3` answers the same report as an `.xlsx` file, with the access and the refusals of the page. It is made in memory for each request; no file is kept on the server.
- It has the figures of the page and no others. The monthly and the project account have a table each, and no figure adds them together. The category columns are only those that charged this account, because a category used elsewhere in the building would reveal another unit's expense.
- The role (`مالک` or `مستأجر`) is the one at the end of the month, also on an old monthly account.
- Every row has a written height, because the automatic one of Excel cuts Persian letters (`Excel/RowHeight`).
- Amounts are numbers in the currency of the account, tomans exactly (`Currency.Exact`). From 1,000,000,000,000,000 rials on they are texts, because Excel keeps fifteen digits; the file says so. There are no formulas.
- `Excel/XlsxWriter` writes the file with what .NET has. The tests validate and read it with `DocumentFormat.OpenXml`, which only the test project uses.
- The file has no document properties and no name of a person.

The table of all units as an Excel file (decided 2027-01-01). Design and texts: `docs/design/issue-86/notes.md`.

- A resident's file has only their own unit. The whole building is a separate file, for the manager only: `/manager/settings/months/1405-09/file`, with a link at every closed month on `بستن ماه‌ها`. A manager who is also a resident gets it only there. A month that is not closed is not found.
- The monthly and the project account have separate tables. The place of the unit (floor and side) in the old spreadsheet is left out, because the app does not store it; the role stands in its place. The file has no name and no phone number of a person, but a description is written as it was typed.
- A table has a row for whoever held the account on the last day, and for anyone before them with a balance or an entry. The shares of both tables add up to the expenses of the month, and the payments to all payments of the month.
- The figures come from `UnitLedger`. The query is private to `Excel/AllUnitsDownload`, so that the code for residents cannot reach it. `Excel/MonthSheet` has what both files share.

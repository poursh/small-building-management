# Manager overview (issue #19)

Penpot file: the connected file (the one that holds `issue-22`). Page: `issue-19`. Boards are named `manager / overview / <state>`, Persian, right to left; one 360 px wide, one 320 px. All names and amounts are invented. "Today" is 6 Dey 1405. No dark boards; colours follow issues 22 and 29. The boards draw a few units only.

The approved boards on `issue-22` still apply where this page does not replace them. **This page is not yet approved.**

## Changes to the approved design

| Approved | Now | Why |
|---|---|---|
| No former holders | Section `پیشین‌ها با مانده` under the units | Criterion 3 |
| Two balances per unit | A third line `ماهانه قبلی (مالک)` when the current owner of a rented unit has an old monthly balance | Criterion 2: the resident sees it |
| Every unit has a holder | `واحد ۱۰ · مالک ثبت نشده` | State added by issue 12 |
| Fund never negative | `کسری` strip | The user's word |
| No "nothing unpaid" state | `هزینه پرداخت‌نشده‌ای نیست.` | Missing |

## Depends on work not yet approved

- **#15 (payments):** `ثبت پرداخت`, the fund, the `پیشین‌ها` rows of the unit page (same wording here).
- **#16:** the wording `ماهانه قبلی`.
- **#14:** nothing on this screen.

## Screen (`/manager`)

Header `نمای کلی` with `حساب`; `ثبت هزینه` (primary) and `ثبت پرداخت`; fund card; unpaid expenses; units; former holders; bottom navigation with `نمای کلی` current.

- **Fund card:** balance; `کسری` when negative, no word otherwise. Same calculation as the Building screen.
- **Unpaid expenses:** heading `هزینه‌های پرداخت‌نشده · <total>`. Every unpaid, not cancelled expense of any month, newest first. Row: category (and description), amount, `<date> · <ماهانه|عمرانی>` (plus ` · واحد ۷` for a one-unit expense), `پرداخت‌نشده ‹`. The row opens the expense.
- **Units:** heading `واحدها (مبلغ‌ها به ریال)`, all units by number. Title: `واحد <n> · <name>` when one person holds both accounts; `<tenant> (مالک: <owner>)` when rented; `خالی (مالک: <owner>)`; `مالک ثبت نشده` when there is no owner (the balances are the shares waiting for an owner). Lines `ماهانه`, `عمرانی`, and `ماهانه قبلی (مالک)` only when not zero. Each value is an amount with `بدهکار`, `بستانکار` or `تسویه`. The card opens the unit.
- **Former holders:** heading `پیشین‌ها با مانده (مبلغ‌ها به ریال)`. One row per former holder, unit and account with a non-zero balance: `واحد ۵ · <name>`, balance, `مستأجر تا <date> · ماهانه` or `مالک تا <date> · عمرانی`. By unit number, then latest end date first. The row opens the unit. The section is absent when there are none.
- Balances come from the same calculation as the resident screens (issue 4), not a second one.

## Who may open it

Only a manager. A resident gets the built not found page (403); a visitor goes to sign in.

## States

| State | What shows | Board |
|---|---|---|
| Filled | As approved | `issue-22`: `filled` |
| Filled with deficit and former holders | As above | `filled deficit with former holders` |
| Nothing unpaid, 320 px | Sentence instead of rows; unit values stacked | `filled 320 nothing unpaid` |
| Empty (no units) | Three setup steps and links; no unit list | `issue-22`: `empty` |
| Units but no entries | Filled, with `۰ تسویه` and nothing unpaid | Not drawn |
| Load error | `فهرست واحدها دریافت نشد. دوباره تلاش کنید.`, `تلاش دوباره` | `issue-22`: `error` |
| Loading | None; the page renders on the server | None |

## User flow

Sign in as manager, overview. Read the fund, then unpaid bills (open one to mark it paid), then who owes (open a unit to see people and record matters). `ثبت هزینه` and `ثبت پرداخت` start recording.

## Accessibility

- **Keyboard:** the two buttons, unpaid rows, unit cards, former rows, navigation; each card is one link.
- **Labels:** three lists with headings (`h2`). Each unit card reads as title, then account and balance pairs.
- **Contrast:** approved pairs. **Meaning without colour:** every balance and state has a word.
- **Small screens:** one column; no word or number breaks in the middle at 320 px. Keep `<number> <word>` and dates unbroken; a value that does not fit moves to its own line; names wrap at spaces; the five tabs stay in one row. (`app.css` sets `overflow-wrap: anywhere` on the body; these parts must override it.)

## Decisions to check

1. Former holders are a separate list at the bottom, and include former owners, not only former tenants.
2. An owner's old monthly balance is a third line on the unit.
3. A unit without an owner shows the shares waiting for one as `بدهکار`.

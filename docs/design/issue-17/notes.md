# My account (issue #17)

Penpot file: the connected file (the one that holds `issue-22`). Page: `issue-17`. Boards are named `resident / my account / <state>`, Persian, right to left, 360 px wide (one at 320 px). All names and amounts are invented. "Today" is 6 Dey 1405. No dark boards; colours follow issues 22 and 29.

The approved boards on `issue-22` still apply where this page does not replace them. **Approved by the user (2026-12-29)**, with the opening balance at the bottom of the list.

## Changes to the approved design

| Approved | Now | Why |
|---|---|---|
| A share row shows no expense total | `از <total>` under the share, as on Home | Criterion 3 |
| Choice `ماهانه / عمرانی` | Also `ماهانه قبلی / عمرانی` for an owner of a rented unit with old monthly entries | Criterion 4; depends on #16 |
| No rule for entries of one date | Fixed order, below | Technical note |

## Depends on work not yet approved

- **#15 (payments):** the payment rows and their optional description.
- **#16 (resident home):** which unit is shown (unit switcher), the access check, and the name `ماهانه قبلی` for an owner's monthly balance from before a tenant.

## Screen (`/my-account`)

Top to bottom: header `حساب من` with `حساب` and the unit chip or label; the account choice (only for a person with two accounts); balance card (`مانده حساب ماهانه`, amount, `بدهکار` / `بستانکار` / `تسویه`); the line `تازه‌ترین در بالا. «مانده» وضعیت حساب پس از همان ردیف است.`; rows; bottom navigation with `حساب من` current.

### Rows

Newest first. The last row is the opening balance, where there is one.

| Row | Line 1 | Line 2 | Below a rule |
|---|---|---|---|
| Share | `سهم <category>`, then ` · <description>` if any, then ` · فقط واحد شما` for a one-unit expense; the person's share | Date; `از <expense total>` | `مانده`, amount and word |
| Payment | `پرداخت شما`, then ` · <description>` if any; amount in success colour | Date | The same |
| Opening balance | `مانده اول دوره`; amount | `تا پایان آبان ۱۴۰۵` | The same |

- One row per share; shares are not grouped by category as on Home.
- **Running balance:** the balance after that entry. The top row equals the balance card and the Home balance of the same account.
- **Order of entries with one date:** counted shares first (in the order they were saved), then payments (in the order saved). The list is shown in reverse, so a payment stands above the shares of the same day.
- Cancelled expenses and payments are not listed and not counted. A corrected entry shows once, as the replacement.
- No paging; all rows from 1 Azar 1405.

### Accounts

| Person | Choice shown | First shown |
|---|---|---|
| Owner who lives in the unit, or owner of an empty unit | `ماهانه / عمرانی` | ماهانه |
| Tenant | None; monthly only | ماهانه |
| Owner of a rented unit | None; project only | عمرانی |
| Owner of a rented unit with monthly entries of their own | `ماهانه قبلی / عمرانی` | عمرانی |

The last case shows whenever such entries exist, also when their balance is now zero, so that payments stay visible. Each account has its own card and running balance; they are never added together.

### Who sees what

- Only the signed-in resident's own entries, for the chosen unit. A tenant sees only entries of their own tenancy: nothing from earlier tenants or the owner.
- A unit or account that the person does not hold, typed into the address, gives the built not found page. The manager's screens are not affected. A visitor goes to sign in.

## States

| State | What shows | Board |
|---|---|---|
| Filled, monthly | As above, including two entries on one date | `filled monthly` |
| Filled, project | Credit balance | `filled project` |
| Filled, tenant | No opening balance, one-unit share | `filled tenant no opening balance` |
| Filled, old monthly | `مانده حساب ماهانه قبلی` | `filled owner old monthly balance` |
| 320 px, long values | Value moves under its label | `filled 320 long amounts` |
| Empty | `۰ ریال` `تسویه`, `هنوز ردیفی نیست`, `سهم‌ها و پرداخت‌های شما اینجا فهرست می‌شود.` | `issue-22`: `empty` |
| Load error | `حساب شما دریافت نشد. دوباره تلاش کنید.`, `تلاش دوباره` | `issue-22`: `error` |
| Loading | None; the page renders on the server | None |

## User flow

Home, tab `حساب من`, choose the account if there are two, read from the newest row down to the opening balance. The unit chip changes the unit.

## Accessibility

- **Keyboard:** skip link, `حساب`, unit chip, account choice, bottom navigation. Rows are not links.
- **Account choice:** built like the appearance choice of issue 33: buttons with `aria-pressed` in a form, in a group labelled `حساب`. It works without a script.
- **Labels:** the rows are one list (`ul`), newest first. Each item reads as title, amount, date, total, balance. Add hidden text `ریال کل هزینه` after `از <total>`.
- **Contrast:** approved pairs. **Meaning without colour:** a row is `سهم` or `پرداخت` in words; balances have `بدهکار`, `بستانکار` or `تسویه`.
- **Small screens:** no word or number breaks in the middle at 320 px. Keep an amount with `ریال`, a date, and `<number> <word>` unbroken; when label and value do not fit, the value moves to its own line. Text wraps only at spaces; a single unbroken string wider than the row, such as a web address in a description, breaks to fit it. (`app.css` sets `overflow-wrap: anywhere` on the body; these parts must override it.)

## Criteria notes

- **"The list starts with the opening balance ... in date order":** the approved design lists the newest entry first, with the opening balance at the bottom. This design keeps the approved order and reads "starts" as the start in time. Decided: the opening balance stays at the bottom.

## Approved decisions

1. Newest first, opening balance at the bottom (see above).
2. Each share shows `از <expense total>`.
3. Same date: shares count before payments.
4. An owner of a rented unit can open the old monthly account even when it is settled.

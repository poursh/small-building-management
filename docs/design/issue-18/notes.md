# Building expenses and fund balance (issue #18)

Penpot file: the connected file (the one that holds `issue-22`). Page: `issue-18`. Boards are named `resident / building / <state>`, Persian, right to left; one 360 px wide, one 320 px. All names and amounts are invented. No dark boards; colours follow issues 22 and 29.

The approved boards on `issue-22` still apply; they cover the criteria except the negative fund. **This page is not yet approved.**

## Changes to the approved design

- **Negative fund:** the fund card shows the amount without a sign and the word `کسری` on the danger strip (the user's word). At zero or above there is no strip.
- **320 px:** long amounts and row values move to their own line.

## Depends on work not yet approved

- **#14 (bill files):** the bill page, `دیدن قبض`, and who may open a file. The Building list and the bill access must use one rule.
- **#15 (payments):** `همه پرداخت‌ها`.
- **#16:** the unit switcher and the access check.

## Screen (`/building`)

Header `ساختمان` with `حساب` and the unit chip; fund card; select `ماه`; `نمایش این ماه`; `جمع هزینه‌های <month>` with the total; expense rows; bottom navigation with `ساختمان` current.

### Fund card

`موجودی صندوق ساختمان`, the balance, `کسری` if negative, then `مانده اول دوره`, `همه پرداخت‌ها`, `همه هزینه‌های پرداخت‌شده`.

Balance = opening + all payments − all paid expenses, over all months and both kinds; cancelled entries not counted. It is the same number as on the manager's overview, from the same calculation. The three totals are never split by unit (Q13).

### Month and rows

- Months with a visible expense, plus the current month, newest first. The current month is chosen on first load.
- Newest date first; same date, last saved first.
- Row: category (with ` · <description>` if any), amount, `<date> · <ماهانه|عمرانی> · <پرداخت‌شده|پرداخت‌نشده>`, and `دیدن قبض ‹` or `بدون قبض`. A row with a bill is one link to the bill page; a row without is not a link.
- A one-unit expense has ` · فقط واحد شما`. It is listed only for that unit's residents, within their own tenancy or ownership (Q7).
- The month total is the sum of the listed rows, so it can differ between two units by their one-unit expenses.
- Cancelled expenses are not listed. No unit number, name, balance or payment of another unit appears.
- Owners and tenants both see monthly and project expenses.

### Bill page

As approved on `issue-22` (`resident / bill`), with the PDF variant. One added rule, not drawn: a viewer who has no share of the expense (for example the owner of a rented unit on a monthly expense) sees no share row.

## States

| State | What shows | Board |
|---|---|---|
| Filled | As above | `issue-22`: `filled` |
| Filled with one-unit expense | `فقط واحد شما` | `issue-22`: `filled with one-unit expense` |
| Fund negative | `۳٬۲۰۰٬۰۰۰ ریال` `کسری` | `filled fund deficit` |
| 320 px, long values | Stacked values, one-unit marker | `filled 320 one-unit and long amounts` |
| Empty month | `هزینه‌ای در این ماه نیست`, `ماه دیگری را انتخاب کنید یا بعداً سر بزنید.`; the fund card stays | `issue-22`: `empty` |
| Load error | Message and `تلاش دوباره` | `issue-22`: `error` |
| Bill filled, bill error | As approved | `issue-22`: `resident / bill` |
| Loading | None; the page renders on the server | None |

## User flow

Tab `ساختمان`, pick a month, `نمایش این ماه`, a row with `دیدن قبض`, bill page, `→ بازگشت` to the same month.

## Accessibility

- **Keyboard:** unit chip, `حساب`, month select, button, rows with a bill, navigation.
- **Labels:** the select has the visible label `ماه`; rows are a list; the fund rows are label and value pairs (`dl`). A linked row is read as category, amount, details, `دیدن قبض`; hide `‹`.
- **Contrast:** approved pairs. **Meaning without colour:** `کسری`, `پرداخت‌نشده` and `بدون قبض` are words.
- **Small screens:** no word or number breaks in the middle at 320 px. Keep amounts with `ریال` and dates unbroken; label and value wrap as whole pieces. (`app.css` sets `overflow-wrap: anywhere` on the body; these parts must override it.)

## Decisions to check

1. A negative fund is the plain amount with `کسری` on a red strip; no word when the fund is zero or above.
2. The month total counts only the rows this resident sees.
3. The bill page hides the share row when the viewer has no share.

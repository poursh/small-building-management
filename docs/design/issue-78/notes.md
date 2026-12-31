# Monthly report for residents (issue #78)

**Status: approved 2026-12-31, with the settled old monthly account left out (open point 1).**

- Penpot file: `version-1`. Page: `issue-78`.
- Boards are named `resident / <screen> / <state> / <width> / <light or dark>`. `320 200%` means 320 px at 200% text.
- All names and amounts are invented.
- Depends on closing a month: `docs/design/issue-77/notes.md`. Look: `docs/design/issue-73/notes.md`. Large text: `docs/design/issue-75/notes.md`.

In the texts, `{ماه}` is the month of the report, such as `آذر ۱۴۰۵`, `{ماه پیش}` the month before it, and `{آخر}` its last day, such as `۱۴۰۵/۰۹/۳۰`.

## The idea

One page about one finished month that no longer changes. It answers three questions, in this order: where does my account stand, what did the building spend and what was my part, how much is in the fund.

| Page | Answers | Period |
|---|---|---|
| Home | What do I owe now, how do I pay, my shares so far | Today and this month |
| My account | Every share and payment, with the balance after each | From the start until today |
| Building | Expenses of any month, also an unfinished one, and how the fund total is made | Any month, and today |
| **Report** | My sum for one month, beside the expenses it came from | One closed month |

So the report does not list single payments with running balances and does not explain the fund. It links to the pages that do.

**Words.** Residents never see `بستن`, `بسته`, `باز` or `بازگشایی`. For them a month has a report or it does not. This also keeps "closed" from sounding like "you can no longer pay".

## Where a resident finds it

One list row on Home, between the balance cards and `روش پرداخت`. It opens the newest report.

| Case | Title | Second line | Action |
|---|---|---|---|
| First 14 days after the month was closed | `گزارش تازه: {ماه}` (New report) | `آماده شد: ۱۴۰۵/۱۰/۰۶` (Ready since) | `دیدن ‹` (See) |
| Later | `گزارش {ماه}` (Report of) | the same | `دیدن ‹` |
| Closed again after a correction | as above | `به‌روز شد: ۱۴۰۵/۱۱/۱۵` (Updated) | `دیدن ‹` |
| No closed month | no row | | |

- The date is the day of the last closing, Iran time, without the hour. In the code: the last line of `HistoryOf(month)`, which is never a reopening for a closed month. The 14 days count from that date, and day 14 still says `تازه`.
- "Closed again" means that this history has more than one line that is not `Reopened`. This also happens to a month that was only reopened to reach an older one. Its start balance may then have changed, so `به‌روز شد` is right there too.
- The word `تازه` is the notice. The app does not record who has read the report, so it does not go away after reading.
- When the newest month is reopened, the row shows the month before it, or disappears.

**No new tab.** The report is needed about once a month, and Home is where residents land. A fourth tab would take a permanent place, and at 320 px with 200% text it would put the bar on two rows.

## User flow

1. Home, `گزارش تازه: آذر ۱۴۰۵`, the report. `→ بازگشت` goes to Home.
2. In the report: a row with a bill, bill page, `→ بازگشت`, back to the report.
3. Another month: at the end of the report choose a month, `نمایش این ماه`.
4. Another unit: the chip `واحد ۳ ▾`, unit list, Home of that unit, its report row. The same steps as today.
5. Details: `همه ردیف‌ها در «حساب من» ‹` or `جزئیات صندوق در «ساختمان» ‹`.

## Addresses

| Address | Shows |
|---|---|
| `/report` | The newest report; the text "no report yet" when there is none |
| `/report?month=1405-09` | That month |
| `&unit=9` | Kept as on the other pages |

- Only for the resident role. A visitor goes to sign in.
- A month that is open, reopened, unknown or badly written, and a unit that is not theirs: the present page `صفحه پیدا نشد`. It does not say why. This also holds for a month in the address when there is no closed month at all.
- No bottom navigation, like the bill page.
- The bill link from the report adds `from=report` (`/building/bill/12?unit=9&from=report`). Then `→ بازگشت` and the button of its error state go to the report, and that button says `بازگشت به گزارش`. If the month is no longer closed, both go to Building as today. Who may see the bill does not change.

## The report, top to bottom

### 1. Header

Back header: `→ بازگشت`, title `گزارش آذر ۱۴۰۵`. Under it one line: the unit at the right (`واحد ۳`, or the chip `واحد ۳ ▾` with several units), and at the left `آماده شد: ۱۴۰۵/۱۰/۰۶` or `به‌روز شد: …`, as on Home.

The unit is not in the header, because the title and the chip do not fit beside the back link for a long month name.

### 2. One card for each account

The accounts are those that "My account" lists for this person and unit. The old monthly account comes last. It is left out of a month where it is `تسویه` at the start and at the end and has no entry. They are never added together. Card title: `حساب ماهانه`, `حساب عمرانی` or `حساب ماهانه قبلی`; the last has the existing note `مانده از پیش از آمدن مستأجر.`

| Line | Label | Small text under the label | Value |
|---|---|---|---|
| Start | `مانده در پایان {ماه پیش}` (Balance at the end of) | Azar 1405 only: `مانده اول دوره` | `۱٬۱۵۰٬۰۰۰ ریال بدهکار` |
| Shares | `سهم شما از هزینه‌ها` (Your share of the expenses) | `۶ هزینه · به بدهی اضافه شد` (6 expenses, added to the debt) | `۲٬۲۱۰٬۰۰۰ ریال` |
| Payments | `پرداخت‌های شما` (Your payments) | `۲ پرداخت · از بدهی کم شد`; one payment: its date in place of the number | `۲٬۵۰۰٬۰۰۰ ریال` |
| End, after a line, larger | `مانده در پایان {ماه}` | none | `۸۶۰٬۰۰۰ ریال بدهکار` |

Balances have their word and colour, as everywhere. The start and end have the same form, so the end of one report is the start of the next.

**Following the sum without minus signs.** The small text says what each line did to the start balance:

| Start | Shares | Payments |
|---|---|---|
| `بدهکار`, or `تسویه` with shares in the month | `به بدهی اضافه شد` (added to the debt) | `از بدهی کم شد` (taken from the debt) |
| `بستانکار`, or `تسویه` without shares | `از بستانکاری کم شد` (taken from the credit) | `به بستانکاری اضافه شد` (added to the credit) |

- An amount of zero is `۰ ریال` without small text.
- From debt to credit, also from `تسویه` with shares to credit: `پرداخت‌ها از بدهی بیشتر بود.` (The payments were more than the debt.) From credit to debt: `سهم‌ها از بستانکاری بیشتر بود.` (The shares were more than the credit.) This is a sentence of its own, the last line of the card. As part of the label it was so wide that the end balance moved under it (seen on the board).

**Under the cards**, once:

- `هزینه‌ها و پرداخت‌های پس از {آخر} در این مانده‌ها نیست.` (Expenses and payments after this day are not in these balances.)
- Link `همه ردیف‌ها در «حساب من» ‹` (All entries in "My account"), keeping the unit.

**When the person did not hold the account the whole month**

| Case | Text |
|---|---|
| The account began in this month (nothing before) | The start label is `شروع حساب شما در ۱۴۰۵/۰۹/۱۵` (Your account began on), value `۰ ریال تسویه` |
| One account not theirs at all in the month | That card has its title and `در {ماه} این حساب به نام شما نبود.` (In this month the account was not in your name.) |
| None of the accounts theirs | Instead of all cards, one info message: `در {ماه} واحد ۷ به نام شما نبود. برای همین مانده و سهمی از این ماه ندارید. هزینه‌های ساختمان را در زیر ببینید.` (Unit 7 was not in your name, so you have no balance or share for this month. See the building's expenses below.) The note and link of this part are left out |

"Not theirs" means: no holding of that account on any day of the month, start balance zero, and no entry of theirs in the month. An old account with a balance therefore still shows its figures.

### 3. The building's expenses

Heading `هزینه‌های ساختمان در {ماه}`. Under it, in small text: `«پرداخت‌شده» و «پرداخت‌نشده» درباره پرداخت ساختمان تا امروز است، نه سهم شما.` ("Paid" and "unpaid" are about the building's payment up to today, not your share.) It is needed because the own share is in the same row.

Card: `جمع این هزینه‌ها` (Total of these expenses) and the sum of the listed rows.

Rows as on Building, newest first, with the own share added:

1. Category, ` · description`, ` · فقط واحد شما`; the amount.
2. `۱۴۰۵/۰۹/۱۹ · ماهانه · پرداخت‌شده`
3. `دیدن قبض ‹` or `بدون قبض`; at the other side `سهم شما: ۲۷۰٬۰۰۰ ریال`.

- The own share stands in a row when that expense is counted in one of the cards above. So the shares in the rows add up to the share lines of the cards.
- Otherwise it is `سهم شما: ندارد` (none): the owner of a rented unit on a monthly expense, a new tenant on an expense from before.
- When none of the accounts was theirs, this part is left out of every row.
- No expense: `هزینه‌ای در این ماه نیست` in place of the note, the total and the rows.

### 4. The fund

The fund card with one figure, without the breakdown of Building. It is the built `FundCard` with the same label and note as on the manager's page that closes a month. The link stands under the card.

- Label: `موجودی صندوق، جمع امروز (۱۴۰۵/۱۰/۰۸)` (The fund, total of today)
- Amount; the red pill `کسری` below zero.
- Under it: `جمع پایان آذر نیست؛ ثبت‌های پس از آن هم حساب شده است.` (Not the total at the end of Azar; later records are included.)
- Link `جزئیات صندوق در «ساختمان» ‹` (Details of the fund in "Building"), keeping the unit.

The date makes the label true on paper too.

### 5. Another month

Only with two or more reports. Label `گزارش ماه دیگر` (Report of another month), a select with the closed months, newest first, the shown one selected, and the present button `نمایش این ماه`. It is last because almost every visit is for the newest report, and at the top it would push the balance about 150 px down.

## Worked example

Unit 3, owner who lives there, Azar 1405, 12 units with equal weights. This is the board `filled, two accounts`.

| Date | Expense | Account | Amount | Share of unit 3 |
|---|---|---|---|---|
| 09/28 | بیمه و سرویس آسانسور | monthly | 4,200,000 | 350,000 |
| 09/21 | سایر · تعمیر شیر آب (one unit) | monthly | 640,000 | 640,000 |
| 09/19 | آب | monthly | 3,240,000 | 270,000 |
| 09/17 | برق مشاعات | monthly | 2,520,000 | 210,000 |
| 09/12 | لابی و محوطه | project | 18,000,000 | 1,500,000 |
| 09/10 | نظافت | monthly | 6,000,000 | 500,000 |
| 09/05 | گاز | monthly | 2,880,000 | 240,000 |
| | **Total** | | **37,480,000** | monthly 2,210,000, project 1,500,000 |

| Account | Start | Shares | Payments | End |
|---|---|---|---|---|
| Monthly | 1,150,000 owes | 2,210,000 | 2,000,000 on 09/08 and 500,000 on 09/22 | 1,150,000 + 2,210,000 − 2,500,000 = **860,000 owes** |
| Project | 2,000,000 credit | 1,500,000 | 0 | 2,000,000 − 1,500,000 = **500,000 credit** |

The same month for other people:

- **Unit 4, tenant since 09/15:** starts at 0; shares 350,000 + 270,000 + 210,000 = 830,000; payment 1,000,000; end 170,000 credit. The list has six expenses and the total 36,840,000: the one-unit expense of unit 3 is in neither.
- **Unit 7, bought on 10/05:** no figures, the same list and total as unit 4.

Dey 1405, unit 5, owner of a rented unit with an old monthly balance. Expenses 14,400,000 (project), 3,120,000 and 6,000,000 (monthly), total 23,520,000. Project: 500,000 credit, share 1,200,000, end 700,000 owes. Old monthly: 300,000 owes, payment 300,000, end 0.

## States

| State | What shows | Board |
|---|---|---|
| Filled, two accounts | As above | `report / filled, two accounts` |
| Filled, one account, tenant who arrived in the month | One card, start on the handover date, `سهم شما: ندارد` on earlier expenses | `report / filled, tenant from the middle of the month` |
| Owner of a rented unit, several units, several months, corrected month | Chip, `به‌روز شد`, project and old monthly card, month choice | `report / filled, owner of a rented unit` |
| Not theirs in that month | Info message, building, fund | `report / unit was not theirs` |
| Empty month | Zero shares and payments, same start and end, no list, fund below zero | `report / empty month` |
| No report yet | Title `گزارش ماهانه`, `هنوز گزارشی نیست` (No report yet), `پس از پایان هر ماه و کامل شدن ثبت‌ها، گزارش آن اینجا می‌آید.` (After each month, when its records are complete, its report comes here.) | `report / no report yet` |
| Not read | Title `گزارش ماهانه`, `گزارش دریافت نشد. دوباره تلاش کنید.`, `تلاش دوباره` | `report / error` |
| Not found | The present page | none |
| Manager without a unit | The present "no unit" block with the title `گزارش ماهانه` | none |
| Loading | None, the server renders the page | none |

Text only, without a board: Azar 1405 with no opening balance shows `۰ ریال تسویه` with `مانده اول دوره`. The app does not store an opening balance of zero, so it cannot tell "none" from "not entered", and the page must not claim either.

**A bill paid later:** on the next visit its row says `پرداخت‌شده` and the fund total is lower. `آماده شد` and all balances stay.

**The manager who is also a resident** sees the report as a resident of their own unit, with no extra figures.

## Printing on A4

With the browser's own print command. No print button: it would work only with scripts.

- **Left out:** `→ بازگشت`, the `▾` and the tint of the chip, the three kinds of links (`حساب من`, `ساختمان`, `دیدن قبض`), `بدون قبض`, the month choice, the skip link.
- **Added, print only, under the title:** `خصوصی: مانده حساب واحد ۳ در این برگه است.` (Private: the balance of unit 3 is on this page.) It is there so that nobody pins the page to the wall. Left out when the page has no account figures. The name of the person is not printed.
- Always light, white page, no shadow, full width, line height 1.6. The title is at the right. Two account cards stand side by side. The rows lose their boxes and have a thin line between them; date and own share stand on one line. A card or row is not split between two pages.
- The browser drops fills, so the pill `کسری` becomes red text. No meaning is lost, because every status is a word.
- The example, with seven expenses, just fits on one page: about 1040 of the 1047 px between margins of 10 mm, measured in Chrome. For that the space above the headings and the list is smaller than on the screen, and the row with the unit has no minimum height. With more expenses, or wider margins, the report takes two pages. That is fine.

## Privacy

Checked for every figure on the page:

| Figure | Can it reveal another unit? |
|---|---|
| Fund total | The same in every report, because it is today's. Comparing months in the app therefore says nothing. With month-end totals, two of them and the paid expenses would give the payments of one month. So the user's decision also protects residents |
| Fund total on two different days, or on two prints | The difference holds the payments between them. **This is possible today on Building**, which even shows `همه پرداخت‌ها`. If only one unit paid in between, the amount is known, but not from whom. The report adds no new figure, and it leaves out the breakdown |
| Total of the expenses | Adds up only the visible rows, and no text says that something is hidden. Two neighbours who compare their totals learn the sum of each other's one-unit expenses, which they would be showing each other anyway |
| `همه هزینه‌های پرداخت‌شده` on Building | Not in the report. **On Building today**, this total less the visible paid expenses is the sum of the hidden one-unit expenses of others. The unit is not named. See open point 3 |
| Own share | With equal weights every unit has the same share of a shared expense. That was always so; balances and payments do not follow from it |
| `به‌روز شد` | Says that something was corrected, not what or for whom |
| One-unit expense of the own unit | By the present rule the owner also sees one charged to the tenant, and the other way round, without a share of their own. Unchanged |
| New tenant | Sees the date of their own start only, and no figure of the person before |

The report does not show payments of the building, the number of debtors, or anything about other units.

## Boards

12 boards. All were exported and looked at. Each is its own example.

| Boards | Sizes |
|---|---|
| `home / new report` | 360 light and dark |
| `report / filled, two accounts` | 360 light and dark, 320 200%, `A4 print` |
| `report / filled, tenant from the middle of the month`; `filled, owner of a rented unit`; `unit was not theirs`; `empty month`; `no report yet`; `error` | 360 light |

The home boards end after `روش پرداخت`; the rest is as today. The bill page has no board, because only the target of its back link changes. Penpot draws the separator `٬` as a comma; the app keeps `٬`. Line breaks in long texts can differ by a word in a browser. The balance and fund cards are drawn without their light shadow.

At 320 px and 200% text the title is on two lines beside the back link. Most values are under their label at the left; only a short one, such as `آب`, keeps its amount beside it. The small text stays with its label, above the value. The page is long (about 5,900 px), but the account cards come first.

## Styles

Existing parts: `.page-header.has-back`, `.unit-chip`, `.card`, `.facts`, `.list`, `.list-row.entry` with `.pair` and `.action`, `.month-total`, `.card.fund`, `.alert.info`, `.empty-state`, `.field-help`, `.button`. The Home row is a normal `.list-row` with `.action`. No new colours or sizes.

New rules, all with existing values. The content of the page is in `<div class="report">`, the account cards in `<div class="statements">` inside it. The sentence at the end of a card is a `.field-help` after the `dl`.

```css
/* The unit and the date of the report, under the header. */
.report-line { display: flex; flex-wrap: wrap; align-items: center; justify-content: space-between; column-gap: var(--spacing-4); min-height: var(--size-touch); }
.report-line .unit-chip { display: inline-flex; align-items: center; min-height: var(--size-touch); }
.report-line .unit-name { font-weight: 500; }
.report-line .ready { color: var(--color-text-secondary); font-size: var(--text-supporting-size); }

/* The sum of one account. */
.card.statement { margin-top: var(--spacing-4); }
.report-line + .statements > .card:first-child { margin-top: var(--spacing-1); }
.card.statement p { margin: 0; }
.card.statement p + .facts, .card.statement .facts + p { margin-top: var(--spacing-2); }
.card.statement .facts div + div { margin-top: var(--spacing-2); }
.card.statement dt { color: var(--color-text-primary); font-size: var(--text-body-size); }
.card.statement dt .detail { display: block; color: var(--color-text-secondary); font-size: var(--text-supporting-size); }
.card.statement .facts .end { padding-top: var(--spacing-2); border-top: 1px solid var(--color-border); }
.card.statement .end dt { font-weight: 600; }
.card.statement .end dd { font-size: min(var(--text-heading-2-size), 8.7vw); }

/* A link to another page of the resident. */
.report-link { display: flex; align-items: center; min-height: var(--size-touch); }

.report .whole { white-space: nowrap; }
.print-only { display: none; }

@media print {
    main:has(.report) { max-width: none; padding: 0 1px; } /* without the 1px the edge of a card is cut off */
    body:has(.report) { background: none; }
    .print-only { display: block; }
    main:has(.report) { line-height: 1.6; }
    main:has(.report) .page-header h1 { text-align: start; }
    .report .report-line, .report .report-line .unit-chip { min-height: 0; }
    .report .unit-chip { padding: 0; color: inherit; }
    .report h2.section { margin-top: var(--spacing-4); }
    .report .list { margin-top: var(--spacing-2); }
    .report .card.fund .deficit { padding: 0; background: none; color: var(--color-text-error); }
    .report .statements { display: flex; gap: var(--spacing-4); align-items: flex-start; }
    .report .statements > .card { flex: 1; margin-top: var(--spacing-1); }
    .report .card { box-shadow: none; }
    .report .card, .report .list-row { break-inside: avoid; }
    .report .list li + li { margin-top: 0; }
    .report .list-row.entry { flex-direction: row; flex-wrap: wrap; justify-content: space-between; min-height: 0; padding: var(--spacing-1) 0; border-width: 0 0 1px; border-radius: 0; }
    .report .entry .pair:first-child { flex: 1 0 100%; }
    /* and display: none for the parts left out, .has-back > a included */
}
```

- Amounts use `.whole` as in the other cards: number and `ریال` go to the next line together and part only where they do not fit.
- 12-digit amounts at 320 px and 200% text, measured in Chrome with `۳۳۳٬۳۳۳٬۳۳۳٬۳۳۳`: end balance 27.84 px, 248 px wide; other amounts 28 px, 249 px; the own share in a row 24 px, 209 px, and about 252 px with `ریال`, under its words. Room: 254 px. An amount that does not fit with `ریال` parts from it there, and no number is split.
- The parts left out of the print have the class `no-print`.

## Accessibility

- **Keyboard:** skip link, back, chip, `حساب من`, rows with a bill, `ساختمان`, month, button. Only links and one form; everything works with scripts off.
- **Headings:** `h1` the title; `h2` each account, `هزینه‌های ساختمان در …`. The fund card has no heading; its label is read first, as on the built card.
- **Screen reader:** each card is a `dl` in the order start, shares, payments, end. The small text belongs to the label (`dt`), so it is heard as "Your payments, 2 payments, taken from the debt, 2,500,000 rial". `‹`, `→` and `▾` are hidden or named as today. The line `خصوصی` is not read, because it does not exist on the screen.
- **Not by colour:** debt, credit, paid, deficit and new are words.
- **Contrast:** only existing pairs. The lowest is the unit chip, 4.64 light, then a link on the page, 4.88 light; secondary text is above 4.5 in both themes.
- **Touch:** rows at least 56 px, links and chip 44 px, select and button 48 px.
- **Small screens:** one column. A value that does not fit beside its label goes under it, at the left. At 320 px and 200% text no number or word is split.

## What to test

1. The worked example gives exactly these figures, on the report and on "My account" (balance after the last entry up to the end of the month).
2. The share amounts in the rows add up to the share lines of the cards, for a tenant, an owner who lives there and an owner of a rented unit.
3. All rows of the wording table: start in debt, credit and settled; from debt to credit and back; zero shares; zero payments; one and several payments.
4. Entries in a later month change nothing except the fund total. Paying an old bill changes its row and the fund total only.
5. `/report` with no closed month; with one (no month choice); with three (newest first). `month` open, reopened, future, `1405-13`, text, empty.
6. Close, reopen, correct, close again: not found in between; then new figures and `به‌روز شد` with the new date. After reopening, Home shows the month before or no row.
7. Home on day 14 and day 15 after closing.
8. A tenant change in the middle of the month, seen by the new tenant, the owner, and the old tenant who holds another unit. The old tenant without a unit cannot sign in.
9. A tenant who left, so that the owner holds the monthly account again: a month in which the account was not theirs shows the sentence, with or without an old balance.
10. A one-unit expense of another unit: not in the list, the total, the page source or the bill page.
11. Another unit in the address, on the report and with `from=report` on the bill page. Back from a bill goes to the same month and unit, and to Building when the month is open again.
12. 360 px at 100% and 320 px at 200%, with `۳۳۳٬۳۳۳٬۳۳۳٬۳۳۳` in every amount: no sideways scrolling. Light and dark, keyboard only, scripts off.
13. Print preview on A4 from dark mode: light, the parts above left out, `خصوصی` present, no card split. Other pages print as before.

## Open points

All criteria can be designed as written. Points the user should know:

1. **Old monthly account, "the same rule as My account".** That rule lists the old account forever, also when it is settled. Every later report of this owner would then have a second card with only zeros. Decided by the user on 2026-12-31: in the report it is left out when it is `تسویه` at the start and the end and has no entry in the month. "My account" does not change.
2. **"The end balance equals the running balance after the last entry of that month."** In a month without entries this is read as the balance after the last entry before it.
3. **Building page, not part of this issue.** `همه پرداخت‌ها` and `همه هزینه‌های پرداخت‌شده` allow the two conclusions in the privacy table. They were approved in the first design. If the user minds, a separate issue can leave the two lines out.
4. **`تازه` for 14 days** is a guess. A shorter time can be missed by someone who looks only at the end of the month.
5. **A saved link to a reopened month** gives `صفحه پیدا نشد`, as the criterion says, without a reason. A text such as "this report is being corrected" would be friendlier, but it would tell that the month was reopened.
6. **Changed names.** A renamed category appears with its new name in old reports, as the issue says.

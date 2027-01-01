# Manager downloads the table of all units as Excel (issue #86)

**Status: approved by the user on 2027-01-01, with every recommendation below.** 7 boards. All were exported and looked at, and the sums of every drawn table were calculated.

- Penpot file: `version-1`. Page: `issue-86`.
- Boards: `manager / months / <state> / <width> / <light or dark>` for the screen, `manager / sheet / <state> / Excel` for the file. `320 200%` means 320 px at 200% text.
- All names and amounts are invented.
- **The sheet follows `docs/design/issue-85/notes.md`**: styles, colours, widths, row heights, numbers, text cells, large amounts, print. This file has only what is different.
- The page `بستن ماه‌ها` is in `docs/design/issue-77/notes.md`. Everything not named here stays.

`{ماه}`, `{ماه پیش}`, `{پول}` and `{امروز}` are as in issue 85.

## The list on `بستن ماه‌ها`

### The warning

Directly above the list, after the rule about older months. Yellow message, `.alert.warning`, without a role. Shown when at least one month is closed.

> `فایل اکسل هر ماه، مانده همه واحدها را دارد و فقط برای مدیر است. آن را برای ساکنان نفرستید؛ هر ساکن گزارش واحد خودش را در برنامه دارد.`

(The Excel file of a month has the balance of every unit and is only for the manager. Do not send it to residents; each resident has the report of their own unit in the app.)

It is said once, before the links, and not in every row. It says what to do in place of sending it.

### The row of a closed month

The row is no longer one large link. It is a plain row with its actions in a part of their own at the bottom, below a thin line:

```
آذر ۱۴۰۵ · بسته
بسته شد: ۱۴۰۵/۱۰/۰۶ ساعت ۱۸:۳۰ · رضا نمونه
------------------------------------------
دانلود اکسل                     بازگشایی ‹
```

| Action | Where | Which rows |
|---|---|---|
| `دانلود اکسل` (Download Excel) | At the right, the start of the line | Every closed month |
| `بازگشایی ‹` (Reopen) | At the left end, where it is today | The last closed month only |
| none, no thin line | | Open and reopened months |

Why the two are not mixed up:

- They are at opposite ends, at least 24 px apart (150 px at 360 px). Each is 44 px high.
- They have different words, and only reopening has `‹`, because only it opens a page.
- `دانلود اکسل` is at the same place in every row. So the place of reopening never holds a download.
- A wrong tap does no harm: reopening first shows its confirmation page, as today, and a download changes nothing.
- At large text they are on two lines, the download first at the right, reopening below it at the left, 8 px apart.

Both are underlined, because they are links inside a row that is not a link.

**After the tap on `دانلود اکسل`:** the browser saves `building-report-1405-09.xlsx` and the page stays. Errors are as in issue 85, and the link has no attribute `download`. A month that was reopened in another tab answers `صفحه پیدا نشد`.

**Reopening, closing and all messages** of this page do not change. After closing, `✓ آذر ۱۴۰۵ بسته شد.` comes as today and the new row has both actions.

## User flow

1. Settings, `بستن ماه‌ها`, read the warning, `دانلود اکسل` in the row of the month.
2. Just closed a month: the page opens with the success message; the same link is in its row.
3. Reopen: `بازگشایی ‹`, confirmation, as in issue 77.

A manager who is also a resident finds the file of their own unit on `/report`, and this file only here.

## The sheet

Sheet name: `همه واحدها {ماه}`.

| # | Row | Text or content |
|---|---|---|
| 1 | Title | `گزارش همه واحدها، {ماه}` |
| 2 | Private line, yellow over all columns | `خصوصی: مانده همه واحدها در این فایل است. فقط برای مدیر است.` (Private: the balances of all units are in this file. It is only for the manager.) |
| 3 | Line | `آماده شد: ۱۴۰۵/۱۰/۰۶` or `به‌روز شد: …` |
| 4 | Line | `همه مبلغ‌ها به {پول} است. عدد منفی یعنی بدهکار.` |
| 5 | Line | `نقش هر نفر، وضعیت پایان {ماه} است.` (The role of each person is that of the end of the month.) |
| 6 | Two lines about large amounts | as in issue 85, only when needed |
| 7 | `حساب ماهانه`: header, rows, totals | |
| 8 | `حساب عمرانی`: header, rows, totals | |
| 9 | Fund: heading, amount, line | as in issue 85 |
| 10 | `هزینه‌های ساختمان در {ماه}`, line, header, rows, totals | as in issue 85 |

Line 5 is there because someone may have moved out since. The file shows who held the account at the end of the month.

### Unit tables

Headers: `واحد`, `نقش`, `مانده در پایان {ماه پیش}`, one column for each category charged in this account, `جمع سهم`, `پرداخت‌ها`, `مانده در پایان {ماه}`, `وضعیت`. `شما` is left out, because the figures are not the reader's.

**Order:** units as in the app. Inside a unit, the holder on the last day first, then the others, the latest first. This is the order of `BalancesAt`.

**Role**

| Who | Text |
|---|---|
| Owner or tenant on the last day of the month | `مالک`, `مستأجر` |
| Left by then | `مستأجر پیشین تا ۱۴۰۵/۱۰/۱۲`, `مالک پیشین تا …`: the words of the check page before closing, with the last day |
| Still the owner, but the monthly account had gone to a tenant by then | `مالک، حساب ماهانه قبلی`: the word of the owner's own report |

A person's own report also has `مستأجر، حساب ماهانه قبلی` (approved 2027-01-02), for someone who was the tenant at the end of the month, later bought the unit and let it. The role is always that of the end of the month. In this file the account counts as an old one only when it had gone to someone else **by the last day**, so that person is `مستأجر` here. If the code of this file ever marks a tenant's account as an old one, the text is `مستأجر، حساب ماهانه قبلی`, never `مالک`.

Without the last text, unit 4 has two monthly rows, `مستأجر` and `مالک`, and nothing says why.

**Totals:** `جمع`, all sums, and an **empty status**. The sum mixes debts and credits, so a word such as `بدهکار` would say that the building owes. The minus and the colour of the number stay.

A share of 0 is the number `0`, not an empty cell.

### Expense list

As in issue 85, without `سهم شما`. The line above it ends differently: `«پرداخت‌شده» و «پرداخت‌نشده» درباره پرداخت ساختمان تا امروز ({امروز}) است، نه پرداخت واحدها.` (… not the payments of the units.)

`واحد` is `مشترک` or, for an expense of one unit, `واحد ۳`.

### View and print

- **Columns A and B are fixed**, unit and role. Scrolled to the left, each amount keeps its unit and role. A line `#878D95` is at their edge. Rows are not fixed, because each table has its own header.
- The two fixed columns have 178 px. At 360 px on a phone about 150 px are left. Scrolled to the end of the monthly table, the unit, the role, the final balance and its status are visible together (phone board). Only the unit fixed would leave 270 px, but then two people of one unit look the same. If the user finds it too narrow, change to zoom 75% in Excel.
- While scrolled to the left, the titles and lines are cut off at the edge of the fixed columns. They are whole again at the start.
- A4, landscape, 1 page wide, as in issue 85. A page break stands before `هزینه‌های ساختمان`, so that the accounts and the expenses begin on their own page. The example takes two pages.
- On paper the private line is on the first page only. The footer has the sheet name `همه واحدها …` on every page.

## Drawn examples

**Azar 1405, rials, 12 units**, board `all units`. All sums checked.

| Table | Rows | Before | برق | آب | گاز | نظافت | بیمه | سایر | Share | Payments | Final |
|---|---|---|---|---|---|---|---|---|---|---|---|
| Unit 3, owner | | -1,150,000 | 210,000 | 270,000 | 240,000 | 500,000 | 350,000 | 640,000 | 2,210,000 | 2,500,000 | -860,000 |
| Unit 4, tenant | | 0 | 210,000 | 270,000 | 0 | 0 | 350,000 | 0 | 830,000 | 1,000,000 | 170,000 |
| Unit 4, owner | | 0 | 0 | 0 | 240,000 | 500,000 | 0 | 0 | 740,000 | 0 | -740,000 |
| Each other unit, owner | 10 | 0 | 210,000 | 270,000 | 240,000 | 500,000 | 350,000 | 0 | 1,570,000 | 0 | -1,570,000 |
| **Monthly** | **13** | **-1,150,000** | 2,520,000 | 3,240,000 | 2,880,000 | 6,000,000 | 4,200,000 | 640,000 | **19,480,000** | **3,500,000** | **-17,130,000** |

| Table | Rows | Before | لابی | Share | Payments | Final |
|---|---|---|---|---|---|---|
| Unit 3 | | 2,000,000 | 1,500,000 | 1,500,000 | 0 | 500,000 |
| Each other unit | 11 | 0 | 1,500,000 | 1,500,000 | 0 | -1,500,000 |
| **Project** | **12** | **2,000,000** | 18,000,000 | **18,000,000** | **0** | **-16,000,000** |

Shares 19,480,000 + 18,000,000 = expenses 37,480,000.

Unit 7 is sold on 10/05. Its row is still `مالک`, for the owner of Azar.

**Dey 1405, tomans, 3 units, tenant changed**, board `tenant changed, tomans`:

| Row | Before | آب | نظافت | Share | Payments | Final |
|---|---|---|---|---|---|---|
| ۱ مالک | -50,000 | 108,189.1 | 200,000 | 308,189.1 | 400,000 | 41,810.9 |
| ۲ مستأجر | 0 | 0 | 200,000 | 200,000 | 200,000 | 0 |
| ۲ مستأجر پیشین تا ۱۴۰۵/۱۰/۱۲ | -120,000 | 108,189.1 | 0 | 108,189.1 | 0 | -228,189.1 |
| ۲ مالک، حساب ماهانه قبلی | -30,000 | 0 | 0 | 0 | 0 | -30,000 |
| ۳ مالک | 0 | 108,189.1 | 200,000 | 308,189.1 | 0 | -308,189.1 |
| **جمع** | **-200,000** | 324,567.3 | 600,000 | **924,567.3** | **600,000** | **-524,567.3** |

The project table has three rows of zeros and no category column, because nothing was charged. Expenses: 924,567.3.

## States

| State | What shows | Board |
|---|---|---|
| One closed month | Warning, both actions | `months / one closed`: 360 light and dark, 320 200% |
| Several closed | Both actions in the last one, only the download in the older ones | `months / two closed / 360 / light` |
| None closed, and the last one reopened | No warning, no download | `issue-77`: `ready`, `nothing to close yet` |
| Error | As today | `issue-77`: `error` |
| Loading | None | none |
| Month without expenses | No category columns, sums 0, `هزینه‌ای در این ماه نیست` | text only |
| Sheets | | `sheet / all units / Excel`; `sheet / tenant changed, tomans / Excel` |
| Sheet on a phone, scrolled to the left | Fixed columns | `sheet / all units, scrolled / Excel on a phone` |

Drawing limits are those of issue 85.

## Styles on the page

No new colours or sizes. New, with existing values:

```css
/* A month with its actions below it. The row itself is not a link. */
.list-row.month { flex-direction: column; align-items: stretch; gap: 0; padding-bottom: var(--spacing-1); }
.month-actions { display: flex; flex-wrap: wrap; justify-content: space-between; gap: var(--spacing-2) var(--spacing-6); margin-top: var(--spacing-2); padding-top: var(--spacing-1); border-top: 1px solid var(--color-border); }
.month-actions a { display: flex; align-items: center; min-height: var(--size-touch); }
.month-actions a + a { margin-inline-start: auto; }
```

Only closed months have the class `month`. The download link has `data-enhance-nav="false"`.

## Accessibility

- **Keyboard:** in each row first the download, then reopening. Normal links; works with scripts off.
- **Labels:** both links have the month as hidden text, `دانلود اکسل آذر ۱۴۰۵` and `بازگشایی آذر ۱۴۰۵`, in the class `visually-hidden`. A list of links in a screen reader is then clear.
- **Warning:** plain text before the list, without a role, so it is not announced again on every visit.
- **Contrast:** links 5.39 light, 5.86 dark; warning 7.29 and 6.70.
- **Touch:** 44 px high, 24 px or more between them, 8 px when they are below each other.
- **Small screens:** at 320 px and 200% text the row has one column. The text now has the whole width, where today reopening takes half of it.
- **In Excel:** role, status and minus are text; colour repeats them.

## What to test

1. Download in every closed month; none in open and reopened ones. Reopening from the last one still goes to its confirmation page.
2. No link inside a link in the page source. Tapping the text of a row does nothing.
3. Close, reopen and close again: warning and links follow.
4. The sheet against both examples and, for each resident, against their own report of that month.
5. Order and texts of a unit with a present tenant, a former tenant and an owner with an old account; of a unit sold in the month.
6. No name and no phone in any part of the file, also not in its properties.
7. By hand in Excel on Windows and on a phone: fixed columns, widths, page break, print preview.
8. 320 px and 200% text, light and dark, keyboard, scripts off.

## Criteria and open points

All criteria can be designed as written.

1. **Addition: `مالک، حساب ماهانه قبلی`.** The criteria mark only people who left. The owner of unit 4 did not leave. Recommended: add this text. Approved. For a tenant see "Role".
2. **Addition: line 5 about the roles, and the page break.** Recommended: add both.
3. **"The first lines say that the file is private."** The title is row 1 and the private line row 2, so that both files begin alike. Recommended: accept.
4. **Two fixed columns** take half of a phone's width. Recommended: keep them, because the file is mainly for a computer.

For the user to check: the yellow warning is always on the page while a month is closed. At 320 px and 200% text it is 400 px high, seven lines.

Row heights and alignment are those of issue 85, seen in Excel there.

Seen in Excel on Windows while building (2027-01-02):

- The fixed columns hold, and the page break is kept although the page is fitted to one page wide.
- The line at the edge of the fixed columns is the one Excel draws itself, `#9B9B9B`. A file cannot choose its colour.
- **The example takes three pages, not two.** The accounts of 12 units are higher than one page, so the project table goes on after unit 9 on the second page. The expenses are on the third.

Not checked: the previews on phones.

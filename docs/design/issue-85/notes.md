# Resident downloads the monthly report as Excel (issue #85)

**Status: approved by the user on 2027-01-01, with every recommendation below.** 11 boards. All were exported and looked at, and the sums of every drawn table were calculated.

- Penpot file: `version-1`. Page: `issue-85`.
- Boards: `resident / report / <state> / <width> / <light or dark>` for the screen, `resident / sheet / <state> / Excel` for the file. `320 200%` means 320 px at 200% text.
- All names and amounts are invented. The figures are those of `docs/design/issue-78/notes.md`.
- The manager's file is in `docs/design/issue-86/notes.md`. It uses the layout, styles and number rules of this file.

In the texts, `{ماه}` is the month such as `آذر ۱۴۰۵`, `{ماه پیش}` the month before it, `{پول}` the word `ریال` or `تومان`, and `{امروز}` the day of the download such as `۱۴۰۵/۱۰/۰۸`.

## The link on the report page

| Part | Text |
|---|---|
| Link, class `.button.secondary` | `دانلود گزارش {ماه} (اکسل)` (Download the report of {month}, Excel) |
| Help below it, `.field-help` | `خصوصی: مانده حساب واحد ۳ در این فایل است.` (Private: the balance of unit 3 is in this file.) |

**Place:** after the account part and before `هزینه‌های ساختمان در {ماه}`. That is below `همه ردیف‌ها در «حساب من» ‹`, 8 px lower.

- At the top it would push the balance down, by about 76 px at 360 px and about 200 px at large text.
- At the end, after the fund, few people would find it: the page is about 1,900 px long.
- Here it is beside the balances that the help line is about. The text names the whole report, so it does not look like a file of the accounts alone.

**Form:** a secondary button, because every link around it opens a page. It has no `‹`, which in this app means "opens a page". `دانلود` is the word of the bill and backup pages.

**When it is there**

| Case | Link | Help |
|---|---|---|
| A report with figures | yes | yes |
| None of the accounts was theirs (info message) | yes, 16 px below the message | no; the file holds no balance |
| Empty month, one closed month, several units | yes | as above |
| No report yet, error, not found, no unit | no | no |
| Print | no | no |

**Address:** the shown month is always in it, also when the page was opened as `/report`. The unit is in it when it is in the address of the page. So a month that is closed in between does not change what is downloaded.

**What happens after the tap**

- The browser saves `report-1405-09-unit-3.xlsx`. The page stays and shows no message of its own; the browser shows the download.
- Reopened in between, or another person's address: the page `صفحه پیدا نشد`. Not signed in any more: the sign-in page. Not read: the present page `خطا`.
- For these answers the link must **not** have the attribute `download`. With it, a browser can show a failed download in place of the page.
- No loading state. One sheet is small; the browser shows its own progress. A second tap gives a second copy and changes nothing.

## User flow

1. Home, report row, report, `دانلود گزارش آذر ۱۴۰۵ (اکسل)`, file in the phone's or computer's downloads, open in Excel.
2. Another month: choose it at the end of the report, `نمایش این ماه`, then download.

## The sheet

One sheet, right to left, no merged cells, no formulas, nothing hidden, no comments, no Excel table objects or filters. Sheet name: `گزارش {ماه}`.

### Rows

| # | Row | Text or content | When |
|---|---|---|---|
| 1 | Title | `گزارش {ماه}` | always |
| 2 | Private line | `خصوصی: مانده حساب واحد ۳ در این فایل است.` | when there are figures |
| 3 | Line | `واحد ۳ · آماده شد: ۱۴۰۵/۱۰/۰۶` or `… · به‌روز شد: …` | always |
| 4 | Line | `همه مبلغ‌ها به {پول} است. عدد منفی یعنی بدهکار.` (All amounts are in {currency}. A negative number means debtor.) | with figures. Without figures only the first sentence |
| 5 | Two lines | `مبلغ‌های خیلی بزرگ در این فایل متن است تا هیچ رقمی گرد نشود.` / `اکسل این خانه‌ها را در جمع حساب نمی‌کند.` (Very large amounts are text in this file, so that no digit is rounded. / Excel does not count these cells in a sum.) | only when the file has such a cell |
| 6 | Empty row | | before every part |
| 7 | Part heading | `حساب ماهانه` | when the page shows a monthly or an old monthly account |
| 8 | Line | `شروع حساب شما در ۱۴۰۵/۰۹/۱۵` (Your account began on) | when the page has this label |
| 9 | Header, row of the account, totals row | see below | when the account was theirs |
| | or one line | `در {ماه} این حساب به نام شما نبود.` | when it was not |
| 10 | The same for `حساب عمرانی` | | when the page shows a project account |
| 11 | Part heading | `موجودی صندوق، جمع امروز ({امروز})` | always |
| 12 | Fund | A `مبلغ`, B the amount, C `کسری` only below zero | always |
| 13 | Line | `جمع پایان آذر نیست؛ ثبت‌های پس از آن هم حساب شده است.` | always |
| 14 | Part heading | `هزینه‌های ساختمان در {ماه}` | always |
| 15 | Line | `«پرداخت‌شده» و «پرداخت‌نشده» درباره پرداخت ساختمان تا امروز ({امروز}) است، نه سهم شما.` | when there are expenses |
| 16 | Header, expenses oldest first, totals row | see below | when there are expenses |
| | or one line | `هزینه‌ای در این ماه نیست` | when there are none |

None of the accounts theirs: rows 7 to 10 are replaced by two lines right after row 4, `در {ماه} واحد ۷ به نام شما نبود.` and `برای همین مانده و سهمی از این ماه ندارید. هزینه‌های ساختمان را در زیر ببینید.` (the page's message, in two cells because it is long).

A tenant's page shows one account, so the file has one table and does not mention the project account.

A date in a text says "today" on paper too, so `{امروز}` stands beside each "today".

### Unit table

Headers in this order: `واحد`, `نقش`, `مانده در پایان {ماه پیش}`, one column for each category, `جمع سهم شما`, `پرداخت‌های شما`, `مانده در پایان {ماه}`, `وضعیت`. The words for balances and payments are those of the page.

- Categories are in the order of the category list of the app (برق مشاعات, آب, گاز, …). Two expenses of one category are one column.
- `واحد` holds the number alone, `۳`. Role: `مالک` or `مستأجر`. The old monthly account: `مالک، حساب ماهانه قبلی`, or `مستأجر، حساب ماهانه قبلی` for a person who was the tenant at the end of the month (approved 2027-01-02).
- `وضعیت`: `بدهکار`, `بستانکار`, `تسویه`.
- Totals row: `جمع` in A, the sums, and an empty status. It repeats the single row; the criterion asks for it and the manager's file needs it.

### Expense list

Headers: `ردیف`, `تاریخ`, `حساب`, `دسته`, `توضیح`, `مبلغ`, `وضعیت پرداخت`, `واحد`, `سهم شما`.

- Same date: in the order in which they were saved.
- `واحد` is `مشترک` or `واحد ۳`. An empty description is an empty cell.
- `سهم شما` is the amount or the text `ندارد`. Without figures there is no such column.
- Totals row: `جمع` and the sum of `مبلغ`. **The cell under `سهم شما` is empty.** Its sum would add the monthly and the project account together. The sum of each account is in its own table.

### Columns

The tables are below each other, so they share their column widths. Width in characters of the normal font (Tahoma 10; 1 character is 7 px, plus 5 px for each column):

| Column | Unit table | Expense list | Least width |
|---|---|---|---|
| A | Unit | Row number | 8 |
| B | Role; fund amount | Date | 16 |
| C | Balance before | Account | 16 |
| D | 1st category | Category | 16 |
| E | 2nd category, or the next column | Description | 24 |
| F and on | Further columns | Amount, paid, unit, share | 14 |

- **A column is as wide as its longest number plus 2 characters, when that is more.** Otherwise Excel shows `####`. Count the sign, the separators and the decimal. Text cells with a large amount count too.
- The two balance headers have a line break after `مانده در پایان`, so that the month and its year stay together.
- Texts in tables and headers wrap inside the cell. The titles, headings and lines do not wrap; they run over the empty cells beside them.
- **Every row has a written height** (approved 2027-01-02). The automatic height of Excel, 12.5 points for a line, cuts the tails of Persian letters and the second line of wrapped cells.
  - One line: 18 points (24 px), also for an empty row. Each further line: 16.5 points more, so two lines are 34.5 points (46 px). Part heading 23.4, title 28.8.
  - The number of lines comes from the widths of the letters in Tahoma, rounded up, and the width of the column. A row can be a line or more too high, and must not be too low. Most table headers get the height of three lines, although a screen may show two.
  - A large amount that is a text does not wrap. Its column is wide enough.
  - Excel allows at most 409 points, which is 24 lines of this height. Of a text with more lines than fit, the cell shows only a part; the whole text stays in the cell and in the formula bar. A description of 200 wide letters had at most 17 lines in Excel, so in practice only many typed line breaks reach this.

### Styles

Excel has no colours of the app's theme, so these are fixed values, from the light theme. Font: Tahoma, which Windows and Mac have with Persian letters. A phone takes its own font.

| Style | Font | Fill | Edge |
|---|---|---|---|
| Title | 16 bold `#0A1317` | none | none |
| Private line | 10 bold `#753F07` | `#F9EDCC`, from A to the last used column | none |
| Line | 10 `#0A1317` | none | none |
| Part heading | 13 bold `#0A1317` | none | none |
| Header | 10 bold `#0A1317`, wrapped | `#D9E1E7` | below: thin `#878D95` |
| Cell | 10 `#0A1317` | none | below: thin `#DAE1E8` |
| Totals | 10 bold `#0A1317` | `#F1F4F7` | above: medium `#878D95` |
| Debt (balance before, final balance, their totals, status, fund below zero, `کسری`) | `#C40F2C` | of the row | of the row |
| Credit (both balances, their totals, status; not the fund) | `#0B7421` | of the row | of the row |
| Settled, the status only | `#445564` | of the row | of the row |

- The final balance and the fund amount are bold.
- Gridlines are off. The sheet has its own lines.
- All cells are at the right, also numbers, so that the last digits are under each other. Vertical: middle.
- Seen in Excel, in a sheet from right to left:
  - A number with the written alignment "right" stands at the **left**. So number cells have no horizontal alignment; Excel then puts them at the right.
  - A text with the written alignment "right" stands at the right in both reading orders: large amounts, and Latin descriptions too.
  - Excel does not follow the alignment of the first cell style of a file. That style stays empty and unused.
  - The reading order "context" goes by the first character, also when it is a sign. So the app sets the order of typed texts itself, by the first letter.
- Number cells have the reading order left to right, so that the minus stands before the number.
- **Colour is never the only sign of debt:** the minus and the word `بدهکار` say it, and `کسری` for the fund.

Contrast: debt 6.08 on white and 5.51 on the totals row; credit 5.94 and 5.38; settled 7.69; header 14.19; private line 7.29; other text above 17.

### Numbers

| What | Format |
|---|---|
| Whole amount | `#,##0` |
| Tomans with a decimal | `#,##0.0` |
| Row number | `0` |
| 1,000,000,000,000,000 rials and more, plus or minus, also when shown in tomans | Text, written `-1,000,000,000,000,000`, with separators |
| Date | Text, `۱۴۰۵/۰۹/۰۵` |
| Text that begins with `=`, `+`, `-`, `@` | Text with the quote prefix |

Number cells show Latin digits; texts and dates have Persian digits, as in the app. Excel can show a number in Persian digits only with a special format whose support on phones is not known (open point 3).

### View and print

- Opens at A1, zoom 100%. No fixed panes: on a phone two fixed columns would take half of the width, and there is only one unit to follow.
- A4, landscape, fit to 1 page wide and any number of pages high. Margins 10 mm. Footer: sheet name at the right, page of pages at the left.
- The widest example (13 columns, 1,409 px) is printed at about 74%, which makes 10 point text about 7.4 point. With more categories it gets smaller.
- The file properties hold no name of a person and no name of a computer.

### Excel on a phone

- At 360 px and 100% zoom the first view shows the title, the private line, unit, currency, and the columns A to C with the balance before. The final balance needs scrolling to the left. The report page is the phone view of the same figures; the file is for keeping and calculating.
- The texts above the tables are short, so that most of each is visible without scrolling.
- iPhone and Android can open the file in a preview in place of Excel. To be checked by hand.

## Drawn examples

Azar 1405, rials. Checked: in each row, before + payments − share = final.

| Board | Table | Before | Categories | Share | Payments | Final |
|---|---|---|---|---|---|---|
| Two accounts, unit 3 | Monthly | -1,150,000 | برق 210,000; آب 270,000; گاز 240,000; نظافت 500,000; بیمه 350,000; سایر 640,000 | 2,210,000 | 2,500,000 | -860,000 |
| | Project | 2,000,000 | لابی 1,500,000 | 1,500,000 | 0 | 500,000 |
| Tenant from 09/15, unit 4 | Monthly | 0 | برق 210,000; آب 270,000; بیمه 350,000 | 830,000 | 1,000,000 | 170,000 |
| Not theirs, unit 7 | none | | | | | |

Expense totals: 37,480,000 for unit 3 (seven rows), 36,840,000 for units 4 and 7 (six rows). Fund 58,300,000.

Dey 1405:

| Board | Table | Before | Share | Payments | Final |
|---|---|---|---|---|---|
| Owner of a rented unit, tomans, unit 5 | Monthly, old account | -30,000 | 0 | 30,000 | 0 |
| | Project | 50,000 | 120,000 (چیلر) | 0 | -70,000 |
| Very large amounts, unit 2 | Monthly | -1,000,000,000,000,000 (text) | 250,000,000 (آب) | 0 | -1,000,000,250,000,000 (text) |
| | Project | sentence "not in your name" | | | |

Expense totals: 2,352,000 tomans, and 3,000,000,000 rials. The second board also shows the fund below zero and a description that begins with `=`.

## States

| State | What shows | Board |
|---|---|---|
| Filled | Button and help | `report / filled, download`: 360 light and dark, 320 200%, 1280 light |
| Not theirs in that month | Button without help | `report / unit was not theirs, download / 360 / light` |
| Empty: no report yet | No button; page as today | `issue-78`: `no report yet` |
| Empty month | Button; file with zero sums and `هزینه‌ای در این ماه نیست` | text only |
| Error | No button; page as today | `issue-78`: `error` |
| Print | No button; page as today | `issue-78`: `A4 print` |
| Loading | None | none |
| Sheets | | `sheet / filled, two accounts`; `tenant from the middle of the month`; `unit was not theirs`; `owner of a rented unit, tomans`; `very large amounts`; each `/ Excel` |
| Sheet on a phone | First view | `sheet / filled, two accounts / Excel on a phone` |

The screen boards end after the heading and note of the expenses; the rest is as today. The sheets are drawn with Vazirmatn in place of Tahoma and with rows a little higher than in Excel. `٬` is drawn as a comma on the screen boards.

## Styles on the page

No new colours or sizes.

```css
.report > .button { margin-top: var(--spacing-2); }
.report > .alert + .button { margin-top: var(--spacing-4); }
```

The button and its help have the class `no-print`, and the button has `data-enhance-nav="false"`.

## Accessibility

- **Keyboard:** one link in reading order, after `همه ردیف‌ها در «حساب من»`. Works with scripts off.
- **Label:** the text itself says download, which month and Excel. The help is tied to the link with `aria-describedby`.
- **Contrast:** button 14.19 light, 8.63 dark; help 6.97 and 9.14.
- **Touch:** 48 px high, full width.
- **Small screens:** at 320 px and 200% text the button text takes two lines and the help two. No word is split.
- **In Excel:** headers are text in the row directly above their data, no cell is merged, and each table has a heading. A screen reader can therefore read it cell by cell from A1.

## What to test

1. The button for one and several closed months, several units, a tenant, a person without figures; its address has the shown month. Absent in the states above and in print preview.
2. The file against the page for each example. Every row and column sum.
3. Widths: 333,333,333,333 in rials and 33,333,333,333.3 in tomans, plus and minus, also as a total and as the fund: no `####`.
4. 999,999,999,999,999 is a number; 1,000,000,000,000,000 is text and the two lines appear. The same in tomans.
5. Excel on Windows by hand: no repair message, right to left, minus before the number, no line or letter tail cut off in wrapped rows, `SUM`, print preview one page wide.
6. Excel or the preview on one iPhone and one Android phone: opens, right to left, Persian readable.
7. 320 px and 200% text, light and dark, keyboard, scripts off.

## Criteria and open points

All criteria can be designed. Four need a word or a decision:

1. **No total under `سهم شما` in the expense list.** One criterion says that no figure adds the two accounts together; another says that a sum over an amount column gives the total. For this one column they contradict. Recommended: leave the cell empty, and add to the `SUM` criterion "except the column `سهم شما`, which has no total".
2. **"Unit numbers … show exactly as typed."** The app shows every unit number with Persian digits. Recommended: in the file too, `۳`; everything else in the number as typed. In the file name the digits are Latin, as in the criterion. A Persian letter stays in the file name, so the answer needs the `filename*` form beside a plain one.
3. **Latin digits in number cells.** Recommended: keep the formats of the issue. They work everywhere, and the cells are real numbers.
4. **Addition: the private line in the sheet.** Not in the criteria. The print has the same line. Recommended: add it. It comes after the title, so the order of the criterion stays.

For the user to check: the place of the button, and Tahoma as the font.

Checked in Excel on Windows while building (2027-01-02): row heights, alignment, the minus and the column widths. Not checked: the previews on phones.

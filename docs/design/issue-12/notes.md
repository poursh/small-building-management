# Add an expense (issue #12)

Penpot file: `version-1` (the connected file; it holds the pages the earlier notes call `New File 1`). Page: `issue-12`. Boards are named `manager / expenses / <state>`, 360 px wide, Persian, right to left. All names and amounts are invented. "Today" is 6 Dey 1405. No dark boards; colours follow issues 22 and 29. No prototype links.

The approved boards on `issue-22` still apply where this page does not replace them.

## Changes to the approved design

- **No bill file until issue 14.** The form has no file field; detail has no `دیدن قبض`, upload or `بدون قبض`. Ignore the approved boards `form loading upload` and `form error upload` for now.
- **Detail** shows no actions yet (they are issue 13), and names who each share is charged to.
- **List** has a month heading above the rows.
- **New states:** saved and next, unit without owner, no units.

## Who may open it

Only a manager. A resident gets the built not found page (403), for a sent form too. A visitor goes to sign in.

## List (`/manager/expenses`)

Header `هزینه‌ها` with `حساب`, bottom navigation with `هزینه‌ها` current. In order: success message if any, primary `ثبت هزینه تازه`, select `ماه`, `نمایش این ماه`, heading `هزینه‌های دی ۱۴۰۵`, rows.

- One Jalali month at a time, chosen by the month of the expense date. The select lists every month with an expense, plus the current month, newest first. The current month is chosen on first load.
- Rows newest date first; same date, last saved first.
- Row: category; `<date> · <ماهانه|عمرانی> · <همه واحدها|واحد ۷>`; description if any; amount; `پرداخت‌شده` or `پرداخت‌نشده`. The whole row links to detail, where the shares are.

| State | What shows | Board |
|---|---|---|
| Filled | As above | `filled by month` |
| Saved | `✓ هزینه ذخیره شد.`, the list shows the month of the saved expense | `filled after save` |
| Empty month | `هزینه‌ای در این ماه ثبت نشده` | `issue-22`: `empty` |
| Load error | Message and `تلاش دوباره` | `issue-22`: `error` |

## Form (`/manager/expenses/new`)

Header `هزینه تازه`, back to the list, no bottom navigation. Fields in order:

| Field | Control | Start value |
|---|---|---|
| دسته | Select of all categories in their order | `انتخاب کنید` |
| حساب | Radio pair `ماهانه / عمرانی` | ماهانه |
| تقسیم | Radio pair `همه واحدها / فقط یک واحد` | همه واحدها |
| واحد | Select, only with `فقط یک واحد` (CSS only; without support always shown and ignored for all units) | `انتخاب کنید` |
| مبلغ (ریال) | Numeric | empty |
| تاریخ | Typed Jalali, hint `سال/ماه/روز` | today |
| توضیح (اختیاری) | One line, at most 200 characters | empty |
| پرداخت شده است | Checkbox | off |

Buttons: primary `ذخیره` (to the list), secondary `ذخیره و ثبت بعدی` (stays on the form).

### Save and next

The form reloads with `✓ هزینه ذخیره شد: آب، ۵٬۰۰۰٬۰۰۰ ریال.` and `هزینه بعدی را وارد کنید.` The date is kept; everything else is back to its start value; focus is on `دسته`. Board: `form saved, next`.

### No second expense

Every save answers with a redirect. The form carries a one-time token, so a double click, a resend or a back-and-resend stores nothing and shows the same success result. Two expenses with the same values typed on two fresh forms are allowed.

### Errors

Summary `ذخیره نشد. موارد زیر را درست کنید.`; nothing is saved; typed values are kept. Board: `form error`.

| Field | Message |
|---|---|
| دسته | `دسته را انتخاب کنید.` |
| واحد | `واحد را انتخاب کنید.` |
| مبلغ, missing or unreadable or decimal | `مبلغ را به ریال و بدون اعشار وارد کنید.` |
| مبلغ, zero or negative | `مبلغ باید بیشتر از صفر باشد.` |
| تاریخ, missing or unreadable | `تاریخ را به شکل ۱۴۰۵/۱۰/۰۶ بنویسید.` |
| تاریخ, before 1 Azar | `تاریخ پیش از ۱ آذر ۱۴۰۵ پذیرفته نمی‌شود.` |
| تاریخ, after today | `تاریخ آینده پذیرفته نمی‌شود.` |

### States

| State | Board |
|---|---|
| Empty | `form empty` |
| Filled, one unit without owner | `form filled one unit no owner` |
| Error | `form error` |
| Saved and next | `form saved, next` |
| No units: `هنوز واحدی ثبت نشده است`, `برای ثبت هزینه، اول واحدها را ثبت کنید.`, `رفتن به واحدها`, no form | `form no units` |
| Load or save failure | General error page. No loading state (server rendering) |

## Split and who is charged

- **All units:** every unit that exists now, by its current weight, including units without an owner. Shares are stored at save. Leftover rials go one each in unit-number order. Units added later are not charged.
- **One unit:** the whole amount.
- **Person:** whoever held that account of the unit on the **expense date**: monthly, the tenant or else the owner; project, the owner.
- **Unit without owner:** the share is stored for the unit. When the owner is recorded (from 1 Azar) it becomes theirs. On the form, choosing such a unit shows `مالک واحد ۵ ثبت نشده است. سهم ذخیره می‌شود و با ثبت مالک به نام او می‌رود.` Showing this as soon as the unit is chosen needs a script; without it, it shows only after a failed save, and the detail page says it in all cases.
- **Later changes of tenant or owner with a past date** (change, add from a date, correct, undo) move the shares of expenses on or after the handover date to the new holder, and back again. Amounts never change.

## Detail (`/manager/expenses/{id}`)

Header `جزئیات هزینه`, back to the list of that month. Facts card: category as heading, `مبلغ`, `تاریخ`, `حساب`, `تقسیم` (`همه واحدها` or `فقط واحد ۷`), `وضعیت`, `توضیح` if any. Card `سهم واحدها`: for each unit in number order, `واحد ۳`, under it `<name> (<مالک|مستأجر>)` or `مالک ثبت نشده` in warning colour, and the share. Former holders are named as they are, without `پیشین`.

Boards: `detail shared` (12 units, rounding, one without owner), `detail one unit`. Load error and not found: approved.

## User flow

Record a month: `هزینه‌ها` (or overview), `ثبت هزینه تازه`, fill, `ذخیره و ثبت بعدی` for each bill, `ذخیره` on the last, list, a row to see the shares.

## Accessibility

- **Keyboard:** order is `دسته`, account, split, unit, amount, date, description, paid, `ذخیره`, `ذخیره و ثبت بعدی`. Focus starts on `دسته` on a new form. Arrows move between radios, Space ticks, typing a letter jumps in the select, Enter presses `ذخیره`. A whole expense can be entered without a pointer.
- **Labels:** visible labels; the two radio pairs are `fieldset`s with legends; errors tied with `aria-describedby` and `aria-invalid`. The error summary takes focus. After save and next the success message has `role="status"`. Each share row is one list item read as unit, name, amount.
- **Numeric fields:** `inputmode="numeric"`, left to right.
- **Contrast:** approved pairs. **Meaning without colour:** statuses and the missing owner are words.
- **Small screens:** one column, no horizontal scroll down to 320 px; long amounts and names wrap; controls at least 44 px.

## Confirm pages of the change-of-holder screens

Once expenses exist, a change of tenant or owner can move shares from one person to another. Each confirm page of issue 9 then says so, as the **last line of its consequences**. The other lines stay as built.

### Sentence

`سهم هزینه‌های <حساب> واحد <بازه> از <از کسی> به <به کسی> می‌رود.`

| Part | Text |
|---|---|
| `<حساب>` | `ماهانه`, `عمرانی`, or `ماهانه و عمرانی` |
| `<بازه>`, open | `از ۱۴۰۵/۱۰/۰۳ به بعد` |
| `<بازه>`, between two dates | `از ۱۴۰۵/۱۰/۰۱ تا پیش از ۱۴۰۵/۱۰/۰۳` (the first date moves, the second does not) |
| `<از کسی>`, `<به کسی>` | The person's name. An owner who takes the monthly account, or gives it up, is named `<name> (مالک)` |

- The line shows only when at least one share of a not cancelled expense really moves. Otherwise the page is unchanged. No amount is shown.
- The accounts, dates and names come from the shares that would move. If they differ (two receivers, or different ranges for the two accounts), write one sentence for each.

### Where it applies

| Confirm page | Sentence |
|---|---|
| Add tenant from a date | `سهم هزینه‌های ماهانه واحد از <تاریخ تحویل> به بعد از <مالک> (مالک) به <مستأجر تازه> می‌رود.` |
| Change tenant | `سهم هزینه‌های ماهانه واحد از <تاریخ تحویل> به بعد از <مستأجر پیشین> به <مستأجر تازه> می‌رود.` |
| Change tenant, no new tenant | Same, to `<مالک> (مالک)` |
| Change owner, unit has a tenant | `سهم هزینه‌های عمرانی واحد از <تاریخ انتقال> به بعد از <مالک پیشین> به <مالک تازه> می‌رود.` |
| Change owner, no tenant | The same with `ماهانه و عمرانی` |
| Correct tenant, date moved earlier | `سهم هزینه‌های ماهانه واحد از <تاریخ درست> تا پیش از <تاریخ ثبت‌شده> از <دارنده پیشین> به <مستأجر> می‌رود.` |
| Correct tenant, date moved later | `… از <تاریخ ثبت‌شده> تا پیش از <تاریخ درست> از <مستأجر> به <دارنده پیشین> می‌رود.` The receiver is the previous tenant, or the owner `(مالک)` |
| Correct the date of a departure | Between the two dates: moved later, from `<مالک> (مالک)` to `<مستأجر پیشین>`; moved earlier, the other way |
| Correct owner, date | Between the two dates, from the owner who loses those days to the one who gains them; `عمرانی`, plus `ماهانه` for the days the monthly account moves too |
| Correct tenant or owner, person only | No new line. The built line `هرچه برای این دوره ثبت شده به نام <name> می‌شود.` covers it |
| Correct person and date together | The built line, then the date sentence with the right person's name |
| Undo a tenant who came | `سهم هزینه‌های ماهانه واحد از <تاریخ> به بعد از <مستأجر> به <کسی که حساب به او برمی‌گردد> می‌رود.` (`(مالک)` when it is the owner) |
| Undo a departure | `… از <تاریخ خروج> به بعد از <مالک> (مالک) به <مستأجر> می‌رود.` |
| Undo a change of owner | `سهم هزینه‌های <عمرانی، یا ماهانه و عمرانی> واحد از <تاریخ انتقال> به بعد از <مالک تازه> به <مالک پیشین> می‌رود.` |

`ثبت مالک` for a unit without owner has no confirm page and gets no line.

In `مستأجر تازه با مانده صفر شروع می‌کند.` the zero is the start; the moved shares are then charged to that person.

Boards: `manager / units / change tenant confirm with shares` (open range), `manager / units / correct tenant date confirm with shares` (between two dates). The other pages use the same place and style.

The part for correct and undo, and for past dates, applies as soon as expenses exist, so it is built with this issue.

## For testing

A renamed category (issue 10) shows its new name in the list and detail.

## Criteria notes

- **"List grouped by Jalali month":** designed as one month per view with a month heading, as approved, not all months under headings on one long page.

## Decisions to check

1. One month at a time, chosen from a list.
2. Future expense dates are refused. No criterion says so; the holder on a future day is not known.
3. Units without an owner still get their share, which goes to the owner once recorded.
4. The detail page names who is charged for each share.
5. Save and next keeps only the date.
6. Description at most 200 characters.
7. The new sentence on the change, correct and undo confirm pages, shown only when shares move.
8. Nothing about bills until issue 14.

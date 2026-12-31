# Close a month and protect its records (issue #77)

**Status: approved 2026-12-31, with the criteria of the issue and the added warning about opening balances (point 1 at the end).**

- Penpot file: `version-1`. Page: `issue-77`.
- Boards are named `manager / <screen> / <state> / <width> / <light or dark>`. They are 360 px wide; `320 200%` means 320 px at 200% text.
- All names, phones and amounts are invented. Each board is its own example; they do not tell one continuous story.
- "Today" on most boards is 6 Dey 1405, so Azar is over and Dey is not.
- Look: `docs/design/issue-73/notes.md`. Large text: `docs/design/issue-75/notes.md`.

## Words

One word for one thing, on every screen.

| Meaning | Persian | Use |
|---|---|---|
| Close a month | `بستن` | `بستن آذر ۱۴۰۵`, `بسته شد` |
| Closed | `بسته` | `آذر ۱۴۰۵ بسته است` |
| Open | `باز` | `دی ۱۴۰۵ · باز` |
| Reopen | `بازگشایی` | not `باز کردن`, which already means "open this page" on Settings |
| Ready to close | `آماده بستن` | |
| The section | `بستن ماه‌ها` | title of the page and of its Settings row |

`قفل` (lock) is not used: it already means the sign-in lock.

In the texts below, `{ماه}` is a month such as `آذر ۱۴۰۵`, `{آخرین}` the last closed month, and `{روز باز}` the first open day, such as `۱۴۰۵/۱۰/۰۱`.

## Where the manager finds it

| Place | What | Why |
|---|---|---|
| Settings, first row | `بستن ماه‌ها`, always there | The fixed place, for the history and for reopening. First, because it is the only row used every month |
| Overview, one row under the fund card | Only while a month is ready to close | A reminder at the right time. It is under the record buttons and the fund, so recording is not slower |

Recording an expense or payment has no new step. Dates start at today, and the current month can never be closed.

## User flow

1. **Close.** Overview row `بررسی ‹` (or Settings, `بستن ماه‌ها`, `بررسی و بستن {ماه}`), check page, `بله، بسته شود`, months page with a success message. When several months wait, the next one is the button on that page.
2. **Correct a mistake in a closed month.** The entry page says the month is closed and links to `بستن ماه‌ها`; `بازگشایی ‹`, confirmation, `بله، بازگشایی شود`; correct the entry; close again.
3. **An older month.** Reopen the last one, then the one before it, and so on. Afterwards close them again in order.

## Addresses

| Page | Address | Back link |
|---|---|---|
| Months | `/manager/settings/months` | Settings |
| Check before closing | `/manager/settings/months/1405-09/close` | Months |
| Confirm reopening | `/manager/settings/months/1405-09/reopen` | Months |

Manager only, like the rest of `/manager`. No bottom navigation, like the other pages under Settings. The check page of a month that is not the next one, or not over, and the reopen page of a month that is not the last closed one, go to the months page. An address that is not a month answers "not found".

## Screens

### Settings

New first row, before `دسته‌های هزینه`. Title `بستن ماه‌ها`, action `باز کردن ‹`. It does not count in `… مورد هنوز کامل نشده است`.

| Case | Second line | English |
|---|---|---|
| A month is ready | `{ماه} آماده بستن است` | is ready to close |
| Several are ready | `{ماه بعدی} آماده بستن است · ۳ ماه باز مانده` | 3 months are left open |
| None ready, some closed | `بسته تا پایان {آخرین}` | closed to the end of |
| None ready, none closed | `هنوز ماهی برای بستن نیست` | no month to close yet |

### Overview

A list row under the fund card, linking straight to the check page. Not shown when no month is ready or while there are no units.

- Title: `آذر ۱۴۰۵ آماده بستن است`. Action: `بررسی ‹` (check).
- Second line, one month: `اگر ثبت‌های آن کامل است، ماه را ببندید.` (If its records are complete, close the month.)
- Second line, several: `۳ ماه آماده بستن است. ماه‌ها به ترتیب بسته می‌شوند.` (3 months are ready. Months are closed in order.)

### Months (`بستن ماه‌ها`)

From top to bottom: header, message if any, the next month, the rule about older months, the list.

**The next month**

| Case | Content |
|---|---|
| Ready | Primary button `بررسی و بستن {ماه}`. Under it: `{ماه} تمام شده و آماده بستن است. اگر هزینه یا پرداختی از این ماه مانده، اول آن را ثبت کنید.` (is over and ready. If an expense or payment of it is missing, record it first.) |
| Several ready | The same button. Under it: `۳ ماه آماده بستن است. ماه‌ها به ترتیب بسته می‌شوند. اگر هزینه یا پرداختی از این ماه مانده، اول آن را ثبت کنید.` |
| None closed, first not over | No button. `هنوز ماهی برای بستن نیست. آذر ۱۴۰۵ را از ۱۴۰۵/۱۰/۰۱ می‌توانید ببندید.` (No month to close yet. You can close Azar from 1 Dey.) |
| Some closed, next not over | No button. `هنوز ماه دیگری برای بستن نیست. دی ۱۴۰۵ را از ۱۴۰۵/۱۱/۰۱ می‌توانید ببندید.` |

**The rule about older months**, only when two or more are closed: `فقط آخرین ماه بسته بازگشایی می‌شود. برای ماه قدیمی‌تر، ماه‌های پس از آن را یکی‌یکی بازگشایی کنید.` (Only the last closed month can be reopened. For an older one, reopen the months after it one by one.)

**The list.** One row for each month from Azar 1405 to the current one, newest first. Title: `{ماه} · باز` or `{ماه} · بسته`. Then, for an open month, one of:

- `هنوز تمام نشده` (not over yet)
- `آماده بستن` (ready to close)
- `پس از بستن آذر ۱۴۰۵` (after closing Azar 1405)

Then the history of that month, newest first, one line each, all of them, also after closing again:

- `بسته شد: ۱۴۰۵/۱۰/۰۶ ساعت ۱۸:۳۰ · رضا نمونه` (Closed: date, time, name)
- `بازگشایی شد: ۱۴۰۵/۱۱/۱۲ ساعت ۰۹:۴۰ · رضا نمونه` (Reopened)

Time is Iran time. The name is the person's name in the app. A manager who is not a resident has no name there, so the mobile number is shown instead, isolated left to right.

Only the row of the last closed month is a link, with the action `بازگشایی ‹`. The others are plain rows.

**Messages**

| When | Kind | Text |
|---|---|---|
| Closed | success | `✓ آذر ۱۴۰۵ بسته شد.` |
| Reopened | success | `✓ دی ۱۴۰۵ بازگشایی شد. پس از اصلاح، دوباره آن را ببندید.` (Reopened. After correcting, close it again.) |
| An old form was sent | warning | `این فرم قدیمی بود و چیزی تغییر نکرد. وضعیت فعلی ماه‌ها را در زیر ببینید.` (This form was old and nothing changed. See the current state below.) |
| Not read | error | `ماه‌ها دریافت نشد. دوباره تلاش کنید.` with `تلاش دوباره` |

**Sent twice.** The close and reopen forms carry the state of the month they were shown for (for example the number of its history lines).

- The state is the same: do it.
- It has changed, and the last history line is what this form asked for and is the first one after that state: this form was sent twice. Show the same success message, add nothing.
- Anything else (for example Back to a close form after the month was closed and reopened): the warning above, add nothing.

### Check before closing (`بستن آذر ۱۴۰۵`)

In this order:

1. **Info message**, two paragraphs:
   - `پس از بستن، هزینه‌ها و پرداخت‌های آذر ۱۴۰۵ اصلاح یا لغو نمی‌شود و مالک و مستأجر آن روزها عوض نمی‌شود. مانده‌های اول دوره هم دیگر تغییر نمی‌کند. اگر لازم شد، ماه را بازگشایی کنید.` (After closing, its expenses and payments are not corrected or cancelled, and the owner and tenant of those days do not change. The opening balances do not change any more either. If needed, reopen the month.) The sentence about opening balances is only for Azar 1405.
   - `بستن، مانده‌ها و موجودی صندوق را عوض نمی‌کند. موارد زیر مانع بستن نیست.` (Closing does not change balances or the fund. The items below do not prevent closing.)
2. **Warning, empty month:** `آذر ۱۴۰۵ خالی است: هزینه یا پرداختی ندارد که در مانده‌ها حساب شود.` (is empty: it has no expense or payment that counts.) A month with only cancelled entries is empty too.
3. **Warning, Azar only, opening balances never saved:** `مانده‌های اول دوره هنوز ثبت نشده است. پس از بستن، برای ثبت آن‌ها باید ماه را بازگشایی کنید.` (Not recorded yet. After closing, you must reopen the month to record them.) Link `مانده‌های اول دوره`. This is an addition, see open point 1.
4. **`هزینه‌های پرداخت‌نشده تا پایان آذر ۱۴۰۵ · <sum>`** and rows as on the overview, each a link to the expense. Every expense dated up to the last day of the month that is unpaid now. None: `هزینه پرداخت‌نشده‌ای نیست.`
5. **Card `بدهکاران در پایان آذر ۱۴۰۵`** (who owed at the end of Azar), with the note `پرداخت‌های پس از ۱۴۰۵/۰۹/۳۰ حساب نشده است.` (Payments after that day are not counted.) One line for each person and account with a debt on the last day: `واحد ۳ · سارا نمونه`, then `مستأجر · ماهانه`, and the amount. Someone who had left by then: `مستأجر پیشین تا ۱۴۰۵/۰۹/۱۴ · ماهانه`. In unit order, monthly before project. None: `کسی بدهکار نیست.` and no note.
6. **Fund card.** Label `موجودی صندوق، جمع امروز (۱۴۰۵/۱۰/۰۶)` (today's total). Under the amount: `جمع پایان آذر نیست؛ ثبت‌های پس از آن هم حساب شده است.` (Not the total at the end of Azar; later records are included.) Below zero: the red pill `کسری`, as on the overview.
7. Primary `بله، بسته شود` (Yes, close it). Secondary `انصراف`, to the months page.

**A unit without an owner.** The page has only this error, one button for each such unit, and no confirm button:

- `آذر ۱۴۰۵ را هنوز نمی‌توان بست.` / `مالک این واحدها ثبت نشده است. اول مالک را ثبت کنید، سپس ماه را ببندید.` (Cannot be closed yet. These units have no owner. Record the owner first, then close.) With one unit: `مالک واحد ۷ ثبت نشده است. …`
- Secondary button `ثبت مالک واحد ۷`. It opens the owner form of that unit, as on opening balances, and saving goes to the unit page.

The same page is the answer when the owner went missing after the check page was opened.

**Not read:** `اطلاعات آذر ۱۴۰۵ دریافت نشد. دوباره تلاش کنید.` with `تلاش دوباره`.

If an entry was added in another tab after the check page was opened, closing still works. The lists are information, not a condition.

### Confirm reopening (`بازگشایی آذر ۱۴۰۵`)

1. Warning: `آذر ۱۴۰۵ بازگشایی شود؟ خود بازگشایی چیزی را عوض نمی‌کند، ولی هر اصلاح پس از آن می‌تواند مانده‌های قبلی را عوض کند.` (Reopen? Reopening itself changes nothing, but any correction after it can change earlier balances.)
2. Card `تا وقتی دوباره آن را نبندید، این‌ها قابل تغییر است:` (Until you close it again, these can be changed:), a list:
   - `هزینه‌ها و پرداخت‌های آذر ۱۴۰۵: افزودن، اصلاح و لغو` (add, correct, cancel)
   - `قبض هزینه‌های آن: جایگزینی` (replace bills)
   - `مالک و مستأجر روزهای آن` (owner and tenant of its days)
   - Azar 1405 only: `مانده‌های اول دوره و موجودی اول صندوق`
3. Other months than the first: `آذر ۱۴۰۵ بسته می‌ماند.` (stays closed). From the third month on: `ماه‌های پیش از آن بسته می‌ماند.`
4. `نام شما و زمان بازگشایی در سابقه ماه می‌ماند.` (Your name and the time stay in the history.)
5. Danger `بله، بازگشایی شود`. Secondary `انصراف`.

### Expense and payment lists

No mark on the rows. One info message for the shown month, after `نمایش این ماه`:

- `آذر ۱۴۰۵ بسته است. هزینه‌های این ماه اصلاح یا لغو نمی‌شود.` (is closed. Its expenses are not corrected or cancelled.) or `… پرداخت‌های این ماه …`
- Link `رفتن به «بستن ماه‌ها»` (Go to "Closing months")

The button for a new entry stays; it starts with today's date.

### Expense page and payment page, closed month

- `اصلاح` and `لغو هزینه` / `لغو پرداخت` are left out. In their place, an info message: `آذر ۱۴۰۵ بسته است. این هزینه اصلاح یا لغو نمی‌شود. برای تغییر، اول ماه را بازگشایی کنید.` (or `این پرداخت`), with the link `رفتن به «بستن ماه‌ها»`.
- Marking paid or unpaid stays, as today.
- **With a bill:** the whole `جایگزینی قبض` form is left out. In its place: `آذر ۱۴۰۵ بسته است؛ قبض جایگزین نمی‌شود.` (the bill is not replaced).
- **Without a bill:** the upload form stays. Its help ends with `آذر ۱۴۰۵ بسته است؛ پس از بارگذاری، قبض جایگزین نمی‌شود.` (after uploading, the bill cannot be replaced), so the manager checks the file first.
- A cancelled entry offers nothing today, so nothing changes and no message is added.
- `/correct` and `/cancel` of an entry in a closed month, opened by address, go to the entry page.

### Date fields

While a month is closed, the help says it beforehand. When none is closed, the help is as today.

| Field | Help |
|---|---|
| Expense and payment, new and correct | `سال/ماه/روز. ثبت‌ها تا پایان آذر ۱۴۰۵ بسته است؛ از ۱۴۰۵/۱۰/۰۱ بنویسید.` (Records are closed to the end of Azar; write a date from 1 Dey.) |
| Change tenant | `از این تاریخ، هزینه‌ها به نام نفر تازه است.` and the same second sentence |
| Change owner | `مانده مالک پیشین نزد او می‌ماند.` and the same second sentence |
| Add tenant | `روزی که واحد تحویل مستأجر شد.` and the same second sentence. The advice to write 1 Azar is left out, because it would be refused |
| Correct tenant, correct owner | the second sentence alone (no help today) |

### Unit page

- One info message above the owner card, whenever a month is closed: `ثبت‌ها تا پایان آذر ۱۴۰۵ بسته است. تغییر مالک یا مستأجر از ۱۴۰۵/۱۰/۰۱ به بعد ثبت می‌شود.` (Records are closed to the end of Azar. A change of owner or tenant is recorded from 1 Dey on.) Link as above.
- `اصلاح ثبت اشتباه` is left out of a card when the recorded change starts on a closed day. In its place: `ثبت فعلی در ماه بسته است و اصلاح نمی‌شود.` (The current record is in a closed month and is not corrected.) When the last tenant has left: `آخرین تغییر در ماه بسته است و اصلاح نمی‌شود.` (The last change …)
- All other buttons stay. The first owner counts as recorded on 1 Azar 1405.
- `/correct-tenant` and `/correct-owner` opened by address in that case go to the unit page.

On the board the owner's record is in Azar and the tenant's is from 3 Dey, so only the tenant can be corrected.

### Opening balances, once Azar is closed

Read only, no fields and no button:

- Info: `آذر ۱۴۰۵ بسته است و این مانده‌ها تغییر نمی‌کند. برای تغییر، اول ماه‌ها را تا آذر ۱۴۰۵ بازگشایی کنید.` (Closed, and these balances do not change. To change them, first reopen the months back to Azar.) Link as above.
- `مانده هر واحد در پایان آبان ۱۴۰۵، به نام کسی که آن روز حساب را داشته است.` (the existing sentence)
- A card with `موجودی اول صندوق`, and one card for each unit: `ماهانه · مریم فرضی (مالک)` and the balance with its word and colour.

If they were never saved before closing, the Settings row keeps `ثبت نشده` and adds ` · آذر ۱۴۰۵ بسته است`, and it no longer counts as an incomplete item.

## Refusals

Nothing is saved. The check is made again at saving, inside the same transaction.

| Id | What | Where it shows | Text |
|---|---|---|---|
| R1 | A typed date in a closed month: new expense or payment, moving an open entry, add or change tenant, change owner, correct tenant or owner | On the date field, with the page's usual summary (`ذخیره نشد. …` or `ادامه ممکن نیست. …`). Before the confirmation page, and again at saving | `آذر ۱۴۰۵ بسته است. تاریخ را ۱۴۰۵/۱۰/۰۱ یا پس از آن بنویسید، یا اول ماه را در «بستن ماه‌ها» بازگشایی کنید.` (is closed. Write 1 Dey or later, or first reopen the month in "Closing months".) |
| R2 | Correction of an entry whose month was closed meanwhile | Page message on the form | `اصلاح ذخیره نشد. این هزینه در آذر ۱۴۰۵ است و این ماه بسته است.` / `اول ماه را در «بستن ماه‌ها» بازگشایی کنید، سپس دوباره ذخیره کنید.` (Not saved. This expense is in Azar, which is closed. Reopen the month, then save again.) Payment: `این پرداخت` |
| R3 | Cancelling, closed meanwhile | Page message on the entry page | `هزینه لغو نشد. آذر ۱۴۰۵ بسته است.` / `برای لغو، اول ماه را بازگشایی کنید.` Payment: `پرداخت لغو نشد. …` |
| R4 | Replacing a bill, closed meanwhile (also when someone added the bill after the form was opened) | Page message on the expense page | `قبض جایگزین نشد. آذر ۱۴۰۵ بسته است و قبض قبلی تغییر نکرده است.` / `برای جایگزینی، اول ماه را بازگشایی کنید.` |
| R5 | Correcting a tenant or owner recorded on a closed day, closed meanwhile | Page message on the form, then the button `رفتن به «بستن ماه‌ها»` | `اصلاح ممکن نیست.` / `ثبت فعلی از ۱۴۰۵/۰۹/۱۵ است و آذر ۱۴۰۵ بسته است. اول ماه را بازگشایی کنید، سپس دوباره اصلاح کنید.` |
| R6 | Undoing it | The same place and button | `برگرداندن ممکن نیست.` and the same second paragraph, ending `سپس دوباره برگردانید.` |
| R7 | Opening balances, closed meanwhile | Page message on the form | `مانده‌ها ذخیره نشد. آذر ۱۴۰۵ بسته است.` / `اول ماه‌ها را تا آذر ۱۴۰۵ در «بستن ماه‌ها» بازگشایی کنید، سپس دوباره ذخیره کنید.` |

Rules:

- The month named is the month of the typed date or of the entry, not the last closed one. For a change of holder it is the earliest closed month that would change.
- "Reopen the month" is the same text for an old month. The months page says that later months come first.
- **Typed values stay** in R1, R2, R5 and R7. The form keeps its save button, so after reopening in another tab it can be sent again. A chosen file and a first password cannot be kept, as today; the file field says `فایل را دوباره انتخاب کنید.`
- **Order of checks on a form with a token:** first "already saved" (issue 49), then "already cancelled", then closed month, then the fields.
- A date before 1 Azar 1405, a future date and a date that cannot be read keep their own messages. A closed day comes before `تاریخ باید پس از … باشد`.
- A change of holder is judged by its effect: refused when any closed day gets another holder of either account.

**A form sent again after closing** (issue 49) still opens the saved entry with its warning, but the line that offers `اصلاح` and `لغو` would be wrong. In a closed month:

- E2 and P2 become `مشخصات زیر همان است که ذخیره شده. آذر ۱۴۰۵ بسته است؛ برای تغییر، اول ماه را بازگشایی کنید.` (payments: `که ثبت شده`).
- F, when the expense already has a bill, is only `فایل قبضی که این بار انتخاب کردید ذخیره نشد.`
- R-E and R-P, when the replacement is in a closed month, end after `«دیدن هزینه جایگزین» را بزنید.` (or `پرداخت`).

## States

| State | Where |
|---|---|
| Empty | Months: nothing to close yet. Check page: empty month, no unpaid expenses, no debts |
| Error | Months and check page not read; unit without owner; R1 to R7. On all other pages the closed months are read with the page, so its present failure message covers it |
| Loading | None, the server renders the page. Bill upload as today |
| Filled | Ready, several waiting, closed, reopened; every page with a closed month |

## Boards

| Boards | Sizes |
|---|---|
| `months`: `ready`; `closed, just saved` | 360 light and dark, 320 200% |
| `months`: `nothing to close yet`, `several waiting`, `reopened, just saved`, `two closed, old form sent`, `error` | 360 light |
| `close month`: `check` | 360 light and dark, 320 200% |
| `close month`: `empty month, opening balances missing`, `unit without owner`, `error` | 360 light |
| `reopen month`: `first month` | 360 light and dark |
| `reopen month`: `later month` | 360 light |
| `settings`: `month ready to close` | 360 light |
| `overview`: `month ready to close` | 360 light and dark |
| `expenses`: `closed month`; `detail, closed month, with bill` | 360 light and dark |
| `expenses`: `detail, closed month, without bill`, `detail, cancel refused`, `detail, replacing the bill refused`, `detail, form sent again after closing`, `form, date in a closed month`, `correct, month closed meanwhile` | 360 light |
| `payments`: `closed month`, `detail, closed month` | 360 light |
| `units`: `detail, closed month` | 360 light and dark |
| `units`: `change tenant, date in a closed month`, `correct tenant, month closed meanwhile` | 360 light |
| `opening balances`: `closed` | 360 light and dark |
| `opening balances`: `month closed meanwhile` | 360 light |

The form boards show only the fields that matter; the others are as today. The overview board leaves out the units. No board, because only the text differs: payment form and its refusals, add tenant, change owner, correct owner, refused undo, other lines of the Settings row.

Limits of the boards: Penpot draws the separator `٬` as a comma, and the file field with a solid edge; the app keeps `٬` and the dashed edge.

## Styles

Existing parts are used: `.alert`, `.list`, `.list-row` with `.action`, `.card.fund`, `.card.shares` for the debts, `.card .facts`, `.card.consequences`, `.field-help`, `.button`. The check page is inside `.overview`, so that its heading, sum and rows follow the large text rules. No new colours or sizes.

New rules, with existing values:

```css
/* A link on a line of its own in a message: the same as .alert.resent a. */
.alert.linked a { display: flex; align-items: center; min-height: var(--size-touch); text-decoration: underline; }

/* The reason in the place of a button. */
.card.party > .field-help { margin-top: var(--spacing-4); }
.card.bill > .field-help { margin-top: var(--spacing-1); }

/* The list on the page that confirms reopening. */
.card.consequences ul { margin: var(--spacing-2) 0 0; padding-inline-start: 1.25rem; }
```

## Accessibility

- **Keyboard:** only links, buttons and forms, in reading order. Without scripts everything works; closing and reopening are normal form posts.
- **Focus and announcement:** success messages have `role="status"`. The old form warning and R1 to R7 have `role="alert"`, `tabindex="-1"` and `autofocus`, like today's error messages. The info messages about a closed month have no role; they are plain text in the page.
- **Labels:** the date help and the error are tied to the field (`aria-describedby`), so a screen reader says the first open day before typing. The confirm buttons do not name the month; the page title, which gets the focus, does.
- **Not by colour:** open and closed are words. No icon is used.
- **Left-out buttons** are left out, not disabled, with the reason in the same place.
- **Contrast:** only existing pairs. The lowest is a link on the page, 4.88 light; secondary text on a card and on the page is above 4.5 in both themes.
- **Touch:** rows at least 56 px, buttons 48 px, links in messages 44 px.
- **Small screens:** one column at 360 px. At 320 px and 200% text no amount or word is split on the boards. In the months list `بازگشایی ‹` stays beside the text while the longest word (a date) fits, and otherwise moves under it.

## What to test

1. Closing: only the next month; not on the last day of the month, yes on the first day after it (Iran time); refused with a unit without an owner; an empty month and one with only cancelled entries.
2. All balances and the fund are the same before and after closing and reopening.
3. The debts: a payment dated after the month does not lower them; a former tenant and a person with both accounts appear; someone in credit does not.
4. Double click and resend of both forms: one history line. Back to an old close form after a reopening: nothing changes, and the warning shows.
5. R1 on every date field, by typing and by a form opened before closing; the last closed day is refused and the first open day is accepted. Typed values stay.
6. R2 to R7 with a form opened before closing, and with the address typed directly.
7. For every change of tenant or owner (new, corrected, undone): compare the holder of both accounts on each closed day before and after. If any differs, it must be refused, also at the confirmation step.
8. Everything in criterion 14 still works in a closed month, including a resend that answers "already saved" with the changed line.
9. A chain: close Azar, Dey and Bahman; reopen back to Azar; opening balances can be changed again; close all three. The history has every line.
10. A resident and a signed-out visitor cannot open the three pages.
11. 360 px at 100% and 320 px at 200%: no sideways scrolling, with `۳۳۳٬۳۳۳٬۳۳۳٬۳۳۳` in the check page. Light and dark, keyboard only, scripts off.

## Criteria that need attention

All can be designed as written. The user approved the design on 2026-12-31 with these points as they are: the warning of point 1 is now a criterion, and the change suggested in point 2 is not made.

1. **Addition: opening balances not recorded.** Closing Azar also freezes the opening balances. Without a warning, the manager could close Azar before entering them. The check page therefore warns. It does not prevent closing.
2. **Criterion 11 is awkward for a unit added later.** The first owner of any unit counts from 1 Azar 1405. If a unit is added in Khordad 1406 with the wrong owner, correcting that needs every month back to Azar reopened. Suggested change: the first owner of a unit may be corrected while the unit has no opening balance and no entry in a closed month. It changes no old balance. It is rare in a building of 12 units, so it can also wait.
3. **A new unit after Azar is closed starts with no opening balance.** To enter one, all months must be reopened. This follows from criterion 12.
4. **A late bill.** A bill for Azar that arrives after closing is either dated in an open month or needs a reopening. So the texts ask to record missing entries first, and nothing hurries the manager to close.
5. **Correcting something several months old takes many steps:** two pages for each month to reopen, and two to close again. This follows from criterion 15. The effort protects old balances; no shortcut is designed.
6. **Criterion 3, unpaid expenses.** The app does not keep the day a bill was paid, so the list shows what is unpaid now, not what was unpaid at the end of the month.
7. **Criterion 5, "a link to that unit".** The button opens the owner form of that unit, one tap less than the unit page.

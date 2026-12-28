# Opening balances and payment instructions (issue #11)

Penpot file: `version-1` (the connected file; it holds the pages the earlier notes call `New File 1`). Page: `issue-11`. Boards are named `manager / <area> / <state>`, 360 px wide, Persian, right to left. All names, card numbers and amounts are invented. "Today" is 6 Dey 1405. No dark boards are drawn; colours follow issues 22 and 29.

The approved boards on `issue-22` still apply where this page does not replace them. The page has no prototype links.

## Changes to the approved design

| Approved | Now |
|---|---|
| Opening balance cards do not say whose balance it is | Each account names the person it belongs to |
| Info box does not explain negative | It explains `بدهکار` and `بستانکار` |
| Payment text is a one-line field | Multi-line text area |
| No state for a unit without owner, or no units | Added |
| Settings index shows `⚠️` and four rows | Three rows (backup comes later), `ثبت نشده` in warning colour, no emoji |
| Change-of-tenant screens have no refusal for opening balances | Three refusals added |

## Who may open these screens

Only a manager. A signed-in resident gets the built not found page (403), for a sent form too. A visitor goes to sign in. Residents have no link.

## Settings index (`/manager/settings`)

Rows: `دسته‌های هزینه`, `مانده‌های اول دوره`, `روش پرداخت`. Each row is one link with `باز کردن ‹`. No backup row yet.

| Row | Detail when not done | Detail when done |
|---|---|---|
| مانده‌های اول دوره | `ثبت نشده` (warning colour) | `ثبت شده تا پایان آبان ۱۴۰۵` (after the first save, also if all are zero) |
| روش پرداخت | `ثبت نشده` (warning colour) | `کارت به نام <name>`, or `ثبت شده` without a card |

Info box above the rows: `دو مورد هنوز کامل نشده است.`, `یک مورد هنوز کامل نشده است.`, or none. Board: `filled, one item missing`. Load error: built.

## Opening balances

Header `مانده‌های اول دوره`, back to settings, no bottom navigation. In order:

1. Message of the last save, if any.
2. Info box, two paragraphs:
   - `مانده هر واحد در پایان آبان ۱۴۰۵، به نام کسی که آن روز حساب را داشته است.`
   - `«بدهکار» یعنی واحد بدهی دارد (مانده منفی). «بستانکار» یعنی واحد طلب دارد. مبلغ را بدون علامت منفی بنویسید.`
3. `موجودی اول صندوق (ریال)`, hint `پایان آبان ۱۴۰۵`. One amount, zero or more.
4. One card per unit, in unit-number order. Card heading `واحد ۳`. For each account (`ماهانه`, then `عمرانی`): a line `ماهانه · به نام <name> (<role>)`, then `ماهانه (ریال)` and a select `وضعیت` (`تسویه`, `بدهکار`, `بستانکار`).
5. Primary `ذخیره مانده‌ها`. One button saves everything.

### Whose balance it is

- The person who held that account on **1 Azar 1405** according to the records now, not necessarily the current holder.
- Role is `مالک` or `مستأجر`. Add `پیشین` when that person no longer holds it: `سارا آزمایشی (مستأجر پیشین)`.
- Monthly: the tenant only if the tenancy starts on 1 Azar; otherwise the owner of that day. Project: the owner of that day.
- If the person is corrected (`اصلاح ثبت اشتباه`), the balance moves to the right person.

### Values

- Empty or `۰` means zero, and nothing is attached to the person. This matters for the refusals below.
- Entering again replaces the value. Setting it to zero removes it. There is no separate delete.
- A unit added later appears with empty fields.
- Digits may be Persian, Arabic or Latin, with separators in groups of three.
- On load, stored values are filled in. Never entered: empty amount and `تسویه`.

### Errors

Summary `ذخیره نشد. موارد زیر را درست کنید.` (takes focus). Nothing is saved; typed values are kept.

| Case | Message and place |
|---|---|
| Decimal, letters, too large | `فقط ریال کامل و بدون علامت منفی بنویسید.` under the amount |
| Minus sign | `بدون علامت منفی.` under the amount |
| Amount above zero with `تسویه` | `برای این مبلغ، بدهکار یا بستانکار را انتخاب کنید.` under that account, status marked |
| `بدهکار` or `بستانکار` with no amount or zero | `مبلغ را بنویسید یا «تسویه» را انتخاب کنید.` |
| The holders changed since the page was opened | `اطلاعات واحدها عوض شده است. صفحه را دوباره باز کنید.` (not drawn) |

### States

| State | What shows | Board |
|---|---|---|
| Empty | Empty fields; a unit without owner shows `مالک ثبت نشده است. برای ثبت مانده، اول مالک را ثبت کنید.` and `ثبت مالک واحد ۵` instead of fields | `opening balances empty` |
| Filled and saved | `✓ مانده‌ها ذخیره شد.`, former holders named | `opening balances filled` |
| Error | As above | `opening balances error` |
| No units | `هنوز واحدی ثبت نشده است`, `مانده واحدها پس از ثبت واحد و مالک وارد می‌شود.`, `رفتن به واحدها`. The fund can still be saved | `opening balances no units` |
| Load error | `مانده‌ها دریافت نشد. دوباره تلاش کنید.`, `تلاش دوباره` | `opening balances error load` |

There is no loading state (server rendering).

## Payment instructions

Header `روش پرداخت`, back to settings. Fields: `توضیح برای ساکنان` (text area, about five lines, line breaks kept, at most 1000 characters), `شماره کارت` (left to right, hint `۱۶ رقم`), `به نام`, primary `ذخیره`. The stored values are filled in.

- All three are optional. Saving all three empty removes the instructions.
- The card number, when written, has 16 digits; spaces and hyphens are accepted. It is shown left to right in groups of four.
- With a card number, the name is required.

| State | What shows | Board |
|---|---|---|
| Empty | `تا ذخیره نشود، ساکنان روش پرداخت را نمی‌بینند.` | `payment instructions empty` |
| Filled and saved | `✓ روش پرداخت ذخیره شد.`, then `ساکنان همین متن، شماره کارت و نام را در صفحه خانه می‌بینند.` (the second box shows whenever something is stored) | `payment instructions filled` |
| Error | `ذخیره نشد. موارد زیر را درست کنید.`, `شماره کارت ۱۶ رقم است.`, `نام صاحب کارت را بنویسید.` | `payment instructions error` |
| Load error | General error page | None |

Showing the text to residents belongs to the resident home issue; it must keep the line breaks.

## Refusals on the change-of-tenant screens

A period with a non-zero opening balance is never removed, and keeps starting on 1 Azar 1405. `<name>` is the person the balance belongs to.

| Where | When | Message | Board |
|---|---|---|---|
| Add tenant, under `تاریخ تحویل` | Date is 1 Azar and the owner has a monthly balance | `مانده اول دوره حساب ماهانه به نام <name> ثبت شده است. تاریخ باید پس از ۱۴۰۵/۰۹/۰۱ باشد.` Below: `اگر مستأجر از آغاز ثبت‌ها در واحد بوده است: اول مانده ماهانه واحد ۳ را صفر کنید، مستأجر را ثبت کنید و سپس مانده را دوباره وارد کنید.` and `مانده‌های اول دوره` | `add tenant refused opening balance` |
| Correct tenant, under the date | New date is 1 Azar and would remove the owner's period that has the balance | `… تاریخ باید پس از ۱۴۰۵/۰۹/۰۱ باشد؛ یا اول آن مانده را صفر کنید.` | `correct tenant date refused opening balance` |
| Correct tenant, under the date | A tenant with a balance, from 1 Azar, moved to a later date | `مانده اول دوره حساب ماهانه به نام <name> ثبت شده است. اول آن را صفر کنید، سپس تاریخ را عوض کنید.` | Not drawn, same layout |
| Undo last change, at the top | The tenant to be removed has a balance | `برگرداندن ممکن نیست.` and `مانده اول دوره حساب ماهانه واحد ۳ به نام <name> ثبت شده است. اول آن مانده را صفر کنید، سپس دوباره برگردانید.`, `مانده‌های اول دوره` | `undo refused opening balance` |

The check is made before the confirm page and again on save. The undo refusal replaces the confirm page. Change of tenant and change of owner already require a date after the holder's first day, so they cannot remove such a period. A tenant added from a later date is allowed: the balance stays with the earlier holder.

## User flow

- Balances: `تنظیمات`, `مانده‌های اول دوره`, type the fund and each unit, `ذخیره مانده‌ها`, same page with success.
- Instructions: `تنظیمات`, `روش پرداخت`, type, `ذخیره`, same page with success.
- Refused change: change-of-tenant screen, message, `مانده‌های اول دوره`, set to zero, save, back to the unit, repeat, enter the balance again.

A save redirects, so a reload does not send it twice.

## Accessibility

- **Keyboard:** native inputs, selects, text area and buttons in reading order. Enter in an input saves; in the text area it adds a line. Focus ring as approved.
- **Labels:** each unit card is a `fieldset` with legend `واحد ۳`; each account inside is a group whose name is the `به نام` line, so `وضعیت` is not ambiguous. Hints and errors are tied with `aria-describedby`; wrong fields have `aria-invalid`. The error summary takes focus and links to the first wrong field; success uses `role="status"`.
- **Direction:** amounts and the card number are typed left to right; names are in `<bdi>`. The card field has `inputmode="numeric"`, amounts too.
- **Contrast:** approved pairs only.
- **Meaning without colour:** `بدهکار`, `بستانکار`, `ثبت نشده` and all errors are words.
- **Small screens:** one column at 360 px; amount and status share a row and stack below 320 px. Controls are at least 44 px high. With 12 units the page is long; the save button is at the end.

## Criteria that cannot be taken literally

- **"(+/-)" and "negative means the unit owes":** the approved design has no minus sign (user's decision). The sign is the `بدهکار / بستانکار` choice, and the screen says that `بدهکار` is the negative balance.
- **"A first tenant must not be addable once entries reference the owner's monthly holding":** since issue 9 a tenant has a handover date. A tenant from a later date leaves the balance with the owner and removes nothing. So only the date that would remove the owner's period (1 Azar) is refused. Refusing every tenant would block real tenants who arrive later.

## Decisions to check

1. The sign is chosen with `بدهکار / بستانکار`, not typed.
2. Balances belong to the holder of 1 Azar 1405, who may be a former tenant or owner.
3. Only the date that would remove the owner's period is refused; to record a tenant from the start, set the balance to zero, add, and enter it again.
4. New: a tenant with an opening balance cannot have their start date moved later. Issue 9 said balances do not move on a date correction; without this, someone who arrived later would keep an end-of-Aban balance.
5. A unit without owner has no balance fields until the owner is recorded.
6. The fund opening balance cannot be negative.
7. Payment instructions: all fields optional, name required with a card, 1000 characters.

## Not in this issue

Balance rows on the unit page, former holders and the handover forms were left out by issue 9 "while there are no balances". No criterion of this issue asks for them; the coordinator should name the issue that adds them.

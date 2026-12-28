# Payments (issue #15)

Penpot file: the connected file (`version-1`). Page: `issue-15`. Boards are named `manager / <area> / <state>`, 360 px wide, Persian, right to left. All names, phone numbers and amounts are invented. "Today" is 6 Dey 1405. No dark boards are drawn; colours follow issues 22 and 29.

The approved `issue-22` boards still apply where this page does not replace them: payments list (`filled`, `filled after save`, `empty`, `error`), and `correct form filled` for layout. The page has no prototype links. Separators are `٬`.

The Penpot export draws some Persian full stops and arrows on the wrong side. The written texts in these notes are correct.

## Changes to the approved design

| Approved | Now |
|---|---|
| Form order: unit, account, payer, amount, date | Unit, account, **date**, payer, amount: the payer depends on the date |
| Payer list refreshes by itself | Also a button `نمایش پرداخت‌کننده` for use without script |
| No state for a unit without owner | Added |
| Detail has no payer role or description | Both shown |
| No replacement or cancelled-by-correction view | Added, as issue 13 does for expenses |
| No refusals on the change-of-holder screens | Added for payments |

Balances on the unit page and change-of-holder screens are drawn on `issue-22`; issue 9 left them out. They are built now (approved addition), and these boards show them with the current buttons.

## Who may open these screens

Only a manager. A resident gets the built not found page, for a sent form too. A visitor goes to sign in. No screen or address deletes a payment.

## Payments list

As approved, at `/manager/payments`. Title of a row: `واحد ۲ · مینا فرضی` (the person the payment counts for). Tag `ثبت‌شده ‹` or `✕ لغوشده`. Month total leaves out cancelled payments. Success after `ذخیره`: `✓ پرداخت ۱٬۵۰۰٬۰۰۰ ریال برای واحد ۱۰، امید آزمایشی، ثبت شد.`

## Payment form

Title `پرداخت تازه`, back to the list, no bottom navigation. In order: `واحد`, `حساب` (ماهانه, عمرانی), `تاریخ` (today), `نمایش پرداخت‌کننده`, `پرداخت‌کننده`, `مبلغ (ریال)`, `توضیح (اختیاری)`, `ذخیره`, `ذخیره و ثبت بعدی`.

### Who the payment counts for

- The default is the person who holds that account **on the payment date**, shown as `سارا آزمایشی (مستأجر)`, with `مانده ماهانه او: …` and the hint `کسی که در تاریخ پرداخت این حساب را دارد. برای بدهی قدیمی، نفر پیشین را انتخاب کنید.`
- The list also has everyone who held that unit's account before that date: `(مستأجر پیشین)`, `(مالک پیشین)`. People who came after the date are not listed.
- Choosing a former holder shows `در این تاریخ حساب ماهانه به نام بابک نمونه‌ای است. این پرداخت به حساب نیما فرضی می‌رود.`
- A change of unit, account or date reloads the list and returns to the default. With script this is automatic and the button is hidden.
- Nothing is saved for a person the manager has not seen. If the payer on screen does not fit the unit, account and date sent, the form comes back with the right one and `پرداخت‌کننده را بررسی کنید و دوباره ذخیره کنید.`

| State | What shows | Board |
|---|---|---|
| Empty | Payer: `اول واحد را انتخاب کنید` | `form empty` |
| Filled | Payer and balance | `form payer shown` |
| Former holder | Warning | `form former holder` |
| Unit without owner | `مالک واحد ۵ ثبت نشده است. برای ثبت پرداخت، اول مالک را ثبت کنید.`, `ثبت مالک واحد ۵` | `form unit without owner` |
| Error | See below | `form error` |
| Saved and next | Success; unit, payer and amount cleared, date and account kept | `form saved, next` |
| No units | As a unit cannot be chosen: `هنوز واحدی ثبت نشده است.` and a link to units | Not drawn |

The `form unit without owner` board still shows both save buttons; when built they are disabled.

### Errors

Summary `ذخیره نشد. موارد زیر را درست کنید.`; typed values are kept.

| Field | Message |
|---|---|
| واحد | `واحد را انتخاب کنید.` |
| مبلغ, empty or unreadable | `مبلغ را به ریال وارد کنید.` |
| مبلغ, zero or minus | `مبلغ باید بیشتر از صفر باشد.` |
| مبلغ, too large | `مبلغ خیلی بزرگ است.` |
| تاریخ, unreadable | `تاریخ را به شکل ۱۴۰۵/۱۰/۰۶ بنویسید.` |
| تاریخ, before 1 Azar | `تاریخ پیش از ۱ آذر ۱۴۰۵ پذیرفته نمی‌شود.` |
| تاریخ, after today | `تاریخ آینده پذیرفته نمی‌شود.` |
| توضیح, too long | The same limit and message as for expenses |

Reload or a second click records nothing twice: a save redirects, and a form sent again is ignored.

## Payment page

Title `جزئیات پرداخت`. Facts: heading `واحد ۲ · مینا فرضی (مستأجر)`, `مبلغ`, `تاریخ`, `حساب`, `توضیح` (only when written), `وضعیت`.

| State | Extra | Board |
|---|---|---|
| Filled | `اصلاح`, `لغو پرداخت` | `detail filled` |
| Replacement | `✓ اصلاح ثبت شد. پرداخت قبلی لغو شد.` (once), `این پرداخت جایگزین یک پرداخت لغوشده است.`, `دیدن پرداخت قبلی` | `detail replacement` |
| Cancelled by correction | `این پرداخت اصلاح و لغو شده است و در مانده‌ها حساب نمی‌شود.`, `تاریخ لغو`, `دیدن پرداخت جایگزین`. No actions | `detail cancelled by correction` |
| Cancelled | Approved `detail cancelled`, plus `تاریخ لغو`; after cancelling `✓ پرداخت لغو شد.` | Not redrawn |
| Unknown address | Not found page | None |

## Cancel

`لغو پرداخت`: `این پرداخت لغو شود؟ مانده واحد دوباره حساب می‌شود و مبلغ آن از صندوق کم می‌شود.`, `ردیف حذف نمی‌شود و برای شما دیده می‌شود. لغو برگشت‌پذیر نیست.`, facts, `بله، لغو شود`, `انصراف`. Board: `cancel confirm`. Sending it twice changes nothing.

## Correct

`اصلاح پرداخت`: the form filled with the entry, the box `با ذخیره، پرداخت قبلی لغو و پرداخت تازه به جای آن ثبت می‌شود.`, `ذخیره اصلاح`, `انصراف`. The recorded payer stays selected until unit, account or date change. Saving with nothing changed: `چیزی تغییر نکرده است.` Board: `correct form nothing changed`.

## Balances on the unit page

Manager only. One row per account the person holds: `مانده ماهانه`, `مانده عمرانی`, each a number and `بدهکار` / `بستانکار` / `تسویه`. The balance is the holder's own: opening balance + payments − shares.

| Person | Rows |
|---|---|
| Owner of a rented unit | `مانده عمرانی`; `مانده ماهانه قبلی` only while it is not zero (Q4) |
| Owner of an owner-occupied or empty unit | Both |
| Tenant | `مانده ماهانه` |
| Former holder | One `پیشین‌ها` row per account: name, `مستأجر تا <date>` (`· ماهانه` or `· عمرانی` when needed), amount, status |

Boards: `unit detail rented with balances`, `unit detail owner resident with balances`. They leave out the weight and unit number block at the top; it does not change. Payment buttons are not added to this page.

## Balances on the change-of-holder screens

- **Change tenant form:** current tenant's name and `مانده ماهانه`. Board: `change tenant with balance`.
- **Change tenant confirm:** card `مانده ماهانه پس از ثبت` with both people, after any shares move (issue 12). First line `بدهی سارا آزمایشی نزد خودش می‌ماند.`; with credit `بستانکاری …`; settled, the line is left out. The line `مستأجر تازه با مانده صفر شروع می‌کند.` is replaced by the card. Board: `change tenant confirm with balance`.
- **No new tenant:** the same card, with the owner as the second person (not drawn).
- **Change owner form:** `مانده عمرانی`, and `مانده ماهانه` too when the owner holds it. Board: `change owner with balances`. Its confirm page uses the same card (not drawn).
- **Add tenant confirm:** the same card for the owner and the new tenant, and `بدهی قبلی نزد رضا نمونه می‌ماند.` when not zero. Board: `add tenant confirm with owner balance`.

## Refusals on the change-of-holder screens

Issue 9 rule: a period with a payment is never removed.

| Where | Message | Board |
|---|---|---|
| Undo last change | `برگرداندن ممکن نیست.` `برای حساب ماهانه واحد ۳ به نام ترانه مثالی پرداخت ثبت شده است. اول آن پرداخت را لغو کنید، سپس دوباره برگردانید.` and `دیدن پرداخت <date>` | `undo refused payment` |
| Add or correct tenant date | `<name> برای حساب ماهانه پرداخت ثبت‌شده دارد و با این تاریخ دوره‌ای برایش نمی‌ماند. تاریخ باید پس از <date> باشد، یا اول آن پرداخت را لغو کنید.` and the link | `correct date refused payment` |

The same applies to owner correction and undo, for either account. With several payments the link goes to the newest. A date change that keeps the period is allowed; payments do not move (issue 9). Cancelled payments do not block. They stay in the list, under the same person's name.

## Added wording (found during development)

Approved by the user (recorded on issue #15). Where this section differs from the two sections above, this one applies. New boards are in a fourth row of page `issue-15`, names start with `manager / units /`.

### Refused date: moved later

The refusal has two forms. The first sentence and the link to the newest payment are the same in both.

`<name> برای حساب ماهانه پرداخت ثبت‌شده دارد و با این تاریخ دوره‌ای برایش نمی‌ماند.` followed by:

| Entered date | Second sentence | Board |
|---|---|---|
| On or before the first day of the period | `تاریخ باید پس از <first day of the period> باشد، یا اول آن پرداخت را لغو کنید.` (as approved) | `correct date refused payment` |
| After it, so the whole period falls before the date | `تاریخ باید پیش از <end of the period> باشد، یا اول آن پرداخت را لغو کنید.` | `correct owner date refused payment` |

- `<end of the period>` is the day the next holder starts (the period's "until" date), not its last day.
- It applies wherever a later date removes a period with a payment: correcting the owner's date, and correcting a tenant's move-out date.
- The message sits under the date field with the error summary above, as in the approved refusal. The account name follows the blocked account (`ماهانه` or `عمرانی`).

### Balance lines on the confirm pages

The built wording is kept.

| Page | Line | When |
|---|---|---|
| Change tenant, change owner | `بدهی <old holder> نزد خودش می‌ماند.` | The old holder owes in an account that changes hands |
| Change tenant, change owner | `بستانکاری <old holder> نزد خودش می‌ماند.` | The old holder has credit in one |
| Add tenant | `بدهی قبلی نزد <owner> می‌ماند.` or `بستانکاری قبلی نزد <owner> می‌ماند.` | The owner's monthly balance after saving is not zero |
| All of these | Card title `مانده ماهانه پس از ثبت` or `مانده عمرانی پس از ثبت` | One card per account that changes hands |

- On a change of owner both lines can show (debt in one account, credit in the other). The cards say which.
- A settled balance has no line. It still shows in the card as `۰ تسویه`.
- The cards show names only, without `(مالک)`.
- Boards: `change owner confirm with balances`, `add tenant confirm with owner credit`. On change pages the list comes before the cards, as built.

### No new tenant confirm

The removed line `... از صفر شروع می‌شود` stays removed. In its place, after the debt and credit lines:

`حساب ماهانه واحد <n> از این تاریخ به نام <owner> (مالک) است.`

It matches the add-tenant line, names the owner (the facts above only say `مستأجر تازه: ندارد`) and says nothing about the starting balance. Board: `no new tenant confirm`.

### States and accessibility

No new empty or loading state. The refusal is the error state; the confirm lines are filled states. Keyboard use, labels, `aria-describedby`, contrast and 360 px layout are as above. Debt and credit are said in words, not by colour alone.

## User flow

- Record: `پرداخت‌ها`, `ثبت پرداخت تازه`, unit, account, date, check the payer, amount, `ذخیره`.
- Old debt: same, then choose the former holder.
- Correct: list, row, `اصلاح`, change, `ذخیره اصلاح`, new payment's page.
- Cancel: list, row, `لغو پرداخت`, `بله، لغو شود`.

## Accessibility

- **Keyboard:** native selects, inputs, radio buttons, links and buttons in reading order. Enter saves (`ذخیره`), not the payer button. Focus ring as approved.
- **Labels:** visible labels; hints, payer balance and errors tied with `aria-describedby`; wrong fields have `aria-invalid`; `حساب` is a radio group with a legend. Error summary takes focus; success uses `role="status"`; the former-holder warning is announced when the payer changes.
- **Meaning without colour:** every balance and status has a word.
- **Contrast:** approved pairs only.
- **Direction:** amounts and dates left to right; names in `<bdi>`.
- **Small screens:** one column at 360 px, down to 320 px; rows wrap. Controls at least 44 px.

## States

Empty, filled and error as above. Loading: none (server rendering). Load failure: approved `payments / error`.

## Criterion that needs a reading

"The payment counts for the holder of that account on the payment date" and "a payment for an ended tenancy can be recorded" (Q6) cannot both hold strictly: a former tenant who pays later pays on a date when someone else holds the account. Designed as: the holder on the date by default, and the manager may choose a former holder, with a warning.

## Decisions to check

1. The reading above.
2. Date comes before payer; a button shows the payer when there is no script.
3. Future payment dates are refused. The criteria do not say this.
4. A payment blocks removing that person's period; a cancelled one does not.
5. The confirm pages show balances as they will be after saving.
6. A unit without owner cannot receive payments.

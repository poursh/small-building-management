# New changes were not applied (issue #49)

Penpot file: the connected file (`version-1`). Page: `issue-49`. Boards are named `manager / <area> / detail not applied ...`, 360 px wide, Persian, right to left. All names, amounts and dates are invented. No other page was changed. The page has no prototype links.

The Penpot export draws some Persian full stops and arrows on the wrong side. The written texts in these notes are correct.

The designs for issues 13, 14, 15, 22 and 29 still apply. This page adds one message to two screens that exist: the expense page and the payment page. There is no new screen, field or button.

## The problem

A form that saves once by its hidden token can be sent a second time with other values, for example after Back during a bill upload. The app keeps the first entry, drops the new values and says it was saved.

## Which forms

| Form | Address | Saved entry shown on |
|---|---|---|
| New expense (`ذخیره` and `ذخیره و ثبت بعدی`) | `/manager/expenses/new` | that expense's page |
| Correct expense | `/manager/expenses/{id}/correct` | the replacement expense's page |
| New payment (`ذخیره` and `ذخیره و ثبت بعدی`) | `/manager/payments/new` | that payment's page |
| Correct payment | `/manager/payments/{id}/correct` | the replacement payment's page |

These are the only four forms with a token in the code read (the main branch and the issue 15 branch). A later form that saves once by a token follows the same rule. The payment forms come with issue 15, so that must be merged first.

## Behaviour

| Second send with a saved token | Result |
|---|---|
| Same values | As now: the usual success message and destination |
| Any value differs | Nothing is saved or changed. The saved entry's page opens with the warning below. No success message |

- **Saved entry's page, also after `ذخیره و ثبت بعدی`.** The manager does not go on to a fresh form; the warning has a link to one.
- **Compared with what the first send saved.** Marking the expense paid, replacing its bill or cancelling it afterwards must not turn an identical second send into "different".
- **Values are compared as read, not as typed.** Persian or Latin digits, thousands separators and outer spaces do not make a difference.
- **Which button was pressed is not a value.**
- **Fields compared, expense:** category, account, split (all units or which unit), amount, date, description, paid, bill file.
- **Fields compared, payment:** unit, account, date, payer, amount, description.
- **Invalid values are different values.** A second send with, say, an empty amount gets this warning, not field errors.
- **Bill file.** Compared by content, not by name. Another file is a change. A file where there was none, or none where there was one, is a change. A file that would be refused (too large, wrong type, empty, or a request too large for the server) is a change, and only this warning is shown. The refused or unused file is not kept.
- **Exception, over 100 MB** (approved 2026-12-29). A request over the server's 100 MB limit (issue 14) is cut off before the form is read. The manager sees the browser's own error page or a blank page, not this warning. Nothing is saved or changed.
- **No second entry** in any case, and no second cancellation by a correction.
- **Scripts on and off** behave the same. The check is on the server, and the result is a new address, so a reload does not send the form again.
- What was typed in the second send is not kept.

## The warning

The existing warning alert (`alert / warning`, amber with an edge), at the top of the page under the header, in place of any success message. The first paragraph is bold. The paragraphs depend on the case:

| Case | Paragraphs, in order |
|---|---|
| New expense | E1, E2, E3 with link |
| New expense, the second send had a different file | E1, F, E2, E3 with link |
| Correct expense | C1, E2 (plus F after C1 if the file differed) |
| Saved expense corrected since | E1 or C1, R-E, then E3 with link (new form only) |
| Saved expense cancelled since (not corrected) | E1 or C1, then E3 with link (new form only) |
| New payment | P1, P2, P3 with link |
| Correct payment | C1, P2 |
| Saved payment corrected since | P1 or C1, R-P, then P3 with link (new form only) |
| Saved payment cancelled since (not corrected) | P1 or C1, then P3 with link (new form only) |

F is left out when the saved expense is cancelled or corrected, because no bill can be put on it then.

| Id | Persian | English |
|---|---|---|
| E1 | `این هزینه پیش‌تر ذخیره شده است. تغییرات تازه اعمال نشد.` | This expense was already saved. The new changes were not applied. |
| E2 | `مشخصات زیر همان است که ذخیره شده. برای تغییر آن «اصلاح» و برای لغو آن «لغو هزینه» را بزنید.` | The details below are what was saved. To change it press "Correct", to cancel it press "Cancel expense". |
| F | `فایل قبضی که این بار انتخاب کردید ذخیره نشد. برای گذاشتن آن، از بخش «قبض» در پایین استفاده کنید.` | The bill file you chose this time was not saved. To put it on, use the "Bill" section below. |
| E3 | `اگر هزینه دیگری را وارد می‌کردید، آن ثبت نشده است.` | If you were entering a different expense, it has not been recorded. |
| E3 link | `ثبت هزینه تازه` (existing) | Record a new expense |
| C1 | `این اصلاح پیش‌تر ثبت شده است. تغییرات تازه اعمال نشد.` | This correction was already recorded. The new changes were not applied. |
| R-E | `این هزینه بعداً اصلاح شده است. برای تغییر، «دیدن هزینه جایگزین» را بزنید و همان را اصلاح کنید.` | This expense was corrected afterwards. To change it, press "See the replacement expense" and correct that one. |
| P1 | `این پرداخت پیش‌تر ثبت شده است. تغییرات تازه اعمال نشد.` | This payment was already recorded. The new changes were not applied. |
| P2 | `مشخصات زیر همان است که ثبت شده. برای تغییر آن «اصلاح» و برای لغو آن «لغو پرداخت» را بزنید.` | The details below are what was recorded. To change it press "Correct", to cancel it press "Cancel payment". |
| P3 | `اگر پرداخت دیگری را وارد می‌کردید، آن ثبت نشده است.` | If you were entering a different payment, it has not been recorded. |
| P3 link | `ثبت پرداخت تازه` (existing) | Record a new payment |
| R-P | `این پرداخت بعداً اصلاح شده است. برای تغییر، «دیدن پرداخت جایگزین» را بزنید و همان را اصلاح کنید.` | This payment was corrected afterwards. To change it, press "See the replacement payment" and correct that one. |

Expenses say `ذخیره` (saved) and payments say `ثبت` (recorded), as their success messages do today.

## Screens

Below the warning each page is exactly as it is today for that entry.

- **Expense page:** title `جزئیات هزینه`, back to the month of the saved expense; cancelled or replacement notices; facts card; `قبض` card; `ثبت به‌عنوان پرداخت‌شده`; `اصلاح` and `لغو هزینه`; `سهم واحدها`.
- **Payment page:** title `جزئیات پرداخت`, back to the month of the saved payment; notices; facts card; `اصلاح` and `لغو پرداخت`.

| Board | What it shows |
|---|---|
| `manager / expenses / detail not applied` | New expense sent again; no bill |
| `manager / expenses / detail not applied new bill file` | The second send had another file; the saved bill is shown |
| `manager / expenses / detail not applied correction` | Correction sent again, on the replacement |
| `manager / expenses / detail not applied corrected since` | Saved entry since corrected: only the way to the replacement |
| `manager / expenses / detail not applied cancelled since` | Saved entry since cancelled: no actions |
| `manager / payments / detail not applied` | New payment sent again |
| `manager / payments / detail not applied correction` | Payment correction sent again |
| `manager / payments / detail not applied corrected since` | Saved payment since corrected |
| `manager / payments / detail not applied cancelled since` | Saved payment since cancelled |
| `manager / expenses / detail not applied new bill file / dark` | Dark |
| `manager / payments / detail not applied / dark` | Dark |

## User flow

1. The manager sends a form. The entry is saved, but they do not see the answer, or they go Back.
2. They change something on the old form and send it again.
3. The saved entry's page opens with the warning.
4. Then one of:
   - It is right: `بازگشت`.
   - It needs a change: `اصلاح`, fill, `ذخیره اصلاح`.
   - It should not count: `لغو هزینه` or `لغو پرداخت`, then confirm.
   - Only the bill is wrong: in `قبض`, choose the file, then `جایگزین کردن قبض` or `بارگذاری قبض`.
   - It was another entry: the link in the warning, then type it again.

## States

| State | Here |
|---|---|
| Filled | The boards above |
| Empty | Does not apply: there is always a saved entry |
| Loading | While sending, as today (bill upload progress on expense forms) |
| Error | The saved entry cannot be read: today's load failure page. A failed save on the first send is unchanged |

## Accessibility

- **Announcement and focus:** the warning has `role="alert"`, `tabindex="-1"` and `autofocus`, like the error summaries, so it is read first. It stays until the manager leaves the page.
- **Keyboard:** the link in the warning is a normal link, first in Tab order after `بازگشت` and the warning, with the focus ring. All other controls are as today.
- **Labels:** button names quoted in the text match the buttons exactly.
- **Meaning without colour:** the warning is full sentences.
- **Contrast:** approved pair warn on warn-soft, 6.28:1 light and 8.41:1 dark (issue 29). The link takes the text colour and is underlined.
- **Small screens:** one column at 360 px and down to 320 px; the text wraps and the page scrolls. The link has its own line, at least 44 px high.

## Note for development

The message must reach the saved entry's page through its address (as `?done=` does today), including whether a different file was chosen. It should show only what the stored entry bears out (cancelled, replaced). How the first send's values are remembered for the comparison is the developer's choice; the rules under Behaviour are what must hold.

## Criteria

All can be designed as written. "No second entry" and "scripts off" are behaviour, with nothing extra to draw.

## Not covered

A payment correction form with a different, unsaved token, sent after the payment was already cancelled, opens the payment page without any message, so those values are also dropped silently. The expense form says `این هزینه پیش‌تر لغو شده است.` in that case. It is outside this issue (no saved token).

## Decisions to check

1. The wording, especially E1, P1, C1 and the "different entry" lines E3 and P3.
2. After `ذخیره و ثبت بعدی`, a changed second send opens the saved entry, not the next form.
3. The second send's typed values are lost; the manager types them again.
4. Removing the chosen file on the second send counts as a change.
5. An extra line F says the newly chosen bill file was not saved.

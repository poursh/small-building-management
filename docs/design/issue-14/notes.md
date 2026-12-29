# Bill images (issue #14)

Penpot file: the connected file (`version-1`). Page: `issue-14`. Boards are named `manager / <area> / <state>`, 360 px wide, Persian, right to left. All names, amounts and files are invented. "Today" is 6 Dey 1405. No dark boards are drawn; colours follow issues 22 and 29.

The approved boards on `issue-22` still apply where this page does not replace them. The expense form, detail, correct and cancel screens of issues 12 and 13 were drawn without the bill; this page adds it back to their layout. The page has no prototype links.

The Penpot export draws some Persian full stops and arrows on the wrong side. The written texts in these notes are correct.

## Changes to the approved design

| Approved (`issue-22`) | Now |
|---|---|
| Bill upload sits in the issue 22 expense form and detail | Added to the layouts of issues 12 and 13 |
| Only a too large file has a message | A wrong type, and a different file renamed, have one too |
| Nothing says who can see a bill | One line on the expense page says who |
| Correct form says nothing about the bill | The current bill carries over unless a new file is chosen |
| No manager view of a bill is drawn | The bill page, with back to the expense |
| Cancelled expense has no bill | The bill can still be opened, not changed |

## Who can do what

| Action | Visitor | Resident | Manager |
|---|---|---|---|
| Upload or replace | No (sign in) | No (not found page) | Yes, not on a cancelled expense |
| Download, shared expense | No (sign in) | Yes, any signed-in resident | Yes |
| Download, one-unit expense | No | Only that unit's residents, within their own tenancy (Q7). Others get not found | Yes |
| Download, cancelled expense | No | Not found | Yes |

- Every refusal for a signed-in person is the approved not found page. It does not say whether the file exists.
- The address holds no file name or stored name. Access is checked on every request. The answer is not kept in shared caches.
- Who counts as a resident of a unit uses the shared check of issue 16.

## Screens

### Expense form (new)

As issue 12, plus `فایل قبض (اختیاری)` after the paid checkbox, hint `JPG، PNG یا PDF، حداکثر ۵ مگابایت.` A chosen file shows its name, left to right, with `تغییر`. Both save buttons keep their behaviour.

### Expense page

A `قبض` card between the facts and the action buttons.

| State | Card content | Board |
|---|---|---|
| Empty | `قبضی بارگذاری نشده است.`, `فایل قبض` / `انتخاب فایل`, hint with `همه ساکنان آن را می‌بینند.` (one unit: `فقط مدیر و ساکنان واحد ۷ آن را می‌بینند.`), `بارگذاری قبض` | `detail no bill` |
| Filled | Who can see it, `دیدن قبض`, `جایگزینی قبض` / `انتخاب فایل جدید`, hint `… قبض قبلی پاک می‌شود.`, `جایگزین کردن قبض`. After upload: `✓ قبض بارگذاری شد.` at the top | `detail with bill success` |
| Error | `قبض بارگذاری نشد.` at the top, message under the file field, `قبض قبلی تغییر نکرده است.` (without a bill, that line is left out) | `detail upload refused` |
| Cancelled | `فقط مدیر آن را می‌بیند.` and `دیدن قبض` only. A cancelled expense without a bill has no card | `detail cancelled with bill` |

The other parts of the page are as issue 13.

### Correct form

As issue 13, plus the file field with `اگر فایلی انتخاب نکنید، قبض فعلی برای هزینه تازه می‌ماند.` and `دیدن قبض فعلی`. The cancelled expense keeps its bill for the manager. Without a current bill the field is as on the new form. Changing from one unit to all units makes the carried bill visible to everyone. Board: `correct form with bill`.

### Bill page (manager)

Title `قبض آب`, back to the expense. Amount and date. An image shows the picture (alt `تصویر قبض آب، ۱۴۰۵/۱۰/۰۴`, fitted to the width) and `دانلود فایل`. A PDF shows `این قبض PDF است. برای دیدن، دانلودش کنید.` and the button. Boards: `manager / bill / image`, `pdf`, `error`.

Error: `فایل قبض باز نشد.`, `قبض در دسترس نیست`, `قبض را از صفحه هزینه دوباره بارگذاری کنید.`, `بازگشت به هزینه`.

The resident bill page is already approved (`resident / bill / filled`, `error`). This issue provides the download address it uses. The link to it from the Building screen belongs to that screen's issue.

## Messages

| Case | Message | Board |
|---|---|---|
| Over 5 MB | `حجم فایل بیش از ۵ مگابایت است. فایل کوچک‌تر انتخاب کنید.` | `form error bill too large` |
| Other type, or content that is not what the name says | `این فایل JPG، PNG یا PDF نیست. فایل دیگری انتخاب کنید.` | `detail upload refused` |
| Empty file | `این فایل خالی است. فایل دیگری انتخاب کنید.` | Not drawn |
| Nothing chosen on the expense page | `یک فایل انتخاب کنید.` | Not drawn |
| Disk write failed | `فایل ذخیره نشد. دوباره تلاش کنید.` | Not drawn |

- On the forms, a refused file means the expense is **not** saved. Summary `هزینه ذخیره نشد. موارد زیر را درست کنید.` Typed values are kept.
- The browser cannot keep a chosen file. After any error on a form where a file was chosen, the field says `فایل را دوباره انتخاب کنید.`
- A request too large for the server must show the same 5 MB message, not a raw server error. 5 MB means 5,242,880 bytes; exactly that size is accepted.

## Loading

Approved `form loading upload`: progress bar, `در حال بارگذاری قبض…`, `صفحه را نبندید.`, disabled button. It needs a small script; without it the browser's own progress shows. The same is used on the expense page.

## User flow

- With a new expense: `ثبت هزینه تازه`, fill, choose a file, `ذخیره`.
- Later: expense page, `انتخاب فایل`, `بارگذاری قبض`, same page with success.
- Replace: expense page, `انتخاب فایل جدید`, `جایگزین کردن قبض`.
- Open: expense page, `دیدن قبض`, bill page, `دانلود فایل`.

A save redirects, so a reload does not upload twice.

## Accessibility

- **Keyboard:** native file input, links and buttons in reading order. The styled file field is the input's label and shows the focus ring. Enter on a button uploads.
- **Labels:** the input is labelled `فایل قبض`; type and size hint and the error are tied with `aria-describedby`; wrong field has `aria-invalid`. Error summary takes focus; success uses `role="status"`; progress text is announced.
- **Direction:** file names are isolated left to right.
- **Meaning without colour:** all errors are sentences.
- **Contrast:** approved pairs only.
- **Small screens:** one column at 360 px, down to 320 px; long file names wrap; the image never exceeds the width and can be zoomed. Controls are at least 44 px high.

## States

Empty, filled, error, cancelled: see the expense page table. Loading: upload only. Page load failure: the general error page.

## Criteria

All can be designed as written. "Survive container recreation", the generated names and the folder are not visible on screen.

## Decisions to check

1. A wrong bill can be replaced but not removed.
2. Replacing deletes the old file.
3. Correcting an expense keeps the bill on the new entry unless another file is chosen.
4. No uploading or replacing on a cancelled expense.
5. A refused file on the form stops the whole expense from being saved.
6. A line on the expense page says who can see the bill.

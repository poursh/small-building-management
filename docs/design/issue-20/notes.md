# Backup download (issue #20)

Penpot file: the connected file (the one that holds `issue-22`). Page: `issue-20`, one board, 360 px, Persian, right to left. No dark board; colours follow issues 22 and 29.

The approved boards on `issue-22` cover the screen: `manager / settings / filled` (the fourth row), `backup empty`, `backup loading`, `backup filled`, `backup error`. Only one state is added, so that the prepared file can be removed from the server. **Approved by the user**, with the designs of #14 to #20.

Does not depend on the designs of #14 to #16 (the backup takes whatever bill files exist).

## Screens

### Settings index (`/manager/settings`)

Add the approved fourth row: `پشتیبان‌گیری`, detail `دانلود پایگاه داده و قبض‌ها`, `باز کردن ‹`. It does not count in `... مورد هنوز کامل نشده است.`

### Backup page (`/manager/settings/backup`)

Header `پشتیبان‌گیری` with `→ بازگشت`, no bottom navigation. Box `دانلود پشتیبان`: `یک فایل شامل پایگاه داده و تصویر قبض‌ها. این فایل اطلاعات خصوصی دارد؛ آن را جای امن نگه دارید.`

| State | What shows | Board |
|---|---|---|
| Empty | `ساخت و دانلود پشتیبان` | `issue-22`: `backup empty` |
| Preparing | `در حال آماده‌سازی پشتیبان…`, `ممکن است چند دقیقه طول بکشد. صفحه را نبندید.`, disabled button. Needs a small script; without it the browser's own progress shows | `issue-22`: `backup loading` |
| Ready | `✓ فایل پشتیبان آماده شد. اگر دانلود شروع نشد، دکمه زیر را بزنید.`, file name and size, `دانلود فایل`, `ساخت پشتیبان تازه` | `issue-22`: `backup filled` |
| Failed | `پشتیبان ساخته نشد. دوباره تلاش کنید. اگر تکرار شد، فضای دیسک سرور را بررسی کنید.`, `تلاش دوباره` | `issue-22`: `backup error` |
| File gone (new) | `این فایل پشتیبان دیگر روی سرور نیست. پشتیبان تازه بسازید.`, the box, `ساخت و دانلود پشتیبان` | `backup expired` |

### The prepared file

- One ZIP, named `backup-<Jalali date>.zip` as approved, with the database and all bill files. It contains no earlier backup.
- Kept in a private place in the data folder, never under `wwwroot`. Only one is kept. It is removed when a new one is made, when the application starts, and one hour after it was made.
- Opening the ready page or the download address after that shows "File gone".

## Who may open it

Only a manager, for the page and for the file address. A resident gets the built not found page (403); a visitor goes to sign in.

## User flow

`تنظیمات`, `پشتیبان‌گیری`, `ساخت و دانلود پشتیبان`, wait, the download starts (if not, `دانلود فایل`). Restoring has no screen; the steps are in the README.

## Accessibility

- **Keyboard:** back, then the buttons in order. Enter activates.
- **Labels:** ready message `role="status"`; failed and file gone `role="alert"`; the preparing text is announced (`role="status"`).
- **Direction:** the file name is isolated left to right.
- **Contrast:** approved pairs. **Meaning without colour:** every state is a sentence.
- **Small screens:** one column at 320 px; no word or number breaks in the middle; the file name and size move under their labels if they do not fit.

## Criteria notes

- **"A button on Settings downloads one file":** the approved design has the button one step inside Settings, on the backup page. This design keeps that.

## Decisions to check

1. The prepared file is removed after one hour, on restart, or when a new one is made.
2. The new "file gone" message.
3. The button is on the backup page, not on the Settings list itself.

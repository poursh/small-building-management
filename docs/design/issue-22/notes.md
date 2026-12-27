# UX design for all screens (issue #22)

Penpot file: `New File 1`. Page: `issue-22`. Boards are named `<role> / <screen> / <state>`, where role is `all`, `resident` or `manager`.

Source: `docs/superpowers/specs/2026-12-27-building-app-design.md`. All names, phone numbers, card numbers and amounts are invented.

## Basics

- Persian only, right to left. Width 390 px. Taller boards scroll; on a device the bottom navigation stays fixed.
- Dates are Jalali, written `۱۴۰۵/۱۰/۰۶`. "Today" in the mockups is 6 Dey 1405.
- Digits are Persian. Inputs accept Persian, Arabic and Latin digits. The card number is shown in Latin digits, left to right, so its groups do not reorder.
- Amounts are whole rials with thousands separators. The separator is the Persian `٬`, not the comma drawn on the boards (user's decision). **No minus sign is used.** A balance is a positive number followed by `بدهکار` (owes), `بستانکار` (credit) or `تسویه` (zero), with red, green or grey.
- Pages render on the server. Confirmations are separate pages, not pop-ups. A successful save shows a green message on the next page.

## Shared parts

Library components on the page: `header/main`, `header/back`, `nav/resident/{home,account,building}`, `nav/manager/{overview,expenses,payments,units,settings}`, `button/{primary,secondary,danger,disabled}`, `input/{default,error}`, `balance-card`, `list-row`, `unit-row`, `checkbox/{on,off}`, `file-input`, `progress`, `alert/{error,success,info,warning}`, `empty-state`. The segmented choice and the key and value card are built the same way on every board but are not components.

| Part | Behaviour |
|---|---|
| Header (main) | Page title on the right. Resident: with several units, the chip `واحد ۵ ▾` opens the unit switcher; with one unit it is a plain label `واحد ۳` that is not a button. `حساب` opens the account menu. |
| Header (back) | `→ بازگشت` on the right goes to the parent page. |
| Bottom navigation | Resident: خانه، حساب من، ساختمان. Manager: نمای کلی، هزینه‌ها، پرداخت‌ها، واحدها، تنظیمات. The current tab is filled and bold. |
| Buttons | 48 px high. One primary action per page. Danger style for cancel and sign out. |
| Input | Label above, help or error text below. The error state has a 2 px red border. |
| Balance card | Label, amount, status word on a tinted strip. |
| List row | Title and detail line on the right, amount and status on the left. The whole row is the link. |
| Unit row | Unit and person, then monthly and project balance. |

Colours (library): primary `#0F6B66`, primarySoft `#E3F2F0`, text `#17211F`, muted `#55615E`, surface `#FFFFFF`, bg `#F4F6F5`, border `#7F8C89`, divider `#DDE3E1`, danger `#B3261E`, dangerSoft `#FCEBEA`, success `#1B6B37`, successSoft `#E7F4EA`, warn `#7A5200`, warnSoft `#FFF3D6`, focus `#1F5FD0`.

Text styles (Vazirmatn): title 18/700, heading 15/700, strong 14/700, body 14/400, label 13/500, caption 12/400, amount 22/800.

## User flows

1. **Sign in.** Sign in, then: resident goes to Home; manager goes to Overview. A wrong password keeps the phone number and shows one generic message. After 5 wrong passwords the account is locked for 15 minutes. A former tenant with no other unit gets the same generic message.
2. **Record a month (manager).** Overview, `ثبت هزینه`, expense form, `ذخیره و ثبت بعدی` for each bill (the form stays, keeps the date and shows the success message), `ذخیره` on the last one, expense list. Then `پرداخت‌ها`, `ثبت پرداخت تازه`, payment form, same pattern. Overview shows the new balances and the fund. A bill image can be attached in the form or later on the expense page.
3. **Correct or cancel.** List, row, detail page, `اصلاح` (form, then the old entry is cancelled and linked to the new one) or `لغو` (confirm page).
4. **Tenant change.** Units, unit, `تغییر مستأجر`, form, confirm page with the consequences, unit page with success message. Change of owner is the same.
5. **Resident checks balance and bill.** Home (balance, payment instructions, this month's shares), `حساب من` (running balance), `ساختمان` (month expenses, fund), `دیدن قبض`, bill page.
6. **Account.** `حساب`, account menu, change password or sign out. A manager who is also a resident switches between the two views here.

## Screens and states

Pages render on the server, so a page has no separate loading state; the browser shows its own. Loading is designed only for upload and backup.

### All: sign in

Title, phone number, password, `ورود`, and a line saying to ask the manager for a new password.
Boards: `empty`, `filled`, `error missing fields`, `error wrong password`, `error locked`.

### All: change password

Current password, new password (at least 8 characters), repeat, `ذخیره رمز`.
Boards: `empty`, `filled`, `error` (summary plus a message on each wrong field), `success`.

### All: account menu and not found

- `account menu / resident`: name, phone, role, change password, sign out.
- `account menu / manager who is also resident`: adds `رفتن به نمای واحد من`. In the resident view the same place offers the way back to the manager view.
- `not found / error`: used for an unknown address and for data the person may not see (another unit, another unit's bill). It does not say which.

### Resident: home

Monthly balance card; project balance card only for a holder of the project account; payment instructions (text, card number, name); this month's shares. One row per category and account: category, account kind, date, the unit's share, and `از <total>` so the share can be explained. If a category has several expenses in the month, the row shows the summed share and the number of expenses in place of the date.

- `filled owner-occupied`: two balances. `filled tenant`: monthly only.
- `empty`: zero balance, no shares, and payment instructions not yet entered.
- `error`: message and `تلاش دوباره`.
- `resident / unit switcher / filled`: one card per unit with role and balances. The two accounts are never added together. It has no empty or error state of its own.

### Resident: my account

Segmented choice `ماهانه / عمرانی` (only when the person holds both), balance card, then rows newest first: share or payment (payment amount in green), date, and the balance after that row. The last row is the opening balance.
Boards: `filled monthly`, `filled project`, `empty`, `error`.
A new tenant sees nothing from before their tenancy.

### Resident: building

Fund card (balance, opening balance, all payments, all paid expenses), month choice with `نمایش این ماه`, month total, expense rows with date, account kind, paid or unpaid, and `دیدن قبض` or `بدون قبض`. A one-unit expense appears only for that unit, marked `فقط واحد شما`. Cancelled expenses are not shown. Tenants also see project expenses.

- `filled`, `filled with one-unit expense`, `empty` (no expense in the month), `error`.
- `resident / bill / filled`: amount, date, own share, image, `دانلود فایل`. A PDF shows the file button without the image. `bill / error`: the file cannot be opened. A bill has no empty state: without a file there is no link.

### Manager: overview

`ثبت هزینه` and `ثبت پرداخت`, fund balance, unpaid expenses with their total (row opens the expense), then 12 unit rows with both balances. A row opens the unit.
Boards: `filled`, `empty` (first run: three setup steps and links), `error`.

### Manager: expenses

List: `ثبت هزینه تازه`, month choice, rows with category, date, account, who is charged, amount and status (paid, unpaid, cancelled). Cancelled rows stay.

Form fields: category, account (monthly or project), split (all units or one unit, plus the unit), amount, date (prefilled with today), description (optional), paid checkbox, bill file (optional; JPG, PNG or PDF, at most 5 MB). Buttons `ذخیره`, `ذخیره و ثبت بعدی`. The unit field shows only for "one unit" (CSS only; without support it is always shown and ignored for "all units").

Detail: facts, mark paid or back to unpaid, correct, cancel, upload or replace the bill, and the stored share of every unit.

Boards:
- List: `filled`, `filled after save`, `empty`, `error`.
- Form: `form empty`, `form filled`, `form filled one unit`, `form error` (missing category, amount, date before 1 Azar 1405), `form loading upload`, `form error upload`.
- Detail: `detail unpaid`, `detail paid with bill`, `detail cancelled`, `detail error`.
- `correct form filled`, `correct form error`, `cancel confirm`.

Upload from the detail page uses the same progress and error parts as the form. The progress bar and the disabled button need a small script; without it the browser's own progress shows. The bar does not promise a percentage.

### Manager: payments

List: `ثبت پرداخت تازه`, month choice, month total (cancelled not counted), rows with unit and payer, date, account, amount, status.

Form fields: unit, account, payer (current holder, or a former tenant or owner of that unit, with their balance under the field), amount, date, description (optional). The payer list and balance refresh after the unit or account changes.

Boards: `filled`, `filled after save`, `empty`, `error`, `form empty`, `form filled`, `form filled former tenant`, `form error`, `detail filled`, `detail cancelled`, `correct form filled`, `cancel confirm`.

### Manager: units and people

List of units with owner, tenant (or `خالی`, or owner and resident) and weight. Unit page: weight, owner card and tenant card (name, phone, balance, set password, change), and former holders with their balances.

- New unit: number, weight, owner name, phone, first password. An existing phone number reuses that sign-in (one person, several units).
- Change tenant: handover date, checkbox for "no new tenant" (owner moves in, or empty), new tenant name, phone, first password, then a confirm page: the old balance stays with the old tenant, the new one starts at zero, the old tenant loses access to this unit and cannot sign in if they have no other unit.
- Set password: one new password field; it also removes a lock.

Boards: `filled`, `empty`, `error`, `new unit empty`, `new unit error`, `unit detail filled`, `unit detail error`, `unit detail error load`, `change tenant empty`, `change tenant filled`, `change tenant filled no new tenant`, `change tenant error`, `change tenant confirm`, `change tenant success`, `change owner filled`, `set password empty`, `set password error`, `set password success`.
Change of owner has one board; its error, confirm and success states follow the tenant boards.

### Manager: settings

Index with four rows: categories, opening balances, payment instructions, backup.

- Categories: add, and rename on a separate page. No delete. The list is never empty because it starts with the 12 defaults.
- Opening balances: fund opening balance, then per unit a monthly and a project amount, each with a choice `بدهکار / بستانکار / تسویه`. The boards draw units 1 to 3; units 4 to 12 repeat.
- Payment instructions: text, card number (16 digits), holder name.
- Backup: one button; preparing, ready and failed states.

Boards: `filled`, `empty` (setup incomplete), `error`, `categories filled`, `categories error`, `category rename filled`, `opening balances empty`, `opening balances filled`, `opening balances error`, `payment instructions empty`, `payment instructions filled`, `payment instructions error`, `backup empty`, `backup loading`, `backup filled`, `backup error`.

## Accessibility

- **Keyboard:** all actions are native links, buttons, radio buttons, checkboxes, selects and file inputs, in reading order (top to bottom, right to left). Enter submits a form. The focus ring is 2 px `#1F5FD0` with 2 px offset (not drawn on the boards). A skip link leads to the content.
- **Labels:** every input has a visible label. Help and error text are tied to the field (`aria-describedby`, `aria-invalid`). The error summary takes focus after a failed save and success messages use `role="status"`. Segmented choices are radio groups with a legend. The current tab has `aria-current="page"`. The page has `lang="fa" dir="rtl"`; card number, phone and file names are isolated left to right.
- **Meaning without colour:** balances and statuses always have a word (`بدهکار`, `پرداخت‌نشده`, `✕ لغوشده`); errors have text.
- **Contrast (approximate):** text on white 16:1; muted on white 6.4:1; primary on white and white on primary 6.3:1; danger, success and warning text on their tints 5.6:1 or more; disabled button text 4.9:1; input border on white 3.5:1.
- **Small screens:** one column, no horizontal scrolling down to 320 px; rows wrap their text; the five manager tabs stay in one row. Touch targets are at least 44 px. Amount and date fields open the numeric keyboard. Text scales to 200 percent without clipping.

## Decisions to check

1. Balances use words, not a minus sign.
2. Bottom navigation, with five tabs for the manager.
3. Dates are typed (`۱۴۰۵/۱۰/۰۶`), prefilled with today; there is no calendar picker.
4. `ذخیره و ثبت بعدی` on the expense and payment forms.
5. An optional description on expenses and payments. The approved design does not mention this field.
6. Home shows one row per category, with the building total beside the unit's share.
7. A manager who is also a resident switches view from the account menu.
8. The old tenant "cannot sign in" is read as: loses this unit; blocked from signing in only when they have no other unit (decision 2 of the approved design allows several units).
9. A first password is at least 8 characters. The approved design sets no length.
10. One card per unit on the opening balances screen, all saved together.

## Prototype links

The page has four flows. Open view mode in Penpot and pick one. Links follow the main path only; a button without a link has no board of its own to go to.

| Flow | Starts at | Path |
|---|---|---|
| 1 sign in | `all / sign in / empty` | Click the phone field, then `ورود`, resident home |
| 2 record a month | `manager / overview / filled` | `ثبت هزینه`, click the category field, `ذخیره`, `پرداخت‌ها` tab, `ثبت پرداخت تازه`, click the unit field, `ذخیره`, `نمای کلی` tab |
| 3 tenant change | `manager / units / filled` | Unit 3, `تغییر مستأجر`, click the name field, `ادامه و بررسی`, `ثبت تغییر` |
| 4 resident balance and bill | `resident / home / filled owner-occupied` | `حساب من`, `ساختمان`, the water row, bill, back |

Also linked: navigation tabs, back buttons, correct and cancel for expenses and payments, account menu, unit switcher, and the settings rows. The boards are static, so a click on a field stands for typing in it. A saved result shows the sample data of the target board, not what was clicked.

## Terms

- The project account and project expenses are labelled `عمرانی` in the interface.

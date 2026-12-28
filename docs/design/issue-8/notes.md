# Owners, tenants and their passwords (issue #8)

Penpot file: `New File 1`. Page: `issue-8`. Boards are named `manager / units / <state>`. All names and phone numbers are invented.

This adds the screens that have no board on page `issue-22`. New unit and set password stay as approved there. Layout basics, parts, colours and type are those of `docs/design/issue-22/notes.md`; dark colours are those of `docs/design/issue-29/notes.md`.

## Differences from what is built

### Add tenant (`/manager/units/{id}/tenant`)

1. Replace the single help line with a warning box (`.alert.warning`) under the heading `مستأجر تازه`, above the fields. Four paragraphs, the first being the built sentence:
   - `مستأجر از ۱۴۰۵/۰۹/۰۱ ثبت می‌شود.`
   - `حساب ماهانه واحد از این تاریخ به نام مستأجر است و حساب عمرانی با مالک می‌ماند.`
   - `اگر مستأجر بعد از این تاریخ آمده است، هنوز او را ثبت نکنید.`
   - `پس از ذخیره، برداشتن مستأجر فعلاً ممکن نیست؛ فقط نام و موبایل را می‌شود ویرایش کرد.`
2. New required checkbox between the password and the button: `بررسی کردم: مستأجر از ۱۴۰۵/۰۹/۰۱ در این واحد است.` Unticked on first load. It is checked on the server. When not ticked, nothing is saved, the usual error summary shows, and under the checkbox: `برای ذخیره، این گزینه را علامت بزنید.` A tick is kept after another error.
3. `app.css` has no `.alert.warning` and no checkbox style. Add the warning alert with `--warn` and `--warn-soft` and a 1 px `--warn` edge. The checkbox row is at least 44 px high and the whole label is clickable.

The date in both sentences comes from `Holding.BooksStart`. The third and fourth paragraphs must be revised by the change-of-tenant issue.

### Set owner (`/manager/units/{id}/owner`)

4. Under the heading `مالک`, add a help line: `مالک از ۱۴۰۵/۰۹/۰۱ ثبت می‌شود. عوض کردن مالک فعلاً ممکن نیست؛ نام و موبایل را می‌شود ویرایش کرد.`

### Edit person (`/manager/units/{id}/people/{personId}/edit`)

5. Add a help line above the fields: `این نام و موبایل در همه واحدهای این شخص به‌کار می‌رود.` It always shows.
6. Phone hint becomes `با تغییر شماره، ورود با شماره تازه است. رمز عوض نمی‌شود.`

### Unit page (`/manager/units/{id}`)

7. `مالک` and `مستأجر` are cards, as on the approved board `unit detail filled`: the heading, the name and phone rows, then the buttons, all inside one card. Built: heading outside, buttons below the card. The "no owner" and "no tenant" texts and their buttons are inside the card too.
8. Name and phone are one row each (label right, value left), as approved. Built: label above value.
9. `ذخیره وزن` is a secondary button, as approved. Built: primary. The only primary button on this page is `ثبت مالک`, when there is no owner.
10. Former holder line: `مستأجر تا ۱۴۰۵/۰۹/۳۰` (or `مالک تا …`), as approved, in a list row that is not a link. Built: `مستأجر · <from> تا <until>` in a card.

### Units list

11. The line `مالک ثبت نشده` uses the warning colour (`--warn`) instead of muted.

Everything else in the built pages (titles, buttons, messages, field help, errors, not-found rules) stays.

## Screens and states

All form pages: header with `→ بازگشت` to the unit page, no bottom navigation. After a failed save: red summary `ذخیره نشد. موارد زیر را درست کنید.` (takes focus), red edge and message under each wrong field. Typed name and phone are kept; the password field is always empty again. Pages render on the server, so there is no loading state. A failed page load on the three form pages shows the general error page, as built.

### Set owner

Title `ثبت مالک · واحد ۵`. Heading `مالک`, help line (difference 4), `نام`, `شماره موبایل` (placeholder `۰۹۰۰۰۰۰۰۰۰۰`, hint `اگر این شماره قبلاً ثبت شده، همان حساب استفاده می‌شود.`), `رمز اولیه` (hint `دست‌کم ۸ نویسه. برای حساب موجود خالی بگذارید.`), primary `ذخیره مالک`.

| Board | State |
|---|---|
| `set owner empty` | First load |
| `set owner filled` | Filled, password masked |
| `set owner error` | Missing name, short phone, missing password |
| `set owner error known number` | Number of another name, with a password typed |

| Field | Message |
|---|---|
| نام | `نام را وارد کنید.` / `این شماره به نام «رضا نمونه» ثبت شده است. همان نام را بنویسید.` |
| شماره موبایل | `شماره موبایل ۱۱ رقم است.` |
| رمز اولیه | `رمز اولیه را وارد کنید.` / `دست‌کم ۸ نویسه لازم است.` / `این شماره حساب دارد. رمز اولیه را خالی بگذارید.` |

Success: unit page with `✓ مالک ذخیره شد.` The address answers "not found" when the unit already has an owner.

### Add tenant

Title `افزودن مستأجر · واحد ۵`. Heading `مستأجر تازه`, warning box, the same three fields, checkbox, primary `ذخیره مستأجر`. No date field.

| Board | State |
|---|---|
| `add tenant empty` | First load, box unticked |
| `add tenant filled` | Ready to save |
| `add tenant error` | Owner's own number (`این شماره مالک همین واحد است.`, under the phone) and box not ticked |
| `add tenant filled / 360` | 360 px wide |
| `add tenant filled / dark` | Dark example |

The other field errors are those of the set owner table. Success: unit page with `✓ مستأجر ذخیره شد.` The address answers "not found" when a first tenant cannot be added.

### Edit person

Title `ویرایش نام و موبایل`. Help line (difference 5), `نام`, `شماره موبایل` (hint in difference 6), primary `ذخیره`. Fields are filled with the stored values, so there is no empty state.

| Board | State |
|---|---|
| `edit person filled` | Stored values |
| `edit person error` | Name cleared (`نام را وارد کنید.`) and a number of another account (`این شماره برای حساب دیگری ثبت شده است.`) |

A wrong length gives `شماره موبایل ۱۱ رقم است.` Success: unit page with `✓ نام و موبایل ذخیره شد.`

### Unit page

Title `واحد ۵`. Order: success message, `وزن سهم` with `ذخیره وزن`, `شماره واحد` with `ذخیره شماره`, card `مالک`, card `مستأجر`, `پیشین‌ها`.

Card with a person: `نام`, `موبایل`, `تعیین رمز`, `ویرایش نام و موبایل`.

| Board | Content |
|---|---|
| `unit detail no owner` (empty) | Owner card: `مالک ثبت نشده است.` and primary `ثبت مالک`. No tenant card, no former holders |
| `unit detail filled` | Owner and tenant |
| `unit detail owner resident` | `مستأجر ندارد. مالک ساکن است.`, `افزودن مستأجر`, `ثبت خالی بودن واحد` |
| `unit detail unit empty` | `مستأجر ندارد. واحد خالی است.`, `افزودن مستأجر`, `ثبت سکونت مالک` |
| `unit detail former holders` | Empty unit with a former tenant; `افزودن مستأجر` is not offered. Former holders cannot arise through this issue's screens; the board shows the layout for later |
| `unit detail success owner` | `✓ مالک ذخیره شد.` |
| `unit detail success tenant` | `✓ مستأجر ذخیره شد.` |
| `unit detail success person` | `✓ نام و موبایل ذخیره شد.` |
| `unit detail success occupancy` | `✓ وضعیت واحد ذخیره شد.` |
| `unit detail filled / 360` | 360 px wide |

Load error and weight error: the approved boards `unit detail error load` and `unit detail error` on page `issue-22`.

### Units list

Board `filled with owner missing`: a unit without owner shows `مالک ثبت نشده` under its number; the row opens the unit. Empty and error states are the approved ones.

### Where later parts go (not drawn, do not build here)

- Balance rows after `موبایل` in a card: `مانده عمرانی` for the owner (also `مانده ماهانه` when there is no tenant), `مانده ماهانه` for the tenant.
- `تغییر مالک` and `تغییر مستأجر`: last button of their card.
- A former holder's balance: left side of their row.

## User flow

- Unit without owner: units list, row `مالک ثبت نشده`, `ثبت مالک`, fill, `ذخیره مالک`, unit page with success.
- First tenant: unit page, `افزودن مستأجر`, read the box, fill, tick, `ذخیره مستأجر`, unit page with success.
- Correct a name or number: unit page, `ویرایش نام و موبایل`, `ذخیره`, unit page with success.
- Occupancy: one button on the unit page; the page reloads with success. It is reversible with the other button.

## Accessibility

- **Keyboard:** native links, inputs, checkbox and buttons in reading order. Space ticks the checkbox, Enter submits. Focus ring as approved.
- **Labels:** every input has a visible label. Hints and errors are tied with `aria-describedby`; wrong fields have `aria-invalid`. The checkbox has the warning box in its `aria-describedby` (give the box an `id`), and its error when shown. The box is static text, so no `role="alert"`. Success uses `role="status"`.
- **Direction:** phone and password are left to right; names use `dir="auto"` in inputs and `<bdi>` in text.
- **Contrast:** warning text on its tint 6.3:1 light, 8.4:1 dark; all other pairs as listed in issues 22 and 29.
- **Meaning without colour:** the missing owner and every error are written in words.
- **Small screens:** one column; at 360 px the warning, the checkbox label and names wrap. Buttons are 48 px high.

## Decisions to check

1. The required checkbox on add tenant. It is the guard against recording a tenant who cannot be removed yet.
2. The new warning, owner and edit texts (differences 1, 4, 5, 6).
3. A manager whose tenant arrived after 1 Azar is told not to record them until the date can be given.
4. `مالک ثبت نشده` in the warning colour.

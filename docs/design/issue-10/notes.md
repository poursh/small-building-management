# Expense categories (issue #10)

Penpot file: `New File 1`. Page: `issue-10`. Boards are named `manager / settings / <state>`, 360 px wide, Persian, right to left. The added category names are invented.

The approved screens on page `issue-22` (`docs/design/issue-22/notes.md`) still apply. This page adds only the states that had no board, and the settings index as it looks before the other settings exist. Layout, parts, colours and type are those of issue 22; dark colours those of issue 29. No dark boards are drawn.

## Screens

| Screen | Address | Who | Approved boards on `issue-22` |
|---|---|---|---|
| Settings index | `/manager/settings` | Manager | `filled`, `error` |
| Categories | `/manager/settings/categories` | Manager | `categories filled`, `categories error` (duplicate on add) |
| Rename a category | `/manager/settings/categories/{id}` | Manager | `category rename filled` |

The addresses are a proposal.

## Settings index

Header `تنظیمات` with `حساب`, bottom navigation with `تنظیمات` current. In this issue the list has **one row**: `دسته‌های هزینه`, detail `۱۲ دسته` (the real count), action `باز کردن ‹`. The whole row is the link. It replaces the built text `این بخش هنوز آماده نیست.`

The rows `مانده‌های اول دوره`, `روش پرداخت` and `پشتیبان‌گیری` are not shown. Each later issue adds its own row, in the approved order. The approved `empty` board (setup incomplete, with `دو مورد هنوز کامل نشده است.`) belongs to those issues and is not built now.

Board: `filled, categories only`. Load error: approved board `error` (`تنظیمات دریافت نشد. دوباره تلاش کنید.`, `تلاش دوباره`).

## Categories

Header `دسته‌های هزینه` with `→ بازگشت` to settings, no bottom navigation. In order:

1. Message of the last action, when there is one.
2. Field `دسته تازه`, empty on load, no hint.
3. Primary `افزودن دسته`.
4. One row per category: the name, and `تغییر نام ‹`. The whole row is the link to the rename page.

There is no delete.

### The first list

In this order: `برق مشاعات`، `آب`، `گاز`، `تلفن`، `نظافت`، `موتورخانه`، `بیمه و سرویس آسانسور`، `پمپ‌خانه`، `روف گاردن`، `لابی و محوطه`، `چیلر`، `سایر`.

They are created once. A restart does not add them again, bring back an old name, or change the order. A new category goes to the end, after `سایر`. A renamed one keeps its place.

### States

| State | What shows | Board |
|---|---|---|
| Filled | Field, button, list | `categories filled` (issue 22) |
| Added | Green `✓ دسته اضافه شد.`, empty field, the new name last in the list | `categories success add` |
| Renamed | Green `✓ نام دسته ذخیره شد.`, the new name in its old place | `categories success rename` |
| Empty name on add | Red summary `دسته اضافه نشد.`, red edge, `نام دسته را وارد کنید.` | `categories error empty name` |
| Duplicate on add | Same summary, `دسته‌ای با این نام هست.`, the typed name kept | `categories error` (issue 22) |
| Name too long on add | Same summary, `نام دسته حداکثر ۵۰ نویسه است.`, the typed name kept | Not drawn, same layout |
| List not read | `فهرست دسته‌ها دریافت نشد. دوباره تلاش کنید.` and `تلاش دوباره`. No field, no list | `categories error load` |
| Empty | Does not occur: the list starts with 12 and nothing is deleted | None |
| Loading | No state of its own; the page renders on the server | None |

## Rename a category

Header `تغییر نام دسته` with `→ بازگشت` to categories, no bottom navigation. Field `نام دسته` with the current name and the hint `نام تازه روی هزینه‌های قبلی هم دیده می‌شود.`, primary `ذخیره نام`, secondary `انصراف` (to categories, nothing saved).

| State | What shows | Board |
|---|---|---|
| Filled | Current name | `category rename filled` (issue 22) |
| Empty name | Red summary `ذخیره نشد. موارد زیر را درست کنید.`, red edge, `نام دسته را وارد کنید.` | `category rename error empty name` |
| Duplicate | Same summary, `دسته‌ای با این نام هست.`, the typed name kept | `category rename error duplicate` |
| Name too long | Same summary, `نام دسته حداکثر ۵۰ نویسه است.` | Not drawn, same layout |
| Saved, also with the name unchanged | Categories page with `✓ نام دسته ذخیره شد.` | `categories success rename` |
| Unknown category | The general not found page | `all / not found` (issue 22) |
| Page not read | The general error page, as on the built form pages | None |

On the error boards the hint under the field is replaced by the error in the drawing. Build it as the other built fields do: hint, then error.

A save that fails for another reason shows the general error page, as on the built forms.

## Names

- A name is stored and compared as person names are (`PersonName.Normalize`): Persian `ی` and `ک`, single spaces, no outer spaces, no invisible marks except the half-space. A name without a letter counts as empty.
- **Duplicate:** two names are the same when they differ only in the above, or only in spaces and half-spaces (`پمپ‌خانه`, `پمپ خانه`, `پمپخانه`), or in letter case for Latin names.
- A category may be renamed to another spelling of its own name; that is not a duplicate.
- At most 50 characters.

## Who may open it

Only a manager. A signed-in resident who opens any of the three addresses gets the built not found page (status 403), which does not say why; the same for a sent form. A visitor who is not signed in goes to sign in. Residents have no link to it.

## User flow

- Add: `تنظیمات` tab, `دسته‌های هزینه`, type the name, `افزودن دسته`, the categories page with success.
- Rename: categories, a row, change the name, `ذخیره نام`, categories with success.
- Cancel a rename: `انصراف` or `→ بازگشت`.

A save redirects to the list, so reloading the page does not add twice. Sending the same add twice gives the duplicate message.

The page has no prototype links.

## Accessibility

- **Keyboard:** native links, input and buttons in reading order: back, field, `افزودن دسته`, then the rows. Enter in the field adds or saves. Focus ring as approved. The skip link leads to the content.
- **Labels:** both fields have a visible label. Hint and error are tied with `aria-describedby`; a wrong field has `aria-invalid`. The red summary takes focus; success uses `role="status"`; the load error uses `role="alert"`.
- **Rows:** the list is a real list (`ul`), so its length is announced. A row is one link, read as the name and `تغییر نام`; hide the `‹` from screen readers.
- **Direction:** the name field uses `dir="auto"` and names in rows are in `<bdi>`, so a Latin name reads correctly.
- **Contrast:** only approved colour pairs (issues 22 and 29).
- **Meaning without colour:** success has `✓` and words; errors have words.
- **Small screens:** drawn at 360 px; one column, long names wrap inside the row, no horizontal scrolling down to 320 px. Rows and buttons are at least 44 px high.

## For testing

- The criterion "expenses in it show the new name" cannot be checked on screen in this issue: expenses are not built yet. It holds if an expense refers to its category by identifier and stores no copy of the name. The expense issue has to test what is shown.

## Decisions to check

1. The settings index shows only the categories row until the other settings are built.
2. Names that differ only in spaces, half-spaces or letter case are refused as duplicates.
3. A limit of 50 characters. The issue sets none.
4. New categories go after `سایر`; the order cannot be changed.
5. The wording of the new messages.

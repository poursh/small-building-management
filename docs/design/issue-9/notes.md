# Change of tenant: the two missing parts (issue #9)

Penpot file: `New File 1`. Page: `issue-9`. Boards are named `manager / units / <state>`, 360 px wide, Persian, right to left. All names, phone numbers and dates are invented. "Today" on the boards is 6 Dey 1405.

The approved change of tenant and change of owner screens (page `issue-22`, `docs/design/issue-22/notes.md`) still apply. This page adds:

1. A tenant from a chosen handover date, for a unit with no tenant.
2. Correction of a wrong entry.

Layout, parts, colours and type are those of issue 22; dark colours those of issue 29. No dark boards are drawn.

## Unit page changes

- **Owner card:** `مالک`, `نام`, `موبایل`, then `تعیین رمز`, `ویرایش نام و موبایل`, `اصلاح ثبت اشتباه`, `تغییر مالک`. All secondary buttons.
- **Tenant card with a tenant:** `مستأجر`, `نام`, `موبایل`, a new row `از تاریخ` (first day of this tenancy), then `تعیین رمز`, `ویرایش نام و موبایل`, `اصلاح ثبت اشتباه`, `تغییر مستأجر`.
- **Tenant card without a tenant:** `مستأجر ندارد. واحد خالی است.` or `مستأجر ندارد. مالک ساکن است.`, then `افزودن مستأجر` and the built occupancy button. `افزودن مستأجر` shows for every unit that has an owner and no tenant. `اصلاح ثبت اشتباه` shows only when a tenant has left this unit and nothing was recorded after that.
- **`پیشین‌ها`:** `مستأجر تا <date>`, where the date is the day **before** the handover date, as approved on `issue-22`. The built page shows the handover date itself (`UnitDetail.razor` prints `Until`). Fix it with this issue.

## 1. Add a tenant from a handover date

This replaces the #8 add tenant screen at the same address (`/manager/units/{id}/tenant`). There is one screen for a first tenant and for any later one. The #8 checkbox is removed; the confirm page takes its place.

### Form

Title `افزودن مستأجر · واحد ۳`, header with back to the unit, no bottom navigation. In order:

1. Heading `مستأجر تازه`.
2. Warning box:
   - `حساب ماهانه واحد از تاریخ تحویل به نام مستأجر است و حساب عمرانی با مالک می‌ماند.`
   - `اگر اشتباه ثبت شد، از «اصلاح ثبت اشتباه» درستش کنید.`
3. `تاریخ تحویل`, prefilled with today. Hint: `روزی که واحد تحویل مستأجر شد. اگر از آغاز ثبت‌ها در واحد است، ۱۴۰۵/۰۹/۰۱ بنویسید.`
4. `نام`.
5. `شماره موبایل`, placeholder `۰۹۰۰۰۰۰۰۰۰۰`. Hint: `اگر این شماره قبلاً ثبت شده، همان حساب استفاده می‌شود.`
6. `رمز اولیه`. Hint: `دست‌کم ۸ نویسه. برای حساب موجود خالی بگذارید.`
7. Primary `ادامه و بررسی`. It saves nothing.

### Errors

Summary `ادامه ممکن نیست. موارد زیر را درست کنید.`, a red edge and a message on each wrong field. Typed values are kept except the password.

| Field | Message |
|---|---|
| تاریخ تحویل | `تاریخ را به شکل ۱۴۰۵/۱۰/۰۶ بنویسید.` (unreadable or empty) |
| | `تاریخ پیش از ۱ آذر ۱۴۰۵ پذیرفته نمی‌شود.` |
| | `تاریخ آینده پذیرفته نمی‌شود.` |
| | `تاریخ باید ۱۴۰۵/۱۰/۰۱ یا پس از آن باشد؛ مستأجر پیشین تا پیش از آن ثبت است.` (the date the last tenant left) |
| نام, شماره موبایل, رمز اولیه | As in the issue 8 notes, including `این شماره مالک همین واحد است.` |

### Confirm

Warning box `پیش از ثبت، بررسی کنید.` A facts card: `تاریخ تحویل`, `مستأجر تازه`, `موبایل`, `مالک`. A second card:

- `حساب ماهانه واحد ۳ از این تاریخ به نام ترانه مثالی است.`
- `حساب عمرانی با رضا نمونه می‌ماند.`
- `آنچه پیش از این تاریخ است به نام مستأجر تازه نمی‌رود.`
- `مستأجر تازه با مانده صفر شروع می‌کند.`

Primary `ثبت مستأجر`, secondary `برگشت و اصلاح` (returns to the form with the values).

### Success

Unit page with `✓ مستأجر ذخیره شد.` The unit is no longer marked empty.

### Boards

| Board | State |
|---|---|
| `unit detail no tenant` | Entry point: empty unit with a former tenant |
| `add tenant from date empty` | First load |
| `add tenant from date filled` | Ready to continue |
| `add tenant from date error` | Date before the last tenant left, no name, the owner's number |
| `add tenant from date confirm` | Confirm |
| `add tenant from date success` | Unit page with the new tenant |

## 2. Correct a wrong entry

For mistakes only. A real change of person uses `تغییر مستأجر` or `تغییر مالک`. A wrong spelling or phone digit of the right person uses the built `ویرایش نام و موبایل`.

### What may and may not change

| May change | May not change |
|---|---|
| Which person the current tenant or owner is | Anything before the last change (older tenancies stay as recorded) |
| The handover date of the **last** change | The unit, or owner into tenant |
| Undo the **last** change completely | Name and phone (that is edit person) |
| | Amounts, shares, payments or opening balances as entries |

The owner and tenant sides are separate: "last change" means the last change of that side on that unit.

### Screen with a current tenant

Title `اصلاح مستأجر · واحد ۳`. In order:

1. Warning `فقط برای ثبت اشتباه است. اگر مستأجر واقعاً عوض شده است، «تغییر مستأجر» را بزنید.`
2. Card `ثبت فعلی`: `مستأجر`, `موبایل`, `از تاریخ`.
3. `تاریخ تحویل`, prefilled with the recorded date.
4. Heading `نفر درست` and help `اگر نفر درست ثبت شده، این سه را خالی بگذارید. برای غلط نام یا موبایل، «ویرایش نام و موبایل» را بزنید.`
5. `نام`, `شماره موبایل`, `رمز اولیه` (hint as above). All three empty on load.
6. Primary `ادامه و بررسی`.
7. Note `اگر آخرین تغییر مستأجر اصلاً رخ نداده است:` and danger button `برگرداندن آخرین ثبت`.

### Screen after a tenant left and none came

Same title. Warning `فقط برای ثبت اشتباه است.`, card `آخرین تغییر` (`مستأجر پیشین`, `تاریخ تحویل`), field `تاریخ تحویل درست`, `ادامه و بررسی`, then the same note and undo button. No person fields; a missed new tenant is added with `افزودن مستأجر`.

### Owner

Title `اصلاح مالک · واحد ۳`. Warning `فقط برای ثبت اشتباه است. اگر مالک واقعاً عوض شده است، «تغییر مالک» را بزنید.`, card `ثبت فعلی` (`مالک`, `موبایل`), heading `نفر درست`, help `برای غلط نام یا موبایل، «ویرایش نام و موبایل» را بزنید.`, the three fields (required unless the date changes), `ادامه و بررسی`.

The first owner has no handover date and no undo (the board). After a change of owner the screen also has `تاریخ انتقال` and the undo button, laid out as for a tenant; this variant is not drawn.

### Errors

Summary `ادامه ممکن نیست. موارد زیر را درست کنید.`

| Where | Message |
|---|---|
| Summary alone, nothing differs | `چیزی تغییر نکرده است.` |
| Date | The date messages above. The new date must be on or after the date the previous period began; the same day is allowed only when the previous period is the owner's own, otherwise it must be later. Message `تاریخ باید ۱۴۰۵/۱۰/۰۱ یا پس از آن باشد.` |
| Phone, the recorded person's own | `این شماره همین مستأجر است. برای نام یا موبایل، «ویرایش نام و موبایل» را بزنید.` (`همین مالک` on the owner screen) |
| Phone, the other role on this unit | `این شماره مالک همین واحد است.` / `این شماره مستأجر همین واحد است.` |
| Name, phone, password | If any of the three is filled, the rules of set owner apply to all three |

### Confirm a correction

Warning `این اصلاح است، نه تغییر مستأجر. پیش از ثبت، بررسی کنید.` Facts card with only what changes: `مستأجر ثبت‌شده`, `مستأجر درست`, `تاریخ ثبت‌شده`, `تاریخ درست`. Consequences:

- When the person changes: `هرچه برای این دوره ثبت شده به نام نیما فرضی می‌شود.`, `ترانه مثالی در «پیشین‌ها» نمی‌آید.`, `ترانه مثالی دیگر به واحد ۳ دسترسی ندارد؛ اگر واحد دیگری نداشته باشد نمی‌تواند وارد شود.`
- When only the date changes, instead: `آغاز دوره از ۱۴۰۵/۱۰/۰۳ به ۱۴۰۵/۱۰/۰۱ می‌رود.` (not drawn)

Primary `ثبت اصلاح`, secondary `برگشت و اصلاح`. Success: unit page with `✓ ثبت واحد ۳ اصلاح شد.` The owner correction uses the same pattern with `مالک`.

### Confirm an undo

Warning `آخرین ثبت برگردانده می‌شود، انگار هرگز رخ نداده است.` Card `ثبت فعلی`, `از تاریخ`. Consequences for the drawn case:

- `ترانه مثالی از واحد ۳ برداشته می‌شود و در «پیشین‌ها» نمی‌آید.`
- `حساب ماهانه دوباره به نام رضا نمونه (مالک) است.`
- `ترانه مثالی دیگر به واحد ۳ دسترسی ندارد؛ اگر واحد دیگری نداشته باشد نمی‌تواند وارد شود.`

If the undone change was a departure (not drawn): `سارا آزمایشی دوباره مستأجر واحد ۳ است و به آن دسترسی دارد.`

Danger `برگرداندن`, secondary `انصراف` (back to the correction screen). Success: unit page with `✓ آخرین ثبت برگردانده شد.` After undoing an added tenant the unit reads `مالک ساکن است`; the occupancy button changes it.

### Boards

| Board | State |
|---|---|
| `unit detail tenant to correct` | Entry point: `اصلاح ثبت اشتباه` on both cards |
| `correct tenant filled` | Wrong person and wrong date |
| `correct tenant error` | Future date, the tenant's own number |
| `correct tenant confirm` | Confirm |
| `correct tenant success` | Unit page |
| `correct handover date no tenant filled` | Date of a departure |
| `undo last change confirm` | Confirm undo |
| `correct owner filled` | First owner |

### Rules for later payments and expenses (not built now)

Payments, opening balances and expense shares attach to a holding (one person, one account, one unit, one period).

- **Correct the person:** the holding stays; only its person changes. Everything attached moves with it.
- **Correct the date, or add a tenant from a past date:** an expense belongs to whoever held the account on the expense date, so stored shares dated between the old and new date move to the other holding. Payments and opening balances do not move.
- **Undo:** shares of the removed holding go back to the reopened one.
- A holding with a payment or an opening balance is never removed. A date correction or undo that would remove one is refused; the manager cancels the payment first. The later issues design that message.

## Replacement for the #8 warnings

| Where | Built now | Replace with |
|---|---|---|
| Add tenant box, line 1 | `مستأجر از ۱۴۰۵/۰۹/۰۱ ثبت می‌شود.` | Removed; the date is now a field |
| Add tenant box, line 2 | `حساب ماهانه واحد از این تاریخ …` | `حساب ماهانه واحد از تاریخ تحویل به نام مستأجر است و حساب عمرانی با مالک می‌ماند.` |
| Add tenant box, line 3 | `اگر مستأجر بعد از این تاریخ آمده است، هنوز او را ثبت نکنید.` | Removed |
| Add tenant box, line 4 | `پس از ذخیره، برداشتن مستأجر فعلاً ممکن نیست؛ …` | `اگر اشتباه ثبت شد، از «اصلاح ثبت اشتباه» درستش کنید.` |
| Add tenant checkbox | `بررسی کردم: …` and its error | Removed |
| Set owner help | `مالک از ۱۴۰۵/۰۹/۰۱ ثبت می‌شود. عوض کردن مالک فعلاً ممکن نیست؛ نام و موبایل را می‌شود ویرایش کرد.` | `مالک از ۱۴۰۵/۰۹/۰۱ ثبت می‌شود. اگر مالک بعداً عوض شد «تغییر مالک» و اگر اشتباه ثبت شد «اصلاح ثبت اشتباه» را در صفحه واحد بزنید.` |

## Wording of the approved screens while there are no balances

- Change tenant and change owner forms: leave out the balance card of the current holder.
- Change tenant confirm, first line: `آنچه تا این تاریخ به نام سارا آزمایشی است نزد او می‌ماند.` (no amount).
- Change owner help: `مانده مالک پیشین نزد او می‌ماند.` stays; it has no amount.
- Unit page and former holders: no balance rows.
- Change tenant and change owner also refuse a future date, and a date on or before the current holder's first day: `تاریخ باید پس از ۱۴۰۵/۱۰/۰۳ باشد.`

## User flow

- Tenant for a unit without one: units, unit, `افزودن مستأجر`, form, `ادامه و بررسی`, `ثبت مستأجر`, unit page.
- Wrong entry: unit, `اصلاح ثبت اشتباه` on the card, change date or person, `ادامه و بررسی`, `ثبت اصلاح`, unit page.
- Change that did not happen: same screen, `برگرداندن آخرین ثبت`, `برگرداندن`, unit page.

The page has no prototype links.

## States

There is no empty or loading state on the correction screens (values are prefilled, pages render on the server). A failed page load shows the general error page. A form that no longer applies (for example add tenant when there is one) answers "not found"; a confirmation sent twice changes nothing the second time.

## Accessibility

- **Keyboard:** native links, inputs and buttons in reading order; Enter in a form presses `ادامه و بررسی`, not the undo button. Focus ring as approved.
- **Labels:** every input has a visible label; hints and errors are tied with `aria-describedby`, wrong fields have `aria-invalid`. The help under `نفر درست` is the description of a `fieldset` whose legend is that heading. Card buttons keep the same text on both cards; give each card a heading that labels its section so screen readers can tell them apart. The error summary takes focus; success uses `role="status"`.
- **Direction:** phone, password and date are left to right; names use `dir="auto"` in inputs and `<bdi>` in text.
- **Contrast:** only approved colour pairs; danger on surface 6.5:1 light, 8.2:1 dark; warning on its tint 6.3:1 and 8.4:1.
- **Meaning without colour:** undo is named in words and has its own confirm page.
- **Small screens:** drawn at 360 px; one column, text wraps, no horizontal scrolling down to 320 px. Buttons are 48 px high.

## Decisions to check

1. One add tenant screen with a date, prefilled with today, replaces the #8 screen and its checkbox.
2. Only the last change can be corrected or undone.
3. Undo removes the last change without a trace in `پیشین‌ها` and gives access back to the previous person. No record of the correction is kept.
4. Correcting the person moves everything recorded for that period to the right person.
5. Future handover dates are refused everywhere.
6. The `از تاریخ` row on the tenant card.
7. The rules for later payments and expenses.
8. The replacement texts.

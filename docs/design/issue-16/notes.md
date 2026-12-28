# Resident home (issue #16)

Penpot file: the connected file (`version-1`). Page: `issue-16`. Boards are named `resident / <screen> / <state>`, 360 px wide, Persian, right to left. All names, card numbers and amounts are invented. "Today" is 6 Dey 1405. No dark boards are drawn; colours follow issues 22 and 29.

Approved boards on `issue-22` still apply: `home / filled owner-occupied`, `home / filled tenant`, `home / empty`, `home / error`, `unit switcher / filled`. This page adds the cases they lack. No page links.

## Changes to the approved design

| Approved | Now |
|---|---|
| No board for the owner of a rented unit | Added: project balance only |
| No old monthly balance (Q4) | Added card, while not zero |
| Payment text is one line, card always there | Line breaks kept; each part may be missing (issue 11) |
| One expense per row | Rows with several, or a one-unit expense, described |

## Who sees what

The address is `/`, with `?unit=9` for a person with several units. One shared check answers which accounts a person can see on a unit (issues 14, 17 and 18 use it too).

| Person | Balance cards |
|---|---|
| Tenant | `حساب ماهانه` |
| Owner of a rented unit | `حساب عمرانی`; also `حساب ماهانه قبلی` while it is not zero |
| Owner of an owner-occupied or empty unit | `حساب ماهانه` and `حساب عمرانی` |

- A unit that is not theirs, unknown, or no longer theirs: the approved not found page. No data is shown.
- A visitor goes to sign in. A manager who is not a resident is sent to the overview. A manager who is also a resident gets here from the account menu.
- A new tenant sees nothing from before their tenancy.

## Screen, top to bottom

1. Header `خانه`, `حساب`, and the unit chip: `واحد ۳ ▾` (opens the switcher) with several units, `واحد ۳` as plain text with one.
2. Balance cards: label, amount, then `بدهکار`, `بستانکار` or `تسویه`. The old monthly card adds `مانده از پیش از آمدن مستأجر.` (after a tenant has left and the owner holds the account again, it is simply `حساب ماهانه`).
3. Card `روش پرداخت`: text with its line breaks, `شماره کارت` (left to right, groups of four), `به نام`. Parts not entered are left out. Nothing entered: `روش پرداخت هنوز ثبت نشده است. از مدیر ساختمان بپرسید.`
4. `سهم شما در دی ۱۴۰۵`, then one row per category and account.
5. Bottom navigation, `خانه` current.

### Share rows

- Title: the category. With one expense that has a description: `سایر · عایق بام`.
- Detail: `ماهانه · ۱۴۰۵/۱۰/۰۵`, or `ماهانه · ۲ هزینه` when there are several.
- Amount: the person's total share in that category.
- Under it: `از ۶٬۰۰۰٬۰۰۰`, the building total of the same expenses. When the row is only one-unit expenses: `فقط واحد شما`.
- A month means the Jalali month of the expense date. Cancelled expenses are left out; paid or unpaid makes no difference.
- Only shares of periods the person held. So an owner whose tenant arrived mid-month still sees the monthly shares dated before that.
- Order: newest date first.

## States

| State | What shows | Board |
|---|---|---|
| Filled, tenant | One card, several-expense row, one-unit row, two-line payment text without a card | `home / filled tenant month rows` |
| Filled, owner of a rented unit | Project card only | `home / filled owner of rented unit` |
| Filled, with old monthly balance | Two cards | `home / filled old monthly balance` |
| Switcher with old monthly balance | Extra line `حساب ماهانه قبلی` on that unit | `unit switcher / filled old monthly balance` |
| Empty month | `هنوز هزینه‌ای ثبت نشده`, `وقتی مدیر هزینه‌ای برای این ماه ثبت کند، سهم شما اینجا دیده می‌شود.` Balances and instructions stay | Approved `home / empty` |
| Error | Message and `تلاش دوباره` | Approved `home / error` |
| Loading | None (server rendering) | None |

The switcher lists only the person's own units, in unit-number order, with role, the balances they can see and `دیدن واحد ۹`. Accounts and units are never added together. Without a unit in the address, the lowest unit number shows.

## User flow

Sign in, home. With several units: chip, switcher, `دیدن واحد ۹`, home of unit 9. The bottom tabs keep the chosen unit. Manager who is also resident: `حساب`, `رفتن به نمای واحد من`, home.

## Accessibility

- **Keyboard:** header links, then content, then navigation. The chip is a link with the name `واحد ۳، تغییر واحد`. Focus ring and skip link as approved.
- **Labels:** each balance card is a group named by its account; rows are a list, read as title, date, share, total. The current tab has `aria-current="page"`.
- **Meaning without colour:** the status word is always written.
- **Contrast:** approved pairs only.
- **Direction:** card number left to right in `<bdi>`; names and the payment text use `dir="auto"`.
- **Small screens:** one column at 360 px, down to 320 px; long amounts and names wrap; text scales to 200 percent.

## Criteria

All can be designed as written. "Totalled by category" is read as per category **and account**, so monthly and project money are not added.

## Decisions to check

1. The old monthly card and its wording.
2. A shared category with several expenses is one row with a count.
3. A one-unit share says `فقط واحد شما` instead of a building total.
4. The lowest unit number shows first; the choice is kept in the address, not remembered after sign-out.

## Approved (2026-12-29): gaps found during development

All four points were approved by the user on 2026-12-29, the change to the account menu under point 1 included. The boards are on page `issue-16`; their names still carry `(proposed)`.

### 1. A resident with no unit

**Who reaches it.** A manager who was an owner or tenant and holds no account now, after a change of owner or tenant, or after a correction or undo. They get there by `حساب`, `رفتن به نمای واحد من`, or a bookmark of `/`.

Nobody else should: a person who is not a manager and has left every unit is refused at sign-in, and an open session ends at its next request. The app always records a person before making them a resident.

**Board:** `resident / home / no unit (proposed)`.

| Part, top to bottom | Content |
|---|---|
| Header | `خانه`, `حساب`. No unit chip |
| Empty state (the existing component) | Title `واحدی به نام شما ثبت نیست`, text `اکنون مالک یا مستأجر هیچ واحدی نیستید.` |
| Primary button | `رفتن به نمای مدیر` (existing wording), to `/manager`. Only for a manager |
| Bottom navigation | As today, `خانه` current |

No balance cards, payment instructions or share list.

- **Flow:** account menu, `رفتن به نمای واحد من`, this screen, `رفتن به نمای مدیر`, overview.
- **States:** this is the empty state of the home. A failed read shows the approved error. `?unit=` with any value stays the approved not found page. No loading state.
- **Accessibility:** header link, button, navigation, in that order. The button is a native link with visible text. The message is normal text, not an alert. One column, wraps down to 320 px, approved colour pairs.
- `حساب من` and `ساختمان` (issues 17 and 18) should use the same block for this person.

**Account menu (changes the approved one):** show `رفتن به نمای واحد من` only while the manager holds a unit, and read their role as `مدیر` instead of the built `مدیر و ساکن`. The screen above is still needed for a bookmark or typed address.

### 2. Role word on the unit switcher

As built.

| On the unit | Word |
|---|---|
| Tenant | `مستأجر` |
| Owner who lives there | `مالک و ساکن` |
| Owner of a rented unit | `مالک` |
| Owner of an empty unit | `مالک` |

The account menu keeps `مالک` for every owner, as built.

**Board:** `resident / unit switcher / filled tenant and empty unit (proposed)`: unit 2 `مستأجر` with `حساب ماهانه`; unit 6 `مالک` (empty) with `حساب ماهانه` and `حساب عمرانی`.

### 3. The chosen unit after the account menu

Keep it, as the bottom tabs do. No visual change, no board, no new wording.

- `حساب` on a resident page with unit 9 chosen goes to `/account?view=resident&unit=9`.
- `→ بازگشت` on the account menu then goes to `/?unit=9`.
- The unit is also kept through a change of `ظاهر برنامه`, and through `تغییر رمز عبور` and its back link.
- `رفتن به نمای مدیر` does not carry it; coming back shows the lowest unit number.
- Only a number is carried. A unit that is no longer theirs gives the approved not found page on return.

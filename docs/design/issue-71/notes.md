# Issue #71: large amounts at large text

Status: **approved 2026-12-30, the recommended option (A). The alternative (B) is not built.**

Penpot: file `version-1`, page `issue-71`. All names and amounts are invented. The text sketches below are enough to review without Penpot.

## Problem

At 200% text (root font 32px) on 320px a card has 190px for its content. The balance amount is 44px, extra bold, and `مقدار ریال` is kept on one line. `۱٬۰۵۰٬۰۰۳ ریال` is about 257px, so `/my-account` scrolls sideways by 2px. A 12-digit number alone is about 350px.

## Recommended option (A): CSS only

Three changes, in this order of importance.

1. **Side padding does not double on a narrow screen.** `main`, `.card` and `.list-row` use `min(1rem, 5vw)` at the sides. At 320px and 200% text the card content grows from 190px to 254px (286px at 360px). At 100% text on 320px and wider it stays 16px.
2. **The large amount has an upper size tied to the screen width.** The balance and fund amounts use `min(1.375rem, 9.5vw)`: 22px at 100% (as now), 30.4px at 320px and 34px at 360px with 200% text. It stays larger than body text (28px).
3. **The currency word or status word may move to the next line.** The number itself stays in one piece. The only break is at the space: `number` / `ریال`, or `number` / `بدهکار`.

Widest 12-digit number (measured with Vazirmatn; all fours is the widest, 8 times the font size): 243px at 30.4px and about 224px at 28px. Both fit in 254px.

### CSS sketch

Put the block at the end of `app.css`, so that it wins over the `nowrap` rules above it. Keep those rules: dates, roles and unit names still use `.whole`.

```css
/* Large amounts at large text (docs/design/issue-71/notes.md). */
main { padding-inline: min(1rem, 5vw); }
.card, .list-row { padding-inline: min(1rem, 5vw); }

.balance .amount, .card.fund .total { font-size: min(1.375rem, 9.5vw); }

.card.balance .whole, .card.fund .total .whole, .card.fund .facts dd .whole,
.month-total .facts .whole, .entry .pair strong.whole, .entry .after .whole,
.overview .pair .whole, .overview .list-row .amount .whole, .overview h2.section .whole {
    white-space: normal;
}

/* A wrapped amount stays at the far end, under itself. */
.entry .pair > :last-child, .unit-card .pair > :last-child {
    max-width: 100%;
    text-align: end;
}
```

`.card.unit-balance` sets no side padding of its own, so it follows `.card`. Body text already has `overflow-wrap: anywhere`, and the rows use `break-word`. So a number longer than the line (beyond the required 12 digits) breaks inside itself and does not scroll the page or get cut off.

## Alternative (B): shrink only the long balances

Keep change 1 and change 3. In place of change 2, the server puts the length of the amount on the element (for example `style="--em: 8"`), and CSS sizes it with a container query: `font-size: min(1.375rem, calc(100cqi / var(--em)))` on a card with `container-type: inline-size`.

- Gain: a short balance stays larger. `۱٬۰۵۰٬۰۰۳` would be about 43px instead of 30px at 320px and 200% text.
- Cost: markup and code in four places, a width estimate to keep in step with the font, and a size that differs from one balance to the next.

Not proposed: breaking the number at the thousands separators (`۹۹۹٬۹۹۹٬` / `۹۹۹٬۹۹۹`). It reads as two numbers, above all right to left. Also not proposed: a sideways-scrolling box, which hides digits.

## Screens

Screens and their states (empty, error, loading) do not change. Only the filled state is affected. Pages are server rendered, so there is no new loading state. The empty account (`هنوز ردیفی نیست`) has a balance of `۰ ریال` and `تسویه`, which fits.

### My account, 320px, 200% text

```
حساب من                     حساب      header as today
┌─ مانده حساب ماهانه ──────────┐
│            ۱٬۰۵۰٬۰۰۳ ریال    │   30.4px, one line
│                     [بدهکار] │
└──────────────────────────────┘
```

With 12 digits:

```
┌─ مانده حساب ماهانه ──────────┐
│           ۹۹۹٬۹۹۹٬۹۹۹٬۹۹۹    │
│                        ریال  │
│                     [بدهکار] │
└──────────────────────────────┘
┌──────────────────────────────┐
│                       سهم آب │
│ ۹۹۹٬۹۹۹٬۹۹۹٬۹۹۹             │   amount at the far end
│ ریال                         │
│                   ۱۴۰۵/۱۰/۰۸ │
│ از ۹۹۹٬۹۹۹٬۹۹۹٬۹۹۹          │
│ ──────────────────────────── │
│                        مانده │
│ ۹۹۹٬۹۹۹٬۹۹۹٬۹۹۹             │
│ بدهکار                       │
└──────────────────────────────┘
```

### Manager overview, 320px, 200% text

```
┌─ موجودی صندوق ───────────────┐
│           ۹۹۹٬۹۹۹٬۹۹۹٬۹۹۹    │
│                        ریال  │
└──────────────────────────────┘
واحدها (مبلغ‌ها به ریال)
┌──────────────────────────────┐
│            واحد ۳ · سارا نمونه │
│                       ماهانه │
│ ۹۹۹٬۹۹۹٬۹۹۹٬۹۹۹             │
│ بدهکار                       │
└──────────────────────────────┘
```

### At 100% text

As today, on one line: a 12-digit balance is about 218px at most, in 254px of card.

## Pages affected

| Page | Amounts | Today at 200% with a large amount | Change |
|---|---|---|---|
| `/my-account` | balance, row amounts, balance after | scrolls sideways | all three |
| `/` (resident home) | balances, share rows | `Home.razor` has no `.whole`, so a long number would break between digits | size and padding |
| `/building` | fund total, fund facts, month total, rows | scrolls sideways (nowrap) | all three |
| `/manager` | fund total, unpaid heading and rows, unit cards, former holders | scrolls sideways (nowrap) | all three |
| `/manager/units/{id}`, `/units`, handover, balances after a correction | `BalanceCell`, former holders | wraps at the space; a long number may break in a narrow card | padding |
| Expenses and payments lists | row amounts, month total | wraps; a long number may break | padding |
| Expense and payment details, cancel pages, bill pages, saved messages, payer balance hint | amounts in facts and text | wraps | padding |

The "today" column comes from reading the code and from text widths, not from a browser. Only the `/my-account` 2px case was measured. The two agree: the computed width gives the same 2px.

## User flow

No change: no new control, step or text.

## Accessibility

- Keyboard, focus order, labels and screen reader text do not change. A visual line break does not change what is read.
- Colours do not change in light or dark. The status word still carries the meaning without colour.
- **Text size:** the large amount grows from 22px to only 30.4px (138%) on a 320px phone at 200% text. A 12-digit number cannot be 44px on that screen in one line. Other text still doubles. On a wide screen, or with browser zoom on a desktop window, the amount reaches the full size. This is the point of WCAG 1.4.4 to judge before approval.
- **Small screens:** at large text the side margins of all pages with `.card` or `.list-row` become about half as wide as today. At 100% on 320px and wider nothing changes.

## What to test

At 320px and 360px, root font 16px and 32px, light and dark, with invented amounts of 1,050,003, 999,999,999,999 and 444,444,444,444 (the widest):

1. `document.documentElement.scrollWidth` equals `clientWidth` on every page in the table.
2. No number is split over two lines, and no digit is outside its card.
3. When `ریال` or the status word wraps, it sits directly under its number.
4. At 100%, screenshots of each page match those taken before the change.
5. Dates, `مالک تا …` and unit names still do not break.
6. Sums of several large amounts (13 digits and more) do not scroll the page.

Existing tests that read `app.css` (`MyAccountTests`, `BuildingScreenTests`) should still pass, because the old rules stay.

## Limits

- Beyond 12 digits a number may break between digits rather than overflow. A 19-digit sum is possible in the data type but not in practice.
- Typed amounts in form fields (32px at 200%) can be longer than the field. The field scrolls inside itself, as any text field does; the page does not. Not changed here.
- With 12 digits at 100% text, I found no layout that overflows, by computed widths. This was not run in a browser; test 4 should confirm it.
- Widths are for Vazirmatn. With the Tahoma fallback they differ a little; the margin at 320px is 11px for the large amount.
- A `vw` size does not follow a font size change on narrow screens. That is intended here (see Accessibility).

## Boards

On page `issue-71`, 320px wide. The bottom navigation and the account switch are not drawn.

| Board | Checked by eye |
|---|---|
| `today / my-account 320 200% (overflows)` | yes |
| `A recommended / my-account 320 200%` | yes |
| `A recommended / my-account 320 200% 12 digits` | yes |
| `A recommended / my-account 320 200% 12 digits dark` | yes |
| `A recommended / my-account 320 100% 12 digits` | yes |
| `A recommended / manager overview 320 200% 12 digits` | yes, but not again after the section heading was given a second line |

There is no board for option B. In some text weights the Penpot export draws the thousands separator as a raised mark; the app keeps its own separator (U+066C).

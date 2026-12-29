# Issue 67: the building page title breaks into single letters at large text

**Status: approved 2026-12-29: option A, including the back-link header fix. Option B is not built.**

- Penpot file: `version-1`
- Penpot page: `issue-67`
- All data on the boards is invented.
- "200% text" means the browser text size is doubled (root font 32 px). The page width stays 320 or 360 px.

## Problem

The header is one row that never wraps. `body` has `overflow-wrap: anywhere`, so the title may shrink to the width of one letter. At 320 px and 200% text the row is 256 px wide. `حساب` takes 88 px, the unit chip about 95 px and the two gaps 48 px, which leaves about 24 px for `ساختمان` (132 px wide). The letters are stacked one per line.

The same happens on `خانه` and `حساب من` (they have the chip). `پرداخت‌ها` (145 px against 144 px) is on the edge without a chip.

**Back-link headers break too.** `→ بازگشت` (121 px) and the 24 px gap leave about 111 px. Longer words such as `پشتیبان‌گیری` (186 px), `دسته‌های` (141 px), `مانده‌های` (138 px) and `مستأجر` (112 px) are broken inside the word. Both options therefore fix them. At 100% text they look as approved in issue 64.

Widths were measured in Penpot with Vazirmatn. A browser may differ by a few pixels.

## Option A: the neighbours move down (recommended)

The header may wrap onto a second row. The title is never narrower than its longest word.

- **Pages with `حساب`:** the title keeps one line whenever it fits the full width. Whatever does not fit beside it (first `حساب`, then the chip too) moves to a second row.
  - On the second row the chip is at the right and `حساب` is at the far left.
  - A title longer than the full width (`واحدها و ساکنان`) wraps between words, and `حساب` goes below it.
- **Pages with a back link:** the link and title share a row while the longest word of the title fits beside the link. Otherwise the title goes on its own row under the link, over the full width, aligned to the left (the far end, as in issue 64).

### Option A on each page at 320 px, 200% text

| Page | Row 1 | Row 2 |
|---|---|---|
| `خانه` with chip | title, chip | `حساب` |
| `ساختمان` with chip `واحد ۵ ▾` | title, chip | `حساب` |
| `ساختمان` with a two-digit unit chip | title | chip, `حساب` |
| `حساب من` with chip | title | chip, `حساب` |
| `نمای کلی`, `هزینه‌ها`, `تنظیمات` | title, `حساب` | none |
| `پرداخت‌ها` | title | `حساب` (1 px short; may fit in a browser) |
| `واحدها و ساکنان` | title, on two lines | `حساب` |

Only `خانه`, `ساختمان` and `حساب من` have a unit chip or label. A resident with one unit has a plain label, which is slightly narrower and behaves the same way. Without the chip (no data or a failed load), `خانه` and `ساختمان` are one row, and `حساب من` puts `حساب` on the second row.

Text sketches (screen right is on the right):

```
ساختمان, 100% (unchanged)      ساختمان, 200%          حساب من, 200%
| حساب    واحد ۵ ▾   ساختمان |   | واحد ۵ ▾   ساختمان |   |          حساب من |
                               | حساب               |   | حساب     واحد ۵ ▾ |

back page, 200%
|          → بازگشت |
| پشتیبان‌گیری       |
```

## Option B: the controls move above the title (alternative)

The same rules, but on pages with `حساب` the row that does not fit goes **above** the title, so the title stays next to the page content.

```
ساختمان, 200%            حساب من, 200%
| حساب               |   | حساب     واحد ۵ ▾ |
| واحد ۵ ▾   ساختمان |   |          حساب من |
```

- For: nothing sits between the title and the content.
- Against: the screen order differs from the reading and Tab order (title, chip, `حساب`), because the title is read first but drawn lower.
- Back pages and 100% text are the same as in A.

## Implementation (CSS only, no markup or JavaScript)

For option A, added to `app.css`. Sizes and colours otherwise do not change.

```css
.page-header {
    flex-wrap: wrap;
    row-gap: 0.25rem;
}

    .page-header h1 {
        max-width: 100%;
        overflow-wrap: break-word;
    }

/* Pages with an account link: the title stays whole and the neighbours move down. */
.page-header:not(.has-back) h1 {
    flex: 1 0 auto;
}

.page-header:not(.has-back) > a:last-child {
    margin-inline-start: auto;
}
```

- `.page-header h1` keeps `flex: 1`; back-link headers use it, so their title only moves down when its longest word does not fit.
- `.page-header.has-back` sets `gap: 24px`. Add `row-gap: 0.25rem` after it there too.
- Option B adds `.page-header:not(.has-back) { flex-wrap: wrap-reverse; }`.

## Boards

| Board | Shows |
|---|---|
| `current / 320 200% (broken, for comparison)` | today |
| `A recommended / 320 100% (same as today)` | unchanged header (B is identical) |
| `A recommended / 320 200% building` | A, light |
| `A recommended / 320 200% building dark` | A, dark |
| `A recommended / 320 200% my account (title on its own row)` | A, title alone on row 1 |
| `A recommended / 320 200% back page` | back-link header, both options |
| `B controls above / 320 200% building` | B, light |
| `B controls above / 320 200% building dark` | B, dark |
| `B controls above / 320 200% my account` | B |

The boards are drawn by hand from measured widths, not rendered from the CSS. They show the header and one sample card; the bottom navigation is not drawn. There are no 360 px boards: 360 px follows the same rules with 40 px more room.

## Flow and states

No flow changes. The links go where they go today.

The header follows the same rules in the empty, error and filled states. Pages render on the server, so there is no loading state. Messages stay under the header. A resident page with no unit to show has no chip.

## What to test

1. At 320 and 360 px with 200% text, on the eight pages with `حساب`: no title is broken inside a word, and there is no horizontal scrolling. Test a resident with one unit, with several, and with a two-digit unit number.
2. The same on back-link pages, at least `پشتیبان‌گیری`, `دسته‌های هزینه`, `مانده‌های اول دوره`, `افزودن مستأجر · واحد ۱۲` and a bill page.
3. At 100% text, 320 and 360 px, every header is one row and looks as before. Long back-page titles still wrap beside the link.
4. `حساب`, the back link and the unit chip each have a touch area of at least 44 by 44 px.
5. When `حساب` is on the second row, it is at the far left.
6. Light and dark.

## Accessibility

- **Keyboard:** no change. Tab order is the skip link, then the unit chip, then `حساب` (or the back link). Focus rings are as built. With wrapping there is a 4 px gap between rows, and the 2 px ring with 2 px offset fits in it.
- **Screen readers and labels:** no change. The title stays the `h1`. The chip keeps its label `واحد ۵، تغییر واحد`.
- **Contrast:** colours do not change. Title on background 15.19 light, 15.38 dark; links 5.84 light, 8.76 dark.
- **Small screens:** nothing is cut off, nothing has a fixed height, and nothing scrolls sideways. The header gets taller at 200% text.

## Limits

- A single word wider than the whole row (only possible in a user-entered category name on a bill page) still breaks inside the word. The other choice is horizontal scrolling.
- On a back page at 100% text, a category name with a word wider than about 200 px would now move under the link instead of breaking beside it.
- The bottom navigation at 200% text is not part of this issue and was not checked. Its labels, especially the five manager tabs, may break inside words.

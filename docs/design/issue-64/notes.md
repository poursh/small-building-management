# Issue 64: the page title is too close to the back link

**Status: approved 2026-12-29: option A. B and C are not built.**

- Penpot file: `version-1`
- Penpot page: `issue-64`
- All data on the boards is invented.

## Problem

A page with a back link draws one right-to-left row: `→ بازگشت` at the far right, then the title, 12 px apart. The title takes the rest of the row and is right-aligned, so it sits against the link. The approved design (`header / back`, `docs/design/issue-22/notes.md`) puts the link at the far right and the title at the far left.

Board `current / 360 (as built, for comparison)` shows the problem.

## Options

The header is the only thing that changes. The back link is on the right in all three, keeps its text, colour and underline as built, and has a touch area at least 44 px high and wide. The page keeps 16 px side padding. The title stays 18 px bold and may wrap. It is never cut off and never scrolls sideways.

### A. Title at the far end (recommended)

One row. The link is at the far right. The title is aligned to the far left, at least 24 px from the link. A title that needs more than one line wraps inside its own space, left-aligned, and the link stays on the first line.

- For: the same as the approved design. Page height does not change. Smallest change.
- Against: a long title fills its space, and then only the 24 px gap separates it from the link. At 320 px it has about 192 px, so very long titles take two or three lines, with a ragged right edge.

### B. Title under the link

Two rows. The link is alone on the first row, at the right. The title is on the second row, right-aligned, over the full width.

- For: the title can never touch the link, at any width or length. A long title gets the full 288 px at 320 px.
- Against: the header is about 36 px taller. It is not the layout of the approved design.

### C. Centred title

One row. The link is at the right. The title is centred on the page, with an empty space as wide as the link on the left.

- For: balanced, with space on both sides of a short title.
- Against: the narrowest title space (about 128 px at 320 px), so long titles wrap the most. It is not the layout of the approved design.

The first acceptance criterion says "as in the approved design". Only A matches that. Choosing B or C means the user accepts a new header design in its place.

## Boards

| Board | A | B | C |
|---|---|---|---|
| 360, light, `روش پرداخت` | `A title at the far end / 360` | `B title under the link / 360` | `C centred title / 360` |
| 320, `مانده‌های اول دوره` | `A title at the far end / 320 long title` | `B title under the link / 320 long title` | `C centred title / 320 long title` |
| 320, `قبض نظافت و نگهداری راه‌پله و پارکینگ` | `A title at the far end / 320 very long title` | `B title under the link / 320 very long title` | `C centred title / 320 very long title` |
| 360, dark, `روش پرداخت` | `A title at the far end / 360 dark` | `B title under the link / 360 dark` | `C centred title / 360 dark` |

Also: `current / 360 (as built, for comparison)` and `unchanged / 360 page with account link`.

## Which pages change

- **Pages with a back link:** all of them change, through the one shared header. This includes the account, password, unit, add, correct, cancel, detail, bill, settings and not-found pages.
- **Pages with a `حساب` link** (`خانه`, `ساختمان`, `حساب من`, `نمای کلی`, `هزینه‌ها`, `پرداخت‌ها`, `واحدها و ساکنان`, `تنظیمات`): **no change.** Their title is at the right and `حساب` is at the far left, which already matches the approved `header / main`. There is no link beside the start of the title. The unit label or chip stays where it is.

## Flow and states

The flow does not change: `→ بازگشت` goes to the same parent page as today.

The header is the same in the empty, error, loading and filled states of every page. Pages render on the server, so there is no loading state. Messages stay under the header. On the "unit not found" and "no record" pages the header follows the same rule.

## What to test

1. On a page with a back link, at 390, 360 and 320 px, the link is at the far right.
   - A: the title ends at the left padding, and the gap to the link is at least 24 px.
   - B: the title is on its own line under the link.
   - C: the title is centred on the page.
2. At 320 and 360 px, with `مانده‌های اول دوره`, `اصلاح مستأجر · واحد ۱۲` and a long category name on a bill page, the whole title is visible and there is no horizontal scrolling. Include a long name without spaces.
3. The back link's area is at least 44 by 44 px.
4. A page with `حساب` looks as before.
5. Light and dark, and the same at 200% text zoom.

## Accessibility

- **Keyboard:** no change. The back link comes before the title in the page and in Tab order, after the skip link. It keeps the 2 px focus ring. In B, the visual order (link, then title) still matches the reading order.
- **Screen readers:** no change. The title stays the page's `h1`, and the link keeps the name `→ بازگشت` as built.
- **Contrast** (from `docs/design/issue-29/notes.md`): title on background 15.19 light, 15.38 dark. Link on background 5.84 light, 8.76 dark.
- **Small screens:** titles wrap. Nothing is cut off and nothing has a fixed height.

## Note on the header bar

The issue 22 design draws the header as a white bar. The built header has no bar, only the page background. The boards show it as built, and this issue does not add the bar.

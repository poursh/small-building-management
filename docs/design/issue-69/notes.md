# Issue 69: manager navigation labels break inside words at large text

**Status: approved 2026-12-29: option A (tabs wrap to a second row). Option B is not built.**

- Penpot file: `version-1`
- Penpot page: `issue-69`
- All data on the boards is invented.
- "200% text" means the browser text size is doubled (root font 32 px). The screen width stays 320, 360 or 390 px.

## Problem

The bar is one row of equal tabs. At 200% text a label is 24 px and a manager tab is 64, 72 or 78 px wide. `پرداخت‌ها` needs about 97 px and `تنظیمات` about 84 px, so they break inside the word (`body` has `overflow-wrap: anywhere`). No five equal tabs can hold these words at full size on a phone. Resident tabs do not break today.

## Option A: the tabs wrap to a second row (recommended)

Labels keep their full size and stay on one line. Tabs that do not fit go to a second row.

At 200% text, 320, 360 and 390 px, the manager has three tabs, then two (screen right is on the right):

```
| پرداخت‌ها | هزینه‌ها | نمای کلی |
|    تنظیمات      |     واحدها     |

resident (one row)
| ساختمان | حساب من | خانه |
```

- The tabs of a row share its width: 106.7 / 160 px at 320, 120 / 180 at 360, 130 / 195 at 390.
- A tab never changes rows because it is current (bold).
- The manager bar is 113 px high, **the same as today** at 200% text. The resident bar goes from 113 px to 57 px, because the minimum height no longer doubles with the text.
- The current tab is filled and bold, as today. The fill covers its own tab only.
- At 100% text: one row of equal tabs, 57 px high, as today.

## Option B: one row, label size capped (alternative)

```
| تنظیمات | واحدها | پرداخت‌ها | هزینه‌ها | نمای کلی |
```

The label grows with the text size only up to 4.5% of the screen width: 14.4 px at 320, 16.2 px at 360, 17.5 px at 390. The bar stays one row, 57 px high.

- For: one row, order as today, more room for the page.
- Against: at 200% text the labels reach only 120% to 146% of their normal size. This does not meet WCAG 1.4.4 (text resizes to 200%) for the navigation, and page zoom does not enlarge them past the cap either. The people who set large text get the least help here. At 320 px neighbouring labels are only about 6 px apart.

## CSS sketch (no markup or JavaScript)

Both options change only the `.bottom-nav` rules in `app.css` (the keyboard focus rule below was added later). Colours do not change.

Option A:

```css
.bottom-nav {
    flex-wrap: wrap;
}

    .bottom-nav a {
        flex: 1 1 4.125em;   /* replaces flex: 1 */
        min-width: auto;     /* replaces min-width: 0: never narrower than its label */
        min-height: 56px;    /* replaces 3.5rem: the same at 100%, does not double */
        padding: 0 4px;
        white-space: nowrap;
    }
```

`4.125em` follows the label size: 49.5 px at 100% (five fit in 320 px), 99 px at 200% (three fit in 320 to 390 px, four do not).

Option B:

```css
    .bottom-nav a {
        font-size: min(0.75rem, 4.5vw);
        padding: 0 2px;
        white-space: nowrap;
        /* min-height: 56px as in A */
    }
```

### Page content behind the bar

`main` reserves `padding-bottom: 6rem`. This stays. It is 96 px at 100% text (bar 57 px) and 192 px at 200% (bar 113 px). The second row only appears from about 129% text at 320 px, where 6rem is already more than 113 px.

### Keyboard focus clear of the bar

**Added and approved 2026-12-29.**

```css
html:has(.bottom-nav) {
    scroll-padding-bottom: 120px;
}
```

A control that gets the focus is scrolled clear of the bar. 120px is the two rows of the bar (113px) and the focus ring. It is in px like the bar, so it does not grow with the text. Pages without a bar are not changed. The skip link lands as before.

Firefox does not scroll to a control that is already partly in view, so a control can still be partly under the bar there. No padding value changes this.

## Why not icons

The project has no navigation icons. New icons would have to be drawn and learned, and the labels would still have to fit.

## Screens and states

The change is the bar only, on every page that shows it (manager: overview, expenses, payments, units, settings; resident: home, my account, building). Pages without a bar stay without one. The bar is the same in the empty, error and filled states of a page. Pages render on the server, so there is no loading state. A signed-out visitor has no bar. No flow changes: the links go where they go today.

## Boards

| Board | Shows |
|---|---|
| `A and B / manager 320 100% (same as today)` | unchanged bar |
| `A recommended / manager 320 200%` | two rows, `تنظیمات` current |
| `A recommended / manager 320 200% dark` | dark, `پرداخت‌ها` current (widest, bold) |
| `A recommended / resident 320 200%` | one row |
| `B capped label / manager 320 200%` | one row, 14.4 px |
| `B capped label / manager 320 200% dark` | dark, `پرداخت‌ها` current |

The boards are drawn by hand from widths measured in Penpot with Vazirmatn, not rendered from the CSS. The header and card are only context and are not part of this issue. There are no 360 or 390 px boards: they follow the same rules with more room.

## Accessibility

- **Keyboard:** no change. Tab order is `نمای کلی`, `هزینه‌ها`, `پرداخت‌ها`, `واحدها`, `تنظیمات`, which is also the reading order across both rows (right to left, then down).
- **Screen readers and labels:** no change. The `nav` keeps its name `بخش‌ها`, and the current link keeps `aria-current="page"`. No label is shortened.
- **Touch area:** every tab is at least 56 px high and 64 px wide.
- **Contrast:** colours as approved in issues 22 and 29. The current tab is also bold, so colour is not the only sign.
- **Small screens:** no horizontal scrolling and nothing clipped. Text is never given a fixed height; a row grows if a line is taller than 56 px.

## What to test

1. At 320, 360 and 390 px with 200% text, on the eight pages with a bar: every label is on one line and whole, with each tab current in turn. Manager rows are 3 and 2; resident is one row.
2. No horizontal scrolling, overlap or clipping. Neighbouring labels are visibly apart.
3. Every tab is at least 44 by 44 px.
4. Scrolled to the end of a long page, the last content is fully above the bar, at 100%, 130%, 150% and 200% text.
5. At 100% text, 320, 360 and 390 px: one row, five (or three) equal tabs, 57 px high, compared with today.
6. Tab order with the keyboard, and the focus ring on a tab in each row. With Tab and Shift+Tab through a long page, no focused control is under the bar (Firefox: none wholly).
7. Light and dark, in Chrome, Firefox and WebKit.

## Limits

- Between about 130% and 165% text at 320 px the manager rows are four tabs and one, so `تنظیمات` alone fills the second row. It is whole and usable, only uneven. Wider screens reach this at larger sizes.
- At 200% text the manager bar takes 20% of a 568 px high screen, as today. It is higher still relative to a short landscape screen, also as today.
- The resident row has about 10 px to spare at 320 px and 200% text. With a wider fallback font (Tahoma, if Vazirmatn does not load) it may wrap to two rows, without breaking a word.
- Above 200% text, or below 320 px, not designed for. More rows could then be higher than the space `main` reserves.
- In Firefox a focused control that was already partly in view can stay partly under the bar (see "Keyboard focus clear of the bar").

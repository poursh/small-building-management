# Astryx look for BuildingApp

Status: approved by the user on 2026-12-30. The Penpot screens need their own approval before development.

## Intent

The user likes how the Astryx design system looks and wants BuildingApp to look like it. The reason is appearance, not Astryx's components or behaviour.

Sample, current design beside the new one: [light](2026-12-30-astryx-look/light.png), [dark](2026-12-30-astryx-look/dark.png). All data in it is invented.

## Goals

- Every resident and manager screen has the Astryx look with its Core blue colours, in light and dark mode.
- Colours, spacing, corners, text sizes, control heights and shadows are named properties (tokens) with Astryx's names, so a later change is made in one place.

## Non-goals

- No React, no Astryx package in the app, no build step for CSS.
- No new screens, features, wording, icons, or changes to page structure.

## What would make this a failure

- Text that is hard to read, or controls that are harder to tap than today.
- A return of the large-text faults fixed in #64, #67, #69 and #71.
- A mix of old and new styles on different screens.

## Constraints

- Persian, right to left, Vazirmatn font, phone width first.
- Buttons and inputs stay 48 px high. Links and choices keep at least 44 px. Astryx's own 28 to 36 px controls are too small for touch.
- The choice of light, dark or device setting works as now, and printing stays light. So `app.css` keeps the light values and `dark.css` the dark ones. Astryx's `light-dark()` is not used.
- Text contrast is at least 4.5:1. Control edges, focus rings and graphics are at least 3:1.

## Approaches

| Approach | Trade-off |
|---|---|
| **Astryx tokens in the app's own CSS (chosen)** | The look without a rewrite. Astryx's components and later updates do not arrive by themselves. |
| Real Astryx components | Needs React and a rewrite of every screen. The app's spec already rejected two projects in two languages. |
| Astryx's compiled stylesheet with the current pages | About 350 KB of generated class names that are not meant to be written by hand. Hard to maintain. |

The user chose the first, and chose Core blue over Neutral (black and white) and over Astryx shapes with the current teal.

## Colours

The names are Astryx's. Tints that Astryx writes as transparent are written here as solid colours, because the contrast tests need solid values. `image-bg` is the app's own and does not change.

| New token | Replaces | Light | Dark |
|---|---|---|---|
| `--color-background-body` | `--bg` | `#F1F4F7` | `#111112` |
| `--color-background-card` | `--surface` | `#FFFFFF` | `#1F1F22` |
| `--color-text-primary` | `--text` | `#0A1317` | `#DFE2E5` |
| `--color-text-secondary` | `--muted` | `#445564` | `#B0B5BB` |
| `--color-border` | `--divider` as a line | `#DAE1E8` | `#343437` |
| `--color-border-control` | `--border` | `#878D95` | `#6F747C` |
| `--color-neutral` | `--divider` as a fill | `#D9E1E7` | `#3A3B3C` |
| `--color-accent` | `--primary` as a fill | `#0064E0` | `#0171E3` |
| `--color-on-accent` | `--surface` on a fill | `#FFFFFF` | `#FFFFFF` |
| `--color-text-accent` | `--primary` as text or a graphic | `#0064E0` | `#3E9EFB` |
| `--color-accent-muted` | `--primary-soft` | `#E0F0FF` | `#173758` |
| `--color-on-accent-muted` | `--primary` on the soft fill | `#0064E0` | `#6CB6FF` |
| `--color-text-error` | `--danger` | `#C40F2C` | `#FFB2B8` |
| `--color-error-muted` | `--danger-soft` | `#F9D1D8` | `#54252D` |
| `--color-on-error-muted` | `--danger` on the soft fill | `#7B0210` | `#FFB2B8` |
| `--color-text-success` | `--success` | `#0B7421` | `#A5F690` |
| `--color-success-muted` | `--success-soft` | `#CEEBD2` | `#1A3D21` |
| `--color-on-success-muted` | `--success` on the soft fill | `#09441F` | `#A5F690` |
| `--color-text-warning` | `--warn` | `#753F07` | `#FBCE03` |
| `--color-warning-muted` | `--warn-soft` | `#F9EDCC` | `#4F401A` |
| `--color-on-warning-muted` | `--warn` on the soft fill | `#753F07` | `#FBCE03` |
| `--focus-outline-color` | `--focus` | `#0064E0` | `#3E9EFB` |

These values were checked against the contrast limits above in both modes; all 58 pairs pass. The lowest is the input edge on the light page background, 3.03:1.

Values that differ from Astryx, to be readable: error and success text on a card (Astryx's are so dark that they look black), the dark input edge, the dark focus ring, and the text on the light blue tint.

## Other tokens

| Token | Value | Use |
|---|---|---|
| `--spacing-1`, `-2`, `-3`, `-4`, `-6`, `-8` | 0.25, 0.5, 0.75, 1, 1.5, 2 rem | Margins, padding, gaps |
| `--radius-inner` | 4 px | Small parts inside a control |
| `--radius-element` | 8 px | Buttons, inputs, current tab |
| `--radius-container` | 12 px | Cards, rows, alerts |
| `--radius-full` | 9999 px | Balance status, unit chip |
| `--size-element` | 3 rem | Buttons and inputs |
| `--size-touch` | 2.75 rem | Links and choices |
| `--shadow-low` | A light shadow, with its own value in each mode | Balance and fund cards |
| `--text-heading-1-size` | 1.25 rem, weight 600 | Page title |
| `--text-heading-2-size` | 1.0625 rem, weight 600 | Section title |
| `--text-body-size`, `--text-label-size` | 0.875 rem | Text; labels have weight 500 |
| `--text-supporting-size` | 0.75 rem | Details, help, errors |
| `--text-amount-size` | 1.5 rem, weight 600 | Balance and fund amount |

`--size-element`, `--size-touch` and `--text-amount-size` are the app's own names. Line height stays 1.8, which suits Persian better than Astryx's 1.43. Input text stays 1 rem, so phones do not zoom in on focus.

## Parts

| Part | New look |
|---|---|
| Primary button | Blue fill, white text, no outline, weight 500 |
| Secondary button | Grey fill, normal text colour, no outline |
| Danger button | Light red fill, dark red text, no outline |
| Disabled button | Grey fill with secondary text. Not faded. It must not be mistaken for a secondary button, so it also has a dashed control edge |
| Input | Card colour, 1 px control edge. The error state keeps its 2 px edge and its text |
| File field | As the input, with its dashed edge |
| Two or three way choice | Grey track; the selected part has the card colour, weight 600 and a 1 px blue ring |
| Balance status | A pill as wide as its word: red for debt, green for credit, grey for settled. The word stays |
| Card and row | 12 px corners, thin edge. Only balance and fund cards have the shadow |
| Alert | 12 px corners, tinted fill, no edge |
| Unit chip | A blue tinted pill when it opens the unit list. With one unit it stays plain text, because it is not a button |
| Bottom navigation | The current tab is a rounded tinted area inside its cell, with bold text |
| Hover and press | A slightly different fill on buttons and row links. No movement |

## Large text

- Amount size stays tied to the screen: `min(var(--text-amount-size), 9.5vw)`. Side padding keeps `min(1rem, 5vw)`. The 1.5 rem amount must be checked again with the cases of #71.
- The bottom navigation keeps 56 px rows, so two rows are still 113 px and the 120 px scroll distance stays right. The rounded tab is drawn inside the cell and adds no height.
- The larger page title must be checked again with the cases of #67.

## Code and tests

- `app.css`: colours in the first `:root` block, the other tokens in a second one. Rules use tokens. Exact values stay only where a large-text fix needs them.
- `dark.css`: still one block, with dark colours and the dark shadow only.
- The old property names are removed everywhere, not kept as aliases.
- `ColourTests`: the values, names and contrast pairs of this document. The rule that every used property is defined also covers the second block.
- `BottomNavTests` and the large-text tests keep their meaning. An assertion changes only where a value became a token of the same size.
- Razor files change only if a part needs a class.
- `CLAUDE.md`, the paragraph on colours: the new source of the values.

## Delivery

One issue and one pull request, so no screen mixes old and new styles.

1. The issue is created with acceptance criteria from this document.
2. The designer draws the parts and the main screens of both roles in light and dark, in Penpot and in the issue's notes. The remaining screens use the same parts.
3. The user approves the design and the criteria (stop 1).
4. Development, review and testing follow the usual workflow. Testing covers all screens in both modes, at 390 px and 320 px, and at 200% text.

## Left to the builder

Exact hover and press fills (within the contrast limits), exact shadow values, and the order of the CSS changes.

## Calls made without asking the user

- Solid tints, and the adjusted values listed under Colours.
- The blue ring on the selected choice. It was not in the first sample; without it the selection is hard to see.
- The dashed edge on disabled buttons, because secondary buttons are now grey too.
- The larger page title and amount, which follow the sample.

# Astryx Look Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Every BuildingApp screen has the Astryx look in Core blue, built from named tokens.

**Architecture:** CSS only. `app.css` holds the light colours in its first `:root` block and the size tokens in a second one; `dark.css` holds the dark colours. Rules use the tokens. One Razor component gets a class.

**Tech Stack:** ASP.NET Core Blazor (static server rendering), plain CSS, xUnit.

**Spec:** `docs/superpowers/specs/2026-12-30-astryx-look-design.md`. The notes in `docs/design/issue-73/notes.md` win where they differ.

Do not start before the user has approved the Penpot screens (stop 1).

## Global Constraints

- No new package, script or CSS build step. Wording, page structure and behaviour do not change.
- Colours are written only in the first `:root` block of `app.css` and the one block of `dark.css`. `light-dark()` is not used.
- Buttons and inputs 48 px (`3rem`), links and choices at least 44 px (`2.75rem`).
- Text contrast 4.5:1, edges, focus rings and graphics 3:1, in both modes.
- Bottom navigation: rows stay 56 px, `padding: 0 4px`, scroll distance 120 px (#69).
- Keep `min(1rem, 5vw)` side padding and the `9.5vw` cap on amounts (#71).
- Run commands from the repository root.

## Review Focus

- Windows high contrast mode: buttons have no visible outline, so they need a transparent border that the mode can draw. Task 3 tests it.
- Hovering a disabled button must not change it. Task 3 tests it.
- A phone keeps `:hover` after a tap, so hover fills apply only under `@media (hover: hover)`. Task 3 tests it.
- A 12-digit balance at 200% text on 320 px with the larger amount size must not scroll sideways. Task 2 pins the cap, Task 4 checks it in the browser.
- Printing from dark mode must be light, including the shadow. The existing "screen" link test and Task 1's key test cover it.

---

### Task 1: Colours

**Files:**
- Modify: `src/BuildingApp/wwwroot/app.css`, `src/BuildingApp/wwwroot/dark.css`
- Test: `tests/BuildingApp.Tests/ColourTests.cs`

**Interfaces:**
- Produces: the 22 colour tokens of the spec's colour table, `--color-accent-hover`, `--shadow-low` and the unchanged `--image-bg`. Each has a value in both files.

- [ ] **Step 1: Change `ColourTests` to the new design**

Value test: one `InlineData` per row of the spec's colour table, plus `("color-accent-hover", "#0057C4", "#0064E0")` and the existing `image-bg` row.

Text pairs (4.5): `color-text-primary`, `-secondary`, `-accent`, `-error`, `-success`, `-warning` each on `color-background-body` and `color-background-card`; `color-text-primary` and `-secondary` on `color-neutral`; `color-text-primary` on `color-accent-muted`; `color-on-accent` on `color-accent` and `color-accent-hover`; `color-on-X-muted` on `color-X-muted` for accent, error, success, warning.

Edge pairs (3): `color-border-control`, `color-accent`, `color-accent-hover`, `focus-outline-color`, `color-text-error` on body and card; `focus-outline-color` on `color-accent-muted` and `color-neutral`; `color-text-accent` on `color-neutral`.

Other assertions: the dark block contains `accent-color: var(--color-text-accent);`. The disabled button has `background: var(--color-neutral);` and `color: var(--color-text-secondary);`. In the scanner's sample strings, `var(--text)` and the like may stay; they are only samples.

- [ ] **Step 2: Run** `dotnet test --filter ColourTests`. Expected: FAIL, the new names are missing.

- [ ] **Step 3: Replace the properties and their uses**

Use the "Replaces" column. Where one old name has several new ones:

| Old use | New token |
|---|---|
| `--divider` in `.button:disabled` and `.balance .status.settled` | `--color-neutral` |
| `--divider` everywhere else | `--color-border` |
| `--primary` as background of `.button.primary` | `--color-accent` |
| `--primary` as text or `accent-color` | `--color-text-accent` |
| `--primary` on `--primary-soft` | `--color-on-accent-muted` |
| `--surface` as text of `.button.primary` | `--color-on-accent` |
| `--danger`, `--success`, `--warn` on their soft fill | `--color-on-*-muted` |

`--shadow-low`, light: `0 1px 1px rgb(0 0 0 / 4%), 0 2px 8px rgb(0 0 0 / 4%)`; dark: the same with `20%`. The segmented choice is restyled in Task 3; until then use `--color-accent` and `--color-on-accent` for its selected part. Update the file header comments to name the spec.

- [ ] **Step 4: Run** `dotnet test --filter ColourTests`. Expected: PASS. Then `grep -nE "var\(--(primary|surface|text|muted|bg|border|divider|danger|success|warn|focus)" -r src/BuildingApp/wwwroot src/BuildingApp/Components` finds nothing.

- [ ] **Step 5: Commit** `feat: Astryx colour tokens`

### Task 2: Sizes

**Files:**
- Modify: `src/BuildingApp/wwwroot/app.css`
- Test: `tests/BuildingApp.Tests/ColourTests.cs`, `LargeAmountTests.cs`, `PageHeaderTests.cs`

**Interfaces:**
- Consumes: the colour block of Task 1, which stays the first `:root` block.
- Produces: the second `:root` block with `--spacing-1`, `-2`, `-3`, `-4`, `-6`, `-8`; `--radius-inner`, `-element`, `-container`, `-full`; `--size-element`, `--size-touch`; `--text-heading-1-size`, `--text-heading-2-size`, `--text-body-size`, `--text-label-size`, `--text-supporting-size`, `--text-amount-size`. Values are in the spec's "Other tokens" table.

- [ ] **Step 1: Write the tests**

- New `Every_size_token_has_the_value_of_the_design` in `ColourTests`: one `InlineData` per token above, read from the second `:root` block.
- `Every_colour_has_a_dark_value_and_every_used_colour_is_defined`: used names are checked against both blocks; the light and dark key comparison stays on the first block.
- `LargeAmountTests`: the size becomes `font-size: min(var(--text-amount-size), 9.5vw);`. The `padding-inline: min(1rem, 5vw);` assertion stays.
- `PageHeaderTests`: `gap: var(--spacing-3);`, `row-gap: var(--spacing-1);`, `min-height` and `min-width: var(--size-touch);`. The `gap: 24px;` of a page with a back link stays in px.

- [ ] **Step 2: Run** `dotnet test --filter "ColourTests|LargeAmountTests|PageHeaderTests"`. Expected: FAIL.

- [ ] **Step 3: Add the block and replace the written values**

| Written now | Token |
|---|---|
| Margin, padding, gap of 0.25, 0.5, 0.75, 1, 1.5, 2 rem | the spacing token of that value |
| Radius 0.5 rem on buttons, inputs, file field | `--radius-element` |
| Radius 0.75 rem; also `.alert` | `--radius-container` |
| Radius 0.375 rem in `.segments button` | `--radius-element` (Task 3 sets the outer radius) |
| `min-height` 3 rem / 2.75 rem | `--size-element` / `--size-touch` |
| `h1` 1.125 rem 700 | `--text-heading-1-size`, 600 |
| `h2` and legends 0.9375 rem 700 | `--text-heading-2-size`, 600 |
| 0.8125 rem | `--text-label-size` |
| 0.875 rem / 0.75 rem | `--text-body-size` / `--text-supporting-size` |
| Amounts 1.375 rem 800 | `--text-amount-size`, 600 |

Not replaced: the 6 rem bottom space of `main`, 3.5 rem list rows, 1 rem input text, 1.25 rem check boxes, `min(1rem, 5vw)`, line height 1.8, and every px value.

- [ ] **Step 4: Run** the filter of Step 2. Expected: PASS.

- [ ] **Step 5: Commit** `feat: Astryx size tokens`

### Task 3: Parts

**Files:**
- Modify: `src/BuildingApp/wwwroot/app.css`, `src/BuildingApp/Components/Shared/UnitChip.razor`
- Create: `tests/BuildingApp.Tests/PartStyleTests.cs`
- Test: the resident screen tests that read the unit link

**Interfaces:**
- Consumes: tokens of Tasks 1 and 2.
- Produces: class `unit-chip` on the link of `UnitChip.razor`; the plain unit name does not get it.

- [ ] **Step 1: Write `PartStyleTests`**, with a `Rule(selector)` helper as in `BottomNavTests`

| Test | Asserts |
|---|---|
| `A_button_has_a_border_only_high_contrast_mode_shows` | `.button` has `border: 1px solid transparent;` |
| `Each_button_kind_has_its_fill` | primary `--color-accent` and `--color-on-accent`; secondary `--color-neutral` and `--color-text-primary`; danger `--color-error-muted` and `--color-on-error-muted` |
| `A_disabled_button_has_a_dashed_edge` | `.button:disabled` has `border: 1px dashed var(--color-border-control);` |
| `Hover_is_for_devices_that_hover_and_not_for_disabled_buttons` | every `:hover` in the file is inside `@media (hover: hover)`, and each on `.button` has `:not(:disabled)` |
| `The_selected_choice_has_a_ring` | `.segments button[aria-pressed="true"]` has `border-color: var(--color-text-accent);` and `background: var(--color-background-card);` |
| `A_balance_status_is_a_pill` | `.balance .status` has `width: fit-content;`, `max-width: 100%;`, `border-radius: var(--radius-full);` |
| `The_current_tab_is_drawn_without_height` | `.bottom-nav a[aria-current="page"]::before` has `position: absolute;` and `inset: 4px 2px;` |
| `The_unit_chip_is_drawn_inside_its_link` | `.unit-chip::before` has `position: absolute;` and `inset-block: 0.5rem;` |
| `There_is_one_bold_weight` | outside `@font-face`, the file has no `font-weight: 700` or `800`; `strong` has `font-weight: 600;` |

Add to a resident home test: with several units the link has class `unit-chip`; with one unit the page has no `unit-chip`.

- [ ] **Step 2: Run** `dotnet test --filter "PartStyleTests|ResidentHomeTests"`. Expected: FAIL.

- [ ] **Step 3: Restyle the parts** as the spec's "Parts" table says

- Buttons: weight 500. Hover: primary `--color-accent-hover`; the other two `color-mix(in srgb, <their fill>, var(--color-text-primary) 8%)`. The same mix at 4% on the card colour for `a.list-row`. `:active` uses the hover fill.
- Segments: track `--color-neutral`, no outer edge, padding 2 px, outer radius `calc(var(--radius-element) + 2px)`. Every segment has a 1 px transparent border, so selecting one moves nothing. Unselected text `--color-text-secondary`, selected `--color-text-primary` and 600.
- Any radio-based choice (`.choice`) is unchanged; only `.segments` is a segmented choice.
- Status colours: `--color-on-error-muted`, `--color-on-success-muted`, `--color-text-secondary` on `--color-neutral`.
- `.alert.warning` loses its border.
- `.deficit` on the fund card: the same red pill as `.balance .status.owes`.
- Bold text is 600 everywhere: `strong`, `.card dd`, `.holder`, `.status`, the current tab.
- `.unit-chip`: tint on `::before`, drawn like the current tab and 28 px high; `--color-accent-muted`, `--color-on-accent-muted`, `--radius-full`, side padding `--spacing-3`, no underline. It keeps the 44 px of a header link.
- Current tab: `position: relative; isolation: isolate;` on the link, fill on `::before` with `z-index: -1` and `--radius-element`. The link keeps its padding and 56 px.
- `.card.balance` and `.card.fund` get `--shadow-low`.
- Focus: 2 px `--focus-outline-color`, offset 2 px as today.

- [ ] **Step 4: Run** the filter of Step 2, then `dotnet test --filter BottomNavTests`. Expected: PASS.

- [ ] **Step 5: Commit** `feat: Astryx look for buttons, choices, status, alerts and navigation`

### Task 4: Whole-app check and documentation

**Files:**
- Modify: `CLAUDE.md` (the paragraph on colours), `src/BuildingApp/wwwroot/app.css` only for faults found here

- [ ] **Step 1: Update the `CLAUDE.md` paragraph**: tokens have Astryx's names; colours are in the first block of `app.css` and in `dark.css`, sizes in the second block of `app.css`; source is the spec.

- [ ] **Step 2: Run** `dotnet build` and `dotnet test`. Expected: no warnings that are new, all tests pass. Also `python scripts/check_squad.py`, because `CLAUDE.md` changed. Expected: pass.

- [ ] **Step 3: Look at every page in a browser** with a temporary data folder and invented data (setting `DataFolder`; never `src/BuildingApp/data`, which holds real records). Light and dark, at 390 px and 320 px, 100% and 200% text. Include a 12-digit balance, five manager tabs, a long page title with a back link, a disabled button, an error form and high contrast mode. Expected: no sideways scrolling, no split word or number, nothing in the old style.

- [ ] **Step 4: Print preview of a page in dark mode.** Expected: light.

- [ ] **Step 5: Commit** `docs: name the Astryx tokens in CLAUDE.md`, with any fixes from Step 3 in their own commit.

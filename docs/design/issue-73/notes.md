# The Astryx look (issue #73)

**Status: approved by the user on 2026-12-30.**

- Penpot file: `version-1`
- Penpot page: `issue-73`. New library colours are under `astryx / light` and `astryx / dark`. The older colours, components and pages are unchanged.
- Colour values, sizes and the look of each part come from `docs/superpowers/specs/2026-12-30-astryx-look-design.md` (called "the design document" here). This file does not repeat the colour table.
- All names, numbers and amounts on the boards are invented.

## What changes

Only the look. Wording, page structure, order, links and behaviour stay as built. Where a board and the built page differ in wording or order, the built page is right.

The choice of light, dark or device setting works as in `docs/design/issue-33/notes.md`. Printing stays light.

## Parts

Boards `parts / light` and `parts / dark` show every part. Sizes are at 100% text.

| Part | Look |
|---|---|
| Primary button | `color-accent` fill, `color-on-accent` text, weight 500, 8 px corners, 48 px high, no visible outline |
| Secondary button | `color-neutral` fill, `color-text-primary` text |
| Danger button | `color-error-muted` fill, `color-on-error-muted` text |
| Hover and press | Primary: `#0057C4` light, `#0064E0` dark. Secondary: `#C8D1D6` light, `#47484A` dark. Danger: `#E6C2C9` light, `#5F343C` dark. Row that is a link: `#F5F6F6` light, `#27272A` dark. Only the fill changes. The last three are the fill with 8% (row: 4%) of the text colour mixed in |
| Disabled button | `color-neutral` fill, `color-text-secondary` text, 1 px dashed `color-border-control` edge. Not faded. Hover changes nothing |
| Keyboard focus | 2 px ring in `focus-outline-color`, 2 px away from the control |
| Input, select | `color-background-card` fill, 1 px `color-border-control` edge, 8 px corners, 48 px high, text 16 px. Label above (14 px, weight 500), help or error below (12 px) |
| Input with an error | 2 px `color-text-error` edge and the message in the same colour |
| File field | As the input, with a dashed edge and text in `color-text-accent`. Error: solid 2 px red edge and message |
| Check box, radio choice | The browser's own control, 20 px, in `color-text-accent`. The whole 44 px row is the target. This stays a list of radio buttons; it does not become a segmented choice |
| Segmented choice | `color-neutral` track, 10 px corners, 2 px padding, no edge. Parts 44 px high. Not selected: `color-text-secondary`, weight 500. Selected: card colour, primary text, weight 600, 1 px `color-text-accent` ring, 8 px corners. The appearance choice keeps its `✓` |
| Balance status | Pill as wide as its word, side padding 12 px, weight 600. Red `بدهکار`, green `بستانکار`, grey `تسویه` |
| Deficit in the fund (`کسری`) | The same red pill (not drawn on a board) |
| Alert | 12 px corners, tinted fill, no edge. Error, success, warning, info. The text of info is `color-text-primary` |
| Card | 12 px corners, 1 px `color-border` edge. Balance and fund cards also have `shadow-low` |
| List row | As the card, at least 56 px high, no shadow. Title weight 600, details 12 px secondary |
| Unit chip | When it opens the unit list: a blue tinted pill 28 px high, drawn inside a link 44 px high, with `▾` as now, no underline. With one unit: plain text, weight 500 |
| Header | Title 20 px, weight 600. `حساب` and `→ بازگشت` keep their underline, colour `color-text-accent` |
| Bottom navigation | Card colour, 1 px top line, rows 56 px. Current tab: rounded `color-accent-muted` area, `color-on-accent-muted` text, weight 600. The area is 4 px from the top and bottom of the cell and 2 px from its sides |
| Emphasis | Everything that is bold today (amounts, row titles, values in cards, current tab, status) has weight 600, so there is one bold weight |
| Parts of a card | Section title 17 px, weight 600. Labels 12 px secondary, values weight 600. Balance title: 14 px, weight 500, secondary |
| Legend in a card (`واحد ۳` on opening balances) | 17 px, weight 600, in the card's top edge as now |

## Screens on the boards

All are 390 px wide, one board in light and one in dark, named `<role> / <screen> / <state> / light` or `/ dark`. From top to bottom:

| Board | Content |
|---|---|
| `all / sign in / empty` | Centred title and help, phone, password, primary `ورود`, help line. No navigation |
| `resident / home / filled` | Header with title, unit chip, `حساب`. Two balance cards with amount and pill. Payment card. Section title and two share rows. Navigation, `خانه` current |
| `resident / my account / filled monthly` | Header. Two-part choice, `ماهانه` selected. Balance card. Order note. Rows with title and amount, date and total, a line, then `مانده` with its value in red. The payment amount is green |
| `resident / building / filled` | Header. Fund card with three facts. Month select and secondary button. Month total card. A row that opens a bill (blue `دیدن قبض ‹`) and one without a bill |
| `all / account menu / resident` | Back header. Facts card. Secondary `تغییر رمز عبور`. Three-part appearance choice with help. Danger `خروج از حساب`, 24 px lower. The light board has `مثل گوشی` selected, the dark one `تیره` |
| `manager / overview / filled` | Header. Primary and secondary button side by side. Fund card. Unpaid expenses with their sum, two rows. Three unit cards (a real page has all units). Five tabs, `نمای کلی` current |
| `manager / expenses / filled` | Header. Primary button. Month select and secondary button. Rows: unpaid, paid, one unit with a description, cancelled with `✕` |
| `manager / expenses / form error` | Back header. Error alert. Select, amount and date with a 2 px red edge and a message. Two radio choices, description, check box, file field, primary and secondary button |
| `manager / expenses / detail paid with bill` | Back header. Success alert. Facts card. Bill card with buttons and file field. Secondary button, then `اصلاح` (secondary) beside `لغو هزینه` (danger). Shares card with lines between units (three units drawn) |
| `manager / units / detail filled` | Back header. Weight form, number form, owner card and tenant card with four secondary buttons each, former holders |
| `manager / expenses / cancel confirm` | Back header. Warning alert with two paragraphs. Facts card. Danger `بله، لغو شود`, then secondary `انصراف` |

Large text, 320 px wide at 200% text, light only:

| Board | Shows |
|---|---|
| `resident / home / 12-digit balance / 320 200% / light` | Title and chip on one row, `حساب` below at the far left. 12-digit amounts whole at 30.4 px, `ریال` under them, pill under that. Share rows with the amount below, at the left. Three tabs on one row |
| `manager / overview / five tabs / 320 200% / light` | Buttons one above the other. 12-digit fund and unit balance. Tabs in two rows, three and two |
| `manager / opening balances / long title and back link / 320 200% / light` | Back link alone on its row, title below at the far left on two lines, broken between words. The top part of the page only |

## Remaining screens

They have no board. Each uses only the parts above.

| Screen | Parts |
|---|---|
| Change password | Back header, alert (error, success), inputs with help and error, primary button |
| Not found, error page | Back header (not found), centred text, secondary button |
| Resident: unit switcher | Back header, cards with facts and coloured balances, primary button for the current unit, secondary for the others |
| Resident and manager: bill | Back header, facts card, image on its own background, primary button; error alert |
| Manager: new and corrected expense | As the expense form board; info alert and secondary `انصراف` on a correction |
| Manager: payments list | As the expense list, with a month total card |
| Manager: payment form, correct payment | Back header, alerts, selects, radio choice, inputs, primary and secondary button. The save buttons are disabled when the unit has no owner |
| Manager: payment detail, cancel payment | As the expense detail and the cancel board |
| Manager: units list | Header, primary button, success alert, rows with the action `ویرایش ‹` in blue, missing owner in `color-text-warning`, five tabs |
| Manager: new unit, add owner, add tenant, edit person, set password | Back header, alerts, inputs, person card, primary button; add tenant has a check page with cards |
| Manager: change and correct owner or tenant | Back header, alerts, facts and consequence cards, inputs, check box, primary, secondary and danger buttons |
| Manager: settings | Header, info alert, four rows with the action `باز کردن ‹`, five tabs |
| Manager: categories, rename category | Back header, alerts, input, buttons, rows with the action `تغییر نام ‹` |
| Manager: opening balances | Back header, alerts, input, one card for each unit with a legend, inputs and selects, primary button |
| Manager: payment instructions | Back header, alerts, text area (as an input), inputs, primary button |
| Manager: backup | Back header, alerts, card, primary and secondary button, disabled `در حال آماده‌سازی…` |

## States

No state is added or removed.

| State | Look |
|---|---|
| Empty | Centred text in `color-text-secondary` on the page background, as now, with the page's usual buttons |
| Error, page not loaded | Error alert and a `تلاش دوباره` button |
| Error, form | Error alert, then a red edge and message on each wrong field |
| Loading | Pages render on the server, so only upload and backup have it: card with the browser's progress bar in `color-text-accent`, and the disabled button |
| Filled | As on the boards |
| Success | Green alert with `✓` |

## User flow

No flow changes. The flows of `docs/design/issue-22/notes.md` and its later issues apply.

## Large text

The rules of issues 64, 67, 69 and 71 stay. The bigger title and the chip padding were measured in Penpot with Vazirmatn. Row width at 320 px and 200% text is 288 px, card content 254 px.

| Case | Needed | Room | Result |
|---|---|---|---|
| 12-digit amount, widest (all fours), 30.4 px | 240 | 254 | Whole |
| The same at 390 px (37 px text) | 292 | 310 | Whole |
| The same with `ریال`, 320 px, 100% text | 235 | 254 | One line, as now |
| 12-digit sum in the overview section title, 34 px | 268 | 288 | Whole |
| 12-digit amount in a row, 28 px | 221 | 254 | Whole |
| Longest title word, `پشتیبان‌گیری`, 40 px | 208 | 288 | Whole, under the back link |
| Widest tab, `پرداخت‌ها`, weight 600 | 98 | 102.7 tinted area | Whole, three tabs then two |

Changes against the table in issue 67, at 320 px and 200% text:

- `ساختمان` with a one-digit unit chip: the chip now moves to the second row with `حساب`, because the title and the chip are wider. Before, the chip fitted beside the title.
- `پرداخت‌ها` and `حساب` share a row.
- Beside a back link there are 142 px. `مستأجر` still fits there. `مانده‌های`, `دسته‌های` and `پشتیبان‌گیری` go under the link, as before.

The two- and three-part choices are stacked one part per line at this size, as now; each part keeps its own ring when selected.

As now, the card number on the payment card wraps at 200% text, one group of four digits per line. No group is split.

## Accessibility

- **Keyboard:** order and keys are unchanged. The ring has 2 px of space around the control, also around a button without an outline.
- **Labels and screen readers:** unchanged. The current tab keeps `aria-current`, the choices keep `aria-pressed`.
- **Not by colour alone:** the selected choice has a ring and bold text (and `✓` for the appearance). A disabled button has a dashed edge and paler text. Status has its word. Errors have a thicker edge and a message.
- **High contrast mode of Windows:** fills disappear there, so every button has a transparent 1 px border that this mode draws.
- **Touch:** buttons and inputs 48 px, links, chip and choices 44 px, tabs 56 px.
- **Small screens:** one column, no sideways scrolling at 320, 360 and 390 px with 200% text.

### Contrast

Computed with the WCAG formula. All colour pairs of the design document pass. The lowest values, and the pairs added here:

| Pair | Light | Dark | Needed |
|---|---|---|---|
| Unit chip and current tab text on their tint | 4.64 | 5.67 | 4.5 |
| Primary button text | 5.39 | 4.70 | 4.5 |
| Link on the page | 4.88 | 6.73 | 4.5 |
| Secondary text on grey (disabled, not selected, `تسویه`) | 5.82 | 5.44 | 4.5 |
| Secondary button text, hover | 12.11 | 7.04 | 4.5 |
| Danger button text, hover | 6.95 | 6.03 | 4.5 |
| Link or accent text on a row, hover | 4.97 | 5.31 | 4.5 |
| Input edge on the page / on a card | 3.03 / 3.35 | 4.01 / 3.50 | 3 |
| Primary button fill on hover, on the page / on a card | 6.02 / 6.64 | 3.50 / 3.05 | 3 |
| Ring of the selected part against the grey track | 4.07 | 4.00 | 3 |
| Focus ring on the page / on a card | 4.88 / 5.39 | 6.73 / 5.86 | 3 |

Below 3:1:

| Pair | Light | Dark | Judgement |
|---|---|---|---|
| Secondary button fill against the page / a card | 1.20 / 1.32 | 1.68 / 1.46 | The design document removes the outline. The button is recognised by its text (14.19 and 8.63) and shape. WCAG 1.4.11 does not ask for an edge when the text identifies the button. See decision 1 |
| Danger button fill against the page / a card | 1.26 / 1.39 | 1.51 / 1.31 | The same |
| Dashed edge against the grey inside the disabled button | 2.53 | 2.39 | It passes against the page and the card outside. Disabled controls are exempt |
| Card edges, tints | about 1.3 | about 1.3 | Decoration, as before |

## Acceptance criteria that need a reading

- **3, control edges at least 3:1.** Secondary and danger buttons have no edge, by the design document. The criterion is read as: every edge that is drawn is at least 3:1 against what is outside it.
- **7, large text.** Checked by measured widths and drawn boards, not in a browser. The tester confirms it in a browser.

## Differences from the approved sample

- The sample shows `حساب` on the expense form as a two-part choice. The built page has radio buttons, and structure must not change, so they stay.
- The sample shows no underline on links and no `▾` on the chip. Both exist in the app and stay.
- The space between cards stays 16 px.

## Differences from the implementation plan

These notes win over the plan.

- `.deficit` is a pill like the balance status, not a strip with 8 px corners.
- The tint of the unit chip is 28 px high inside the 44 px link, drawn like the current tab (`::before`), with `inset-block: 0.5rem`.
- The tint of the current tab has `inset: 4px 2px`, not `4px`. With 4 px at the sides, `پرداخت‌ها` touches the edge of the tint at 320 px and 200% text.
- Weights 700 and 800 become 600 everywhere, also where the plan does not name them (`strong`, `.card dd`, `.holder`, `.status`, current tab).

## What to test

1. Every screen in both tables, light and dark, at 390 and 320 px: no teal, no outlined button, no full-width status strip.
2. Disabled and secondary button side by side (payment form of a unit without an owner; backup): clearly different, also in greyscale. Pointing at the disabled one changes nothing.
3. The selected part of a choice is clear in greyscale. Selecting another part moves nothing.
4. 200% text at 320, 360 and 390 px: the cases in "Large text", including 444,444,444,444 rials, five tabs with each one current, and a long title with a back link. `scrollWidth` equals `clientWidth`.
5. Height of buttons and inputs at least 48 px; chip, links and choices at least 44 px.
6. Focus ring visible on every kind of control, also on the current tab and the selected part.
7. The three appearance choices, a live change of the device setting, and print preview from dark mode (light, without a dark shadow).
8. High contrast mode: every button has a visible edge.

## Decisions to check

1. Secondary and danger buttons have no edge and stand out little from the page, mostly in light mode. That is what the design document decides.
2. The unit chip looks 28 px high, as in the sample, but the tap area is 44 px.
3. One bold weight, 600, everywhere.
4. `کسری` on the fund card is a red pill.
5. Links keep their underline.
6. Radio buttons on the forms stay radio buttons.

## Limits of the boards

- Penpot draws longer dashes than a browser does for a 1 px dashed edge.
- The separator in amounts is drawn by the font; the app keeps `٬`.
- Select arrow, check boxes and radio buttons are the browser's own and look a little different on each device.
- The navigation is drawn at the end of the page; in the app it is fixed to the bottom of the screen.
- The boards have no prototype links.

# Dark mode (issue #29)

Penpot file: `New File 1`. Page: `issue-29`. The light design (page `issue-22`, `docs/design/issue-22/notes.md`) is unchanged and stays the source for layout, wording and behaviour.

All names, numbers and amounts on the boards are invented.

## Behaviour

- The app follows the device's light or dark setting (`prefers-color-scheme`). There is no switch in the app and nothing is stored: no setting, cookie or database field.
- Changing the device setting while a page is open recolours it at once, without a reload, and keeps what is typed in forms.
- A device with no preference gets the light design.
- Only colours change. Layout, sizes, fonts, wording, order and behaviour are the same.
- Printing stays light.

## Colour table

Every colour of the light design has one dark value. All screens use the same custom properties. The same table is on the board `colours / table`, and the dark values are library colours `dark/<name>` in the Penpot file.

| CSS custom property | Light | Dark | Use |
|---|---|---|---|
| `--bg` | `#F4F6F5` | `#111615` | Page background |
| `--surface` | `#FFFFFF` | `#1A2120` | Cards, header, bottom navigation, inputs, outline buttons, skip link; text and check mark on primary fills |
| `--text` | `#17211F` | `#E6EDEB` | Body text, titles, amounts |
| `--muted` | `#55615E` | `#A7B5B1` | Secondary text, help, placeholder, inactive tab, settled (`تسویه`), disabled button text |
| `--border` | `#7F8C89` | `#71817D` | Edges of inputs, checkbox, file field, account button, empty-state box |
| `--divider` | `#DDE3E1` | `#2F3A38` | Card and row edges, navigation top line, disabled button fill, progress track, bill placeholder |
| `--primary` | `#0F6B66` | `#5CC4BB` | Links, primary button fill, secondary button, current tab, selected segment, progress bar |
| `--primary-soft` | `#E3F2F0` | `#173532` | Current tab, unit chip, info alert |
| `--danger` | `#B3261E` | `#FF9E94` | Errors, debt (`بدهکار`), cancelled, danger button |
| `--danger-soft` | `#FCEBEA` | `#3B1F1D` | Error alert, debt strip |
| `--success` | `#1B6B37` | `#7FD195` | Success, credit (`بستانکار`), payment amounts, paid |
| `--success-soft` | `#E7F4EA` | `#17301F` | Success alert, credit strip |
| `--warn` | `#7A5200` | `#EBC15C` | Unpaid (`پرداخت‌نشده`), warning alert |
| `--warn-soft` | `#FFF3D6` | `#33290F` | Warning alert background |
| `--focus` | `#1F5FD0` | `#8AB4FF` | Keyboard focus ring |
| `--image-bg` (new) | `transparent` | `#FFFFFF` | Behind bill images only, so a transparent scan with black text stays readable |

## Mapping to `app.css`

All colours in `app.css` are already custom properties on `:root`, so no rule needs a new colour.

1. Keep the `:root` block as it is, including `color-scheme: light`. Add `--warn: #7A5200;`, `--warn-soft: #FFF3D6;` (in the design, not yet in the file) and `--image-bg: transparent;`.
2. Add one block after it. It is the only place the dark values are written.

```css
@media screen and (prefers-color-scheme: dark) {
    :root {
        color-scheme: dark;
        --bg: #111615;
        --surface: #1A2120;
        --text: #E6EDEB;
        --muted: #A7B5B1;
        --border: #71817D;
        --divider: #2F3A38;
        --primary: #5CC4BB;
        --primary-soft: #173532;
        --danger: #FF9E94;
        --danger-soft: #3B1F1D;
        --success: #7FD195;
        --success-soft: #17301F;
        --warn: #EBC15C;
        --warn-soft: #33290F;
        --focus: #8AB4FF;
        --image-bg: #FFFFFF;
        accent-color: var(--primary);
    }
}
```

3. In `App.razor`, add `<meta name="color-scheme" content="light dark" />` in the head, so a dark device does not flash a white page before the stylesheet loads.
4. `color-scheme: dark` makes native parts follow: select list, checkbox and radio, file button, scrollbar, autofill. `accent-color` is inside the dark block only, so the light app is unchanged.
5. `.button.primary` keeps `color: var(--surface)`. In dark this is dark text on a light teal fill. Do not replace it with white (2.1:1 on `#5CC4BB`).
6. Rules added later (disabled button, info and warning alerts, balance strips, segmented choice, progress, bill image) must use these properties, never a literal colour. Bill image: `background: var(--image-bg)`. No filter or inversion on uploaded images.

## Boards on page `issue-29`

Each board is a copy of the `issue-22` board of the same name with ` / dark` added, in the dark colours, with the same positions and wording. They are static copies: no flex layout and no prototype links.

### Colour table and components

- `colours / table`: the table above with swatches, and a focus ring example on a primary button.
- Headers: `header/main`, `header/back`.
- Bottom navigations: resident `home`, `account`, `building`; manager `overview`, `expenses`, `payments`, `units`, `settings`. Surface bar; current tab `primary` bold on `primary-soft`; others `muted`.
- Buttons: `primary` (teal fill, dark text), `secondary` (surface, teal edge and text), `danger` (surface, red edge and text), `disabled` (grey `divider` fill, `muted` text, no teal).
- Inputs: `default` (1 px `border`), `error` (2 px `danger` edge and red message), `checkbox` off and on, `file-input`.
- Alerts: `error`, `success`, `info`, `warning`, each with its tint, a 1 px edge and text of the matching colour.
- `balance-card`, `list-row`, `unit-row`, `progress`, `empty-state`.

### Screens and states

| Board (without ` / dark`) | What it shows in dark | State |
|---|---|---|
| `all / sign in / error missing fields` | Both fields with red edge and message | error |
| `all / sign in / error wrong password` | Red alert, phone kept | error |
| `all / account menu / manager who is also resident` | Facts card; primary, secondary and danger buttons | filled |
| `all / change password / error` | Error summary and field messages | error |
| `all / change password / success` | Green alert starting with `✓` | success |
| `all / not found / error` | Message and way back | error |
| `resident / home / filled owner-occupied` | Red `بدهکار` and green `بستانکار` strips, payment card, share rows, navigation | filled |
| `resident / home / empty` | No shares, payment instructions not entered (info alert), `تسویه` in grey | empty |
| `resident / unit switcher / filled` | Red and green balance text on cards | filled |
| `resident / my account / filled monthly` | Segmented choice, green payment amounts, running balance | filled |
| `resident / building / filled with one-unit expense` | Fund card, month select, expense rows | filled |
| `resident / bill / filled` | Facts, bill image placeholder, download button. A real image shows unaltered | filled |
| `manager / overview / filled` | Fund, unpaid in amber, unit rows | filled |
| `manager / overview / empty` | Setup steps | empty |
| `manager / expenses / filled` | Paid green, unpaid amber, `✕ لغوشده` red | filled |
| `manager / expenses / empty` | Empty-state box | empty |
| `manager / expenses / form error` | Summary, field errors, selects, segmented choices, checkbox, file field | error |
| `manager / expenses / form loading upload` | Progress bar and disabled button | loading |
| `manager / expenses / detail paid with bill` | Success alert, facts, secondary and danger buttons, unit shares | filled, success |
| `manager / expenses / detail cancelled` | Amber warning alert | cancelled |
| `manager / expenses / cancel confirm` | Warning and confirm buttons | confirm |
| `manager / units / filled` | Unit list | filled |
| `manager / settings / filled` | Four setting rows | filled |
| `manager / settings / opening balances filled` | Success and info alerts, inputs and selects inside cards | filled |
| `manager / settings / backup filled` | Backup ready | filled |
| `manager / settings / backup error` | Error alert | error |

Screens not drawn (the rest of the 93) use the same parts and the same properties; nothing on them needs another colour.

## User flow

There is no new flow. The person sets light or dark on the phone or computer; every page, including sign in, follows. The flows in `docs/design/issue-22/notes.md` are unchanged.

## Contrast

Computed with the WCAG 2.x relative luminance formula. Text needs 4.5:1 (3:1 if large), control edges and graphics need 3:1.

### Text

| Text on background | Where | Light | Dark |
|---|---|---|---|
| text on surface | cards, header | 16.49 | 13.79 |
| text on bg | page | 15.19 | 15.38 |
| text on primary-soft | info alert | 14.31 | 11.11 |
| muted on surface | help in cards, inactive tab | 6.45 | 7.71 |
| muted on bg | help on page | 5.94 | 8.60 |
| muted on divider | disabled button, bill placeholder | 4.96 | 5.54 |
| primary on surface | secondary button, back link | 6.33 | 7.85 |
| primary on bg | links | 5.84 | 8.76 |
| primary on primary-soft | current tab, unit chip | 5.50 | 6.33 |
| surface on primary | primary button, selected segment, check mark | 6.33 | 7.85 |
| danger on surface | danger button, debt text | 6.54 | 8.24 |
| danger on bg | field errors | 6.02 | 9.20 |
| danger on danger-soft | error alert, debt strip | 5.67 | 7.55 |
| success on surface | credit, paid | 6.55 | 8.93 |
| success on bg | success text on page | 6.04 | 9.97 |
| success on success-soft | success alert, credit strip | 5.78 | 7.75 |
| warn on surface | unpaid | 6.92 | 9.60 |
| warn on bg | warning text on page | 6.38 | 10.71 |
| warn on warn-soft | warning alert | 6.28 | 8.41 |

All text pairs pass in both modes.

### Control edges and graphics

| Pair | Light | Dark |
|---|---|---|
| border against surface | 3.49 | 4.01 |
| border against bg | 3.22 | 4.47 |
| primary edge against surface / bg | 6.33 / 5.84 | 7.85 / 8.76 |
| danger edge against surface / bg | 6.54 / 6.02 | 8.24 / 9.20 |
| progress bar (primary) against track (divider) | 4.87 | 5.65 |
| focus against surface | 5.82 | 7.84 |
| focus against bg | 5.37 | 8.75 |
| focus against primary-soft | 5.05 | 6.32 |

All pass in both modes.

### Below 3:1, not required, unchanged from light

| Pair | Light | Dark | Why it is not a failure |
|---|---|---|---|
| divider against surface / bg | 1.30 / 1.20 | 1.39 / 1.55 | Card and row edges are decoration; a linked row is recognised by its text |
| surface against bg | 1.09 | 1.12 | Area tint, not a control edge |
| primary-soft against surface | 1.15 | 1.24 | The current tab is also bold, teal and marked `aria-current` |
| disabled fill (divider) against bg | 1.20 | 1.55 | Disabled controls are exempt |

No text or control-edge pair of the light design fails.

## Meaning without colour

| State | Sign besides colour |
|---|---|
| Debt, credit, settled | The words `بدهکار`, `بستانکار`, `تسویه` |
| Paid, unpaid, cancelled | The words `پرداخت‌شده`, `پرداخت‌نشده`, `✕ لغوشده` |
| Error | Message text; 2 px edge on the field |
| Success | `✓` and message text |
| Warning | Message text that says what happened or will happen |
| Disabled | Filled grey without an edge, wording such as `در حال ذخیره…`, `disabled` attribute |
| Current tab | Filled background, bold, `aria-current="page"` |
| Selected segment, checkbox | Filled against outline; `✓`; native radio and checkbox semantics |

## Accessibility

- **Keyboard:** unchanged. The focus ring stays 2 px with 2 px offset, `#8AB4FF` in dark.
- **Labels:** unchanged; no new control.
- **Small screens:** unchanged; only colours differ.
- **High contrast / forced colours:** the browser replaces the colours in both modes; nothing extra is designed.

## Test points

1. With the device in light mode every page looks as before.
2. With the device in dark mode: sign in, account menu, change password (error and success), not found and each built page use only the dark values; no white panel or white native control. The only white area is behind a bill image.
3. Switching the device setting with a half-filled form recolours it and keeps the input.
4. The app has no theme control and sets no theme cookie.
5. Tab through a page in both modes: the focus ring is visible on links, buttons and inputs.
6. Autofilled sign-in fields are readable in dark.
7. Print preview in dark mode shows the light colours.

## Decisions to check

1. The dark palette: dark green-grey backgrounds (not pure black) and a lighter teal as primary.
2. Primary buttons have dark text on light teal in dark mode, not white text.
3. Bill images are not dimmed or inverted and get a white backing in dark mode.
4. Printing stays light.
5. Checkboxes and radio buttons take the teal accent in dark mode only; in light the built app keeps the browser's default.
6. Representative boards only (26 screens and 28 components), static copies without prototype links.

# Light and dark switch (issue #33)

Penpot file: `New File 1`. Page: `issue-33`. Pages `issue-22` (light) and `issue-29` (dark) are unchanged and stay the source for every other screen and for the colour values.

All names and numbers on the boards are invented.

## What changes

One new part on the account menu (`/account`): a choice of appearance with three options. Nothing else moves or changes wording. The choice applies to every page, including sign in, and is remembered on the device.

## Strings

| Where | Persian | Meaning |
|---|---|---|
| Group name (legend) | `ظاهر برنامه` | App appearance |
| Option, value `system` (default) | `مثل گوشی` | Like the phone |
| Option, value `light` | `روشن` | Light |
| Option, value `dark` | `تیره` | Dark |
| Help under the options | `این انتخاب فقط روی همین دستگاه ذخیره می‌شود.` | This choice is saved on this device only |

The active option shows `✓ ` before its word, for example `✓ مثل گوشی`. The `✓` is decoration: draw it with CSS or mark it `aria-hidden="true"`, so the button's spoken name is only the word.

`ظاهر` is used and not `نما`, because `نما` already means the manager and resident views on the same screen.

## Screen: account menu

One column, 16 px side padding, top to bottom:

1. Header (back): `→ بازگشت`, title `حساب کاربری`.
2. Facts card (phone, role), as now. The boards also show the name, as in the approved `issue-22` board; this issue does not add or remove any fact.
3. View switch (primary button), only for a manager who is also a resident: `رفتن به نمای واحد من` or `رفتن به نمای مدیر`.
4. `تغییر رمز عبور` (secondary).
5. **Appearance (new):** legend (13 px, medium), the three options, help line (12 px, muted).
6. `خروج از حساب` (danger), with 24 px above it.

There is no bottom navigation on this screen.

### The three options

The same look as the segmented choice `ماهانه / عمرانی`: one box with a 1 px `--primary` edge on `--surface`, 10 px radius, 4 px inner space, three equal parts 44 px high. From right to left: `مثل گوشی`, `روشن`, `تیره`.

| Part | Fill | Text |
|---|---|---|
| Active | `--primary` | `--surface`, bold, with `✓` |
| Not active | none | `--primary`, medium |

## States

| State | What shows |
|---|---|
| Filled, no choice made (the "empty" case) | `مثل گوشی` is active. The colours follow the device, as today |
| Filled, `روشن` | Light colours on any device |
| Filled, `تیره` | Dark colours on any device |
| Loading | None. A normal page post; the browser shows its own progress |
| Error: form refused (missing or old antiforgery token) | The existing Persian status page. The choice is not changed |
| Error: signed out in the meantime | The sign-in page, as for any signed-in page. The choice is not changed |
| Unreadable or unknown cookie value | Treated as no choice. No message |

There is no success message: the page redraws with the `✓` on the chosen option.

## Boards on page `issue-33`

All are 360 x 800. Names start with `all / account menu /`. "Light screen" and "dark screen" say which colours the board is drawn in.

| Board (after the prefix) | Device setting it stands for |
|---|---|
| `resident / light screen / choice system` | light |
| `resident / light screen / choice light` | any |
| `resident / dark screen / choice system` | dark |
| `resident / dark screen / choice dark` | any |
| `manager who is also resident / light screen / choice system` | light |
| `manager who is also resident / light screen / choice light` | any |
| `manager who is also resident / dark screen / choice system` | dark |
| `manager who is also resident / dark screen / choice dark` | any |
| `resident / dark screen / choice dark / keyboard focus` | focus ring on the `تیره` option |

A manager who is not a resident sees the resident layout with the manager's facts; no separate board.

The boards are static, without prototype links. The image export used while designing drew Persian letters as boxes (it does the same for the approved `issue-22` boards), so wording was checked from the text content and layout from the images.

## User flow

1. Open the account menu (`حساب` in the header).
2. Press one of the three options. There is no separate save button.
3. The form posts, the server sets or removes the cookie and redirects back to the account menu (keeping `?view=resident` when present).
4. The menu shows in the chosen colours with the `✓` on the choice. Every later page uses it, also after sign out and after the browser is closed.

Pressing the active option again does the same and changes nothing visible.

## How the choice is applied

This is the proposed way; what must hold is listed under "Test points".

### Form

One plain form (not enhanced, so the whole document is redrawn), with antiforgery and its own form name, holding three `<button type="submit" name="theme" value="system|light|dark">`. No script.

```html
<form method="post">  <!-- plus @formname and <AntiforgeryToken /> -->
    <fieldset aria-describedby="theme-help">
        <legend>ظاهر برنامه</legend>
        <button type="submit" name="theme" value="system" aria-pressed="true">مثل گوشی</button>
        <button type="submit" name="theme" value="light" aria-pressed="false">روشن</button>
        <button type="submit" name="theme" value="dark" aria-pressed="false">تیره</button>
    </fieldset>
    <p id="theme-help" class="field-help">این انتخاب فقط روی همین دستگاه ذخیره می‌شود.</p>
</form>
```

The page now has two forms (appearance and sign out). The current `form + form` margin should give the 24 px above sign out, not add to it.

### Cookie

| Property | Value |
|---|---|
| Name | `theme` |
| Values | `light` or `dark`. Choosing `مثل گوشی` deletes the cookie |
| Lifetime | 400 days from the last choice (the longest browsers keep) |
| Flags | `Path` = the app's base path, `SameSite=Lax`, `HttpOnly`, `Secure` when the request is HTTPS |

The cookie belongs to the browser, not the account. Sign out keeps it. Two people sharing a browser share it. Nothing is stored in the database.

### CSS

Move the dark values out of the `@media` block in `app.css` into `dark.css` (one `:root` block with `color-scheme: dark`, the dark properties and `accent-color`). The server reads the cookie on each request and writes the head accordingly:

| Cookie | `<meta name="color-scheme">` | Link to `dark.css`, after `app.css` |
|---|---|---|
| none | `light dark` | `<link rel="stylesheet" media="screen and (prefers-color-scheme: dark)" …>` |
| `light` | `light` | no link |
| `dark` | `dark` | `<link rel="stylesheet" media="screen" …>` |

The dark values stay written in one place, printing stays light because both links are for `screen` only, and "follow" still recolours at once when the device setting changes. `ColourTests` expects the dark block inside `app.css`, so its dark-block tests need to be updated with this.

## Accessibility

- **Keyboard:** the three options are native buttons in the tab order after `تغییر رمز عبور` and before `خروج از حساب`, in the order `مثل گوشی`, `روشن`, `تیره` (right to left). Enter or Space chooses. Arrow keys do nothing: these are buttons, not radio buttons. Moving focus changes nothing.
- **Focus after a choice:** the redrawn page puts focus on the chosen button (`autofocus` on it, only on the page reached by the redirect, marked for example with `?changed=appearance`). On a normal visit focus behaves as today. The app's `FocusOnNavigate` moves focus to the title; check that it does not take it from the button.
- **Screen reader:** the group is announced as `ظاهر برنامه` with its help line. Each option is a toggle button with its word and "pressed" or "not pressed" (`aria-pressed`). After a choice, the focused button is announced as pressed, which confirms the change. No live message.
- **Not by colour alone:** the active option has `✓`, a filled shape against unfilled ones, bold text and `aria-pressed="true"`.
- **Contrast:** active text on fill and inactive text on surface are 6.33:1 in light and 7.85:1 in dark. The box edge is 6.33:1 and 7.85:1 against surface. The focus ring is 2 px `--focus` with 2 px offset (5.82:1 light, 7.84:1 dark against surface).
- **Small screens:** at 360 px each option is about 106 px wide, at 320 px about 93 px, 44 px high. With large text (200 percent) the words may wrap inside their option or the options may stack, each full width; nothing is clipped and there is no sideways scrolling.
- **Forced colours:** the browser replaces the fills, so the `✓` still marks the active option.

## Test points

1. With no cookie, every page looks and behaves as today, including a live change of the device setting.
2. Choose `تیره` on a light device: the account menu, change password, not found, every built page and, after sign out, sign in are dark.
3. Choose `روشن` on a dark device: the same pages are light, with light native controls and no dark flash.
4. Choose `مثل گوشی`: the `theme` cookie is gone and the device setting applies again.
5. The choice survives closing the browser and signing out.
6. Print preview is light with each of the three choices.
7. With script turned off, choosing works.
8. A post without a valid token shows the Persian status page and changes nothing.
9. A resident view stays a resident view after choosing (`?view=resident`).
10. Keyboard: after choosing, focus is on the chosen option.

## Decisions to check

1. The wording `ظاهر برنامه`, `مثل گوشی`, `روشن`, `تیره`. `مثل گوشی` is also shown on a computer.
2. Place: between `تغییر رمز عبور` and `خروج از حساب`.
3. One press applies the choice; there is no save button.
4. The choice is per browser, not per account, and sign out keeps it.
5. It is offered only on the account menu, so it cannot be changed before signing in; sign in still follows it.

## Relation to earlier designs

`docs/design/issue-29/notes.md` says there is no switch and nothing is stored (behaviour, and test point 4). This issue replaces those two statements; its colours and the rest still apply.

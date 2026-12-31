# Issue #75: split amounts and words at large text, and three small layout faults

**Status: approved 2026-12-31, with criterion 8 widened: the space under a message is also fixed on "add tenant", "change tenant", "change owner" and "set password" (see criterion 6). The smaller amount in the upload card of a saved expense was added after testing and approved by the user on 2026-12-31.**

- Penpot file: `version-1`
- Penpot page: `issue-75`
- All names, numbers and amounts are invented.
- "200% text" means a root font of 32 px. The screen stays 320 or 360 px wide.
- This corrects option A of `docs/design/issue-71/notes.md`, which took `۴` as the widest digit. The look is that of `docs/design/issue-73/notes.md`.

## Where the numbers come from

- **Measured by the tester in a browser:** 257 px needed and 254 px available for `۵۳۳٬۳۳۱٬۳۳۳٬۳۳۳`; 0 px on "correct tenant"; 118 px typed and 111 px available on opening balances.
- **Measured in Penpot with Vazirmatn:** every text width below. Penpot gives 257.5 px for the tester's amount, so the two agree.
- **Calculated from `app.css`:** every available width and every new size.
- **Checked by the developer in Chrome on 2026-12-31:** see "Measured in the browser" at the end. The calculated widths hold; the two facts that did not are corrected there and where they stood.

Widths of the texts, as a multiple of the font size:

| Text | Weight 400 | Weight 600 |
|---|---|---|
| `۳۳۳٬۳۳۳٬۳۳۳٬۳۳۳` (widest 12 digits) | 8.70 | 8.91 |
| `۵۳۳٬۳۳۱٬۳۳۳٬۳۳۳` | 8.26 | 8.47 |
| `۴۴۴٬۴۴۴٬۴۴۴٬۴۴۴` | 7.65 | 7.86 |
| `333,333,333,333` (Latin digits) | 7.35 | 7.58 |
| `پشتیبان‌گیری` | 5.11 | 5.17 |
| `backup-14051010.zip` (the same for every date) | 9.80 | 9.95 |

One digit `۳` is 0.675 at weight 600. The next widest, `۵`, `۷` and `۸`, are 0.606.

## The changes

CSS only. No written colours.

```css
/* 1. Large amounts: replaces 9.5vw in the last block of app.css. */
.balance .amount, .card.fund .total {
    font-size: min(var(--text-amount-size), 8.7vw);
}

/* 1. The upload card of a saved expense, inside the card of its bill. In the same block. */
.card.bill .card.uploading [data-row="amount"] {
    font-size: min(1em, 7.5vw);
}

/* 1. The sum in the section heading of the overview: added to the existing rule. */
.overview h2.section .whole {
    display: inline-block;
    font-size: min(1em, 9.8vw);
}

/* 1. Amounts in messages. After the .alert rules. */
.alert {
    padding-inline: min(var(--spacing-3), 5vw);
}

/* 3. A row with an action: like the rows with an amount. After the .list-row rules. */
.list-row:has(> .action) {
    flex-wrap: wrap;
    overflow-wrap: break-word;
}

.list-row:has(> .action) > span:first-child {
    flex: 1 1 0%;
    min-width: auto;
    max-width: 100%;
}

/* Not on /building, whose rows are columns. */
.list-row:not(.entry) > .action {
    margin-inline-start: auto;
}

/* 4. The backup file name. After the .card .facts dd rules. */
.card.backup .facts dd:has(> bdi) {
    flex-basis: auto;
    font-size: min(1em, 7.7vw);
}

/* 5. The ring of a tab is inside the tab. */
.bottom-nav a:focus-visible {
    z-index: 1;                 /* stays */
    outline-offset: -3px;
    border-radius: var(--radius-element);
}

/* 6. A card directly under a message. */
.alert + .card:not(.consequences) {
    margin-top: var(--spacing-4);
}

/* 7. Replaces 8rem. */
.amount-row > :first-child {
    flex: 1 1 11rem;
}
```

### Criteria 1 and 2: amounts

A card has 254 px for its content at 320 px and 286 px at 360 px (200% text). A card inside a card has 220 and 248 px, because padding and border count twice. The upload card on `/manager/expenses/{id}` is the only one.

| Place | Size at 320 px today → new | Widest amount today → new | Room | Spare |
|---|---|---|---|---|
| Balance (`/`, `/my-account`), fund (`/building`, `/manager`) | 30.4 → 27.84 px | 271 → 248 | 254 | 6 |
| The same at 360 px | 34.2 → 31.3 px | 305 → 279 | 286 | 7 |
| Sum in the heading `هزینه‌های پرداخت‌نشده` (`/manager`) | 34 → 31.36 px | 303 → 279 | 288 | 9 |
| The same at 360 px | 34 px, no change | 303 | 324 | 21 |
| Message "payment saved" / "expense saved" | 28 px, padding 24 → 16 px | 244 | 240 → 256 | −4 → 12 |
| The same at 360 px | 28 px, padding 24 → 18 px | 244 | 276 → 288 | 44 |
| Amounts in rows and cards, weight 600 | 28 px, no change | 249.5 | 254 | 4.5 |
| Amount in the upload card on `/manager/expenses/{id}`, while a bill is sent | 28 → 24 px | 249.5 → 214 | 220 | 6 |
| The same at 360 px | 28 → 27 px | 249.5 → 241 | 248 | 7 |
| Amounts in the shares card, weight 400 | 28 px, no change | 244 | 254 | 10 |
| `از …`, payer balance hint | 24 px, no change | 209 (number) | 254 or more | 45 |

So besides the resident home, the overview heading and the two "saved" messages also fail today (calculated).

Pages checked, by reading every place that prints an amount:

| Pages | Which rows of the table |
|---|---|
| `/`, `/my-account`, `/building` | balance or fund, rows, `از …`, facts, month total |
| `/manager` | fund, heading, rows, unit cards, former holders |
| Expenses and payments: lists, details, cancel pages, bill pages (manager and resident) | rows and cards; the shares card; the message on the payments list, new payment and new expense |
| `/manager/units/{id}`, `/units`, change tenant or owner, add tenant (balances after) | rows and cards |
| Payment form | payer balance hint |
| Upload progress card on the new and the correct expense form | rows and cards |
| Upload progress card on `/manager/expenses/{id}` (first bill and replacing one) | its own row |

The word `ریال`, `بدهکار` or `بستانکار` still moves to the next line as in issue 71. Between 100% and 200% text nothing is tighter than at 200%, because the side padding has already reached its limit at 320 px.

**The cost.** On a 320 px phone at 200% text a balance is 27.8 px: 116% of its normal 24 px, and the same height as the text around it (28 px). It still stands out by weight, by its own line and by the coloured status under it. At 360 px it is 31.3 px (130%).

**Alternative:** option B of issue 71, a size that depends on the number of digits. A short balance such as `۱٬۰۵۰٬۰۰۳` would stay at its full 48 px. It needs markup in four places and gives different sizes for different balances. Not recommended for a low priority issue.

**The test (criterion 2):** use `۳۳۳٬۳۳۳٬۳۳۳٬۳۳۳` as the widest amount and `۵۳۳٬۳۳۱٬۳۳۳٬۳۳۳` as the reported one. `LargeAmountTests` checks the text `9.5vw`; it changes to `8.7vw`. It can also check the arithmetic: `8.91 × 0.087 × W` is less than `0.8 × W − 2` for W = 320 and 360. The numbers with `۴` in the notes of issues 71 and 73 are replaced by this file.

### Criterion 3: `پشتیبان‌گیری` on the settings page

**Why it splits (calculated).** The row has 254 px. `باز کردن ‹` takes 104 px and never shrinks, and the gap is 24 px. That leaves 126 px, and the word needs 145 px. The row lets a title become narrower than its longest word, and `overflow-wrap: anywhere` then breaks it.

**Change.** The action moves to its own line, at the left, when the longest word does not fit beside it. The word then has 254 px. This is what rows with an amount already do. The other three rows (longest words `دسته‌های` 110 px, `مانده‌های` 107 px) stay side by side. At 360 px the row fits: 145 + 24 + 104 = 273 of 286 px.

The rule covers all rows with an action, so categories and the manager's list of units get the same protection. At 100% text nothing moves, unless one single word is longer than about 185 px at 320 px (around 25 letters without a space). Today such a word is split; then the action moves under it.

**Alternative:** only the settings page (`.settings` on the list). Smaller, but the same fault stays possible in the other two lists.

### Criterion 4: the backup file name

**Where it breaks (calculated and from the browser rules, not measured).** The name is 279 px wide at 28 px and the card has 254 px. Chrome breaks after the hyphen: `backup-` / `14051010.zip`. Another browser can break inside the date.

**Change.** The name is always on one line. Its size is at most 7.7% of the screen width: 24.6 px at 320 px (245 px wide, 9 spare) and 27.7 px at 360 px (276 of 286). That is 176% and 198% of the normal size. `flex-basis: auto` moves the whole name under `نام فایل:` when it does not fit beside it; without it the name would still break at 360 px. At 100% text the name is on the same line as its label, as today.

**Alternative:** keep 28 px and always break after the hyphen. Full size, but one name then looks like two.

### Criterion 5: the focus ring of a tab

**Today** the ring is 2 to 4 px outside the tab. The bottom is outside the screen. The outer side of the first and last tab is outside the screen too (calculated).

**Change.** The ring is 2 px thick and lies 1 to 3 px inside the tab, with corners of 8 px less the inset. All four sides are on the screen, 1 px from its edge.

- The widest label, `پرداخت‌ها` current at 200% text on 320 px, is 96.5 px in a tab of 106.7 px. There are about 2 px between label and ring on each side. The tightest is `حساب من` of the resident: 101 px in a tab of 109 px, 1 px on each side (measured). A tab is never narrower than its label and 8 px, so it cannot be less.
- Tab height (56 px), width and tint do not change. Touch targets stay 56 px high and at least 64 px wide.
- **Bottom safe area.** The app does not ask for the full screen (`viewport-fit=cover` is not set), so `env(safe-area-inset-bottom)` is 0 and would change nothing. The ring is visible wherever the label's tab is. Nothing is added for it.
- `scroll-padding-bottom: 120px` stays.

**Alternative:** keep the ring outside and lift the bar by 4 px. That changes the bar at 100% text and does not fix the sides.

### Criterion 6: "correct tenant"

The warning is followed by a card without a top margin. One general rule gives a card directly after a message a top margin. It covers all three steps: form (`section.card`), confirm and undo (`dl.card`). The space is 16 px, as between other parts of a page (32 px at 200% text). The card with consequences keeps its 8 px.

`correct-owner` is the same component, so it gets the same space.

The same 0 px gap exists on "add tenant" (check step), "change tenant" and "change owner" (form with an error) and "set password" (after saving or with an error). The user widened criterion 8 on 2026-12-31, so the same rule fixes these too. They have no board. Any other page where a card directly follows a message must keep the space it has today.

### Criterion 7: opening balances

**Today (calculated).** At 320 px and 100% text the row has 254 px. The amount field gets 137 px and the status 105 px. Without padding and border the amount has 111 px, which is exactly what the tester measured. So the measurement was at 100% text. The 118 px fit 12 threes in Latin digits with separators (117.6 px). In Persian digits the widest is **139 px**, and the app shows the saved amount that way.

At 360 px there are 131 px today, so the widest amount does not fit there either.

**Change.** The amount field asks for at least 11rem (176 px).

| Screen, 100% text | Layout | Amount field, room inside | Status field |
|---|---|---|---|
| 320 px today | side by side | 137 px, 111 | 105 px |
| 320 px new | status under the amount | 254 px, 228 | 254 px |
| 360 px today | side by side | 157 px, 131 | 125 px |
| 360 px new | side by side | 181 px, 155 | 101 px |
| 390 px new (today) | side by side | 196 px, 170 (172, 146) | 116 px (140) |

Needed: 139 px, or 148 px with a typed minus sign (an error, shown with a 2 px edge that leaves 153 px at 360 px). Below about 350 px the two fields are under each other. `بستانکار` is 52 px in 75 px of room at 360 px, with the browser's arrow in the rest.

The page gets longer at 320 px: about 93 px for each account.

**Alternative:** keep them side by side with less padding. The widest amount (139 px) and the select with its arrow (about 72 px) then need more than the 242 px there are, once normal padding is added. Not recommended.

### Criterion 8: nothing else changes

- At 100% text on 320 px and wider, 8.7vw is at least 27.8 px (amount 24 px), 9.8vw at least 31 px (heading 17 px), 7.7vw at least 24.6 px (name 14 px), 7.5vw at least 24 px (amount in the upload card 14 px) and 5vw at least 16 px (message padding 12 px). None of them takes effect.
- At 200% text the side padding of every message goes from 24 to 16 px at 320 px (18 px at 360 px). Text in messages gets a little more room.
- No change makes anything wider than its container. No `nowrap` is added.

## Screens

Text goes from right to left. Unlisted parts are as today.

| Board | Content |
|---|---|
| `resident / home / widest amounts / 320 200% / light` | Two balance cards: amount on one line, `ریال` under it, status pill. A share row with the amount at the left, `ریال` and `از …` under it |
| `resident / home / widest amounts / 360 200% / light` | The same, larger amounts |
| `manager / overview / widest amounts / 320 200% / light` | Fund card. Heading on two lines, its sum on the third, `ریال` on the fourth. An unpaid row |
| `manager / payments / saved, widest amount / 320 200% / light` | Green message with the amount whole on its second line |
| `manager / settings / filled / 320 200% / light` | Four rows. In the first three `باز کردن ‹` is beside the text, in `پشتیبان‌گیری` it is under it at the left. Two rows of tabs |
| `manager / backup / ready / 320 200% / light` and `/ 360 200% / light` | `نام فایل:`, the name whole on the next line at the left, then `حجم:` and its value on one line |
| `manager / bottom navigation / tab focused / 320 100% / light` and `/ dark` | Focus on `تنظیمات`, at the edge of the screen. `نمای کلی` is current |
| `manager / bottom navigation / tab focused / 320 200% / light` and `/ dark` | Focus on `پرداخت‌ها`, which is also current: ring around the tint |
| `manager / correct tenant / form / 320 100% / light` | Warning, 16 px, card `ثبت فعلی`, start of the form |
| `manager / correct tenant / confirm / 320 100% / light` | Warning, 16 px, card, 8 px, consequences, two buttons |
| `manager / opening balances / filled / 320 100% / light` | Fund field, unit card: amount, then status under it, for each account |
| `manager / opening balances / error / 320 100% / light` | Error message. A wrong amount with a red edge and its message between amount and status |
| `manager / opening balances / filled / 360 100% / light` | Amount at the right, status at the left, on one row |

All boards were exported and looked at.

Limits of the boards: they show the changed part of a page; the unit chip on the home page, the information box and the notes on opening balances are left out. The unit name is drawn inside the card, not in its top edge as in the app. Penpot draws the separator as a comma; the app keeps `٬`. The select arrow is the browser's own.

## User flow

No change. No link, step or text is added or removed.

## States

| Screen | Empty | Error | Loading | Filled |
|---|---|---|---|---|
| Home, my account, building, overview | `۰ ریال` fits; no visible change | message with smaller side padding at large text | none, server rendered | amounts as above |
| Settings | rows with `ثبت نشده`; same row rule | as today | none | board |
| Backup | no file card, as today | as today | preparing card, as today | board |
| Tabs | the same in every state | | | board |
| Correct tenant | not possible | the error is above the warning; card 16 px under the warning | none | boards |
| Opening balances | no units: as today; empty fields: the same layout | board | none | boards |

## Accessibility

- **Keyboard:** the order does not change. When the status is under the amount, Tab goes amount, then status, as before. The ring of a tab is visible on all sides in both themes.
- **Labels and screen readers:** no change. A line break is not read, and the file name is read as one word.
- **Contrast of the ring:** 5.39 light and 5.86 dark on the bar; 4.64 light and 4.34 dark on the tint of the current tab. 3 is needed. No new colours.
- **High contrast mode:** the ring is an outline, so it stays visible.
- **Touch:** fields 48 px, rows at least 56 px, tabs 56 px.
- **Text size (WCAG 1.4.4):** four texts do not reach 200% on a narrow phone. At 320 px: the large amounts (116%), the sum in the overview heading (184%), the file name (176%) and the amount in the upload card of a saved expense (171%; 193% at 360 px). All are still at least 24 px. A 12-digit amount on one line cannot be larger there.
- **Small screens:** 320 px and wider.

## What to test

In Chrome, Firefox and WebKit:

1. 320 and 360 px, 200% text, every page in the table of criterion 1, with 333,333,333,333 and 533,331,333,333: no number on two lines and none outside its box. Include the "saved" messages, the overview heading, and the upload card while an upload is held back: on a saved expense, on the new expense form and on the correct expense form.
2. The same at 130% and 150% text.
3. Settings, categories and units at 320 px and 200%: no word split. At 360 px the action is beside the text.
4. Backup ready at 320 and 360 px, 100%, 150% and 200%: the name is on one line.
5. Focus on each tab with the keyboard, 100% and 200%, light and dark, also on the first, the last and the current tab: four sides visible, label not touched. Look at it on a real phone with a home bar if possible.
6. Correct tenant, correct owner: 16 px under the warning in the form, confirm and undo steps. Add tenant (check step), change tenant and change owner (form with an error), set password (saved and error): 16 px under the message. Other pages with a card under a message: the same space as before.
7. Opening balances at 320, 340, 360 and 390 px, 100%: type and save 333333333333 with Persian and Latin digits, with and without separators. For each field `scrollWidth` equals `clientWidth`. `بستانکار` is whole in the select.
8. Every page at 320 and 360 px, 200%: `document.documentElement.scrollWidth` equals `clientWidth`.
9. Screenshots at 100% before and after: the same, except for the allowed changes: the focus ring, the space under messages on the pages in item 6, and the opening balances fields.

## Open points

1. **For the developer:** confirm in a browser the calculated values, above all the 4.5 px spare for amounts in rows. If a browser needs more, reduce these with `font-size: min(1em, 8.7vw)`; do not reduce the body text.
2. **For the developer:** confirm that the opening balances measurement was at 100% text. The calculation gives exactly the same 111 px.
3. At 200% text a typed 12-digit amount is not fully visible in any amount field (279 px needed, at most 238 px available at 320 px). A field does not wrap; it scrolls inside itself. Criterion 7 asks only for 100% text, so this stays as issue 71 left it.
4. With the fallback font Tahoma the widths differ. If a text does not fit then, it breaks and the page does not scroll.
5. Criteria 6 and 8 were widened by the user on 2026-12-31; see criterion 6.
6. **Closed 2026-12-31.** On `/building` a row with a bill also has an `.action`, `دیدن قبض ‹`, which these notes had overlooked. The row is a column, so the start margin moved the link to the left side, also at 100% text. The margin now leaves out `.entry` rows, and at 100% text the page is the same as before (compared pixel by pixel at 320 and 360 px). The other two rules for rows with an action have no effect there, also with a long web address in the row, so they stay general.

## Measured in the browser

Chrome, invented data, every amount on 71 pages and states replaced by `۳۳۳٬۳۳۳٬۳۳۳٬۳۳۳` and by `۵۳۳٬۳۳۱٬۳۳۳٬۳۳۳`. At 320 and 360 px, with 130%, 150% and 200% text, no number or word was split and no page scrolled sideways.

| Place, 200% text | 320 px: width / room | 360 px: width / room |
|---|---|---|
| Amounts in rows and cards | 249.1 / 254 | 249.1 / 286 |
| Balance, fund | 247.7 / 254 | 278.7 / 286 |
| Message "payment saved", "expense saved" | 243.2 / 256 | 243.2 / 288 |
| Backup file name | 244.8 / 254 | 275.5 / 286 |
| Upload card on a saved expense | 213.5 / 220 | 240.3 / 248 |
| Upload card on the new and correct expense forms | 249.1 / 254 | 249.1 / 286 |

The upload cards were measured in Chrome, Firefox and WebKit during a real upload held back by a proxy, at 100%, 130%, 150% and 200% text. At 100% the card is the same as before.

The 4.9 px spare in rows is enough, so the smaller size of open point 1 is not used. Open point 2: at 320 px and 100% text the amount field had 111 px, and 333,333,333,333 in Latin digits needs 117.4 px, so the measurement was at 100%.

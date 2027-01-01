# Amounts in rials or tomans, by person (issue #83)

**Status: approved 2027-01-01, with the recommendation of every open point.**

- Penpot file: `version-1`. Page: `issue-83`.
- Boards are named `<role> / <screen> / <state> / <width> / <light or dark>`. `320 200%` means 320 px at 200% text. Boards that start with `compare /` put variants beside each other.
- All names and amounts are invented.
- Look: `docs/design/issue-73/notes.md`. Large text: `docs/design/issue-75/notes.md`. Report: `docs/design/issue-78/notes.md`.

In the texts, `{پول}` is the word `ریال` or `تومان`. On a form it is the unit of the form, everywhere else the person's choice.

**Words.** In this app `واحد` alone means an apartment. The setting is therefore always called `واحد پول`, and no text says `این واحد` about money.

## The switch

`/account`, directly below `ظاهر برنامه`, 24 px lower. The same form, legend, `.segments` control and `✓` as there. Below it, as today, `خروج از حساب`.

| Part | Text |
|---|---|
| Legend | `واحد پول` (Currency unit) |
| Options, right to left | `ریال`, `تومان`; the active one has `✓`, the ring, bold text and `aria-pressed="true"` |
| Help, rial active | `مبلغ‌ها را به ریال می‌بینید و می‌نویسید. این انتخاب با حساب شماست و روی همه دستگاه‌ها یکی است.` |
| Help, toman active | `مبلغ‌ها را به تومان می‌بینید و می‌نویسید. این انتخاب با حساب شماست و روی همه دستگاه‌ها یکی است.` |
| Help of the appearance, unchanged | `این انتخاب فقط روی همین دستگاه ذخیره می‌شود.` |

In English the new help says: "You see and write amounts in tomans. This choice belongs to your account and is the same on all devices." The two help texts stand close together and say opposite things, so each names its place: `همین دستگاه` (this device) and `حساب شما … همه دستگاه‌ها` (your account, all devices).

- An account that never chose has `ریال` active.
- After a choice: the same page with the same `view` and `unit`, focus on the chosen option, no success message. The ring, the `✓` and the help text show the result. The marker in the address is `changed=currency`, so that the focus goes to the right one of the two choices.
- At 200% text on 320 px the two options are one above the other, as the three of the appearance are.
- An unknown or missing value: the page comes back unchanged, without a message.

## Numbers without a unit today (criterion 9)

Approved as proposed. Board `compare / numbers without a unit / 360 / light` shows each place four times: today, proposed in rial, proposed in toman, and the alternative.

Rule: the word stands beside the number. One sentence replaces it only where a line of text already stands above a list whose every row has two such numbers. The rows of "My account" are the only such place.

The changes apply to everyone, also to people who stay with rials.

| # | Place | Today | Proposed in rial | Proposed in toman | Alternative |
|---|---|---|---|---|---|
| 1 | Home, share row: total of the expense | `از ۳٬۲۴۵٬۶۷۰` | `از ۳٬۲۴۵٬۶۷۰ ریال` | `از ۳۲۴٬۵۶۷ تومان` | `(مبلغ‌ها به ریال)` in the heading. It becomes two lines at 360 px for a long month name |
| 2 | My account, every row: total `از …` and balance `مانده …` | no word | Rows unchanged. The line above the list gets one sentence: `تازه‌ترین در بالا. «مانده» وضعیت حساب پس از همان ردیف است. مبلغ‌ها به ریال است.` | The same with `تومان` | Two more words in every row |
| 3 | Building, how the fund is made: three numbers | `۴۵٬۰۰۰٬۰۰۰` | `۴۵٬۰۰۰٬۰۰۰ ریال` | `۴٬۵۰۰٬۰۰۰ تومان` | A line `مبلغ‌ها به ریال` in the card: 22 px higher, while the words cost no height |
| 4 | Resident, choice of unit (`/units`): balances | `۳۷۰٬۴۷۳ بدهکار` | `۳۷۰٬۴۷۳ ریال بدهکار` | `۳۷٬۰۴۷٫۳ تومان بدهکار` | A sentence in the text above |
| 5 | Manager, unit detail: balances of owner and tenant | as 4 | as 4 | as 4 | none |
| 6 | Manager, unit detail, `پیشین‌ها`: the number above its word | `۸۲۰٬۰۰۰` / `بدهکار` | `۸۲۰٬۰۰۰ ریال` / `بدهکار` | `۸۲٬۰۰۰ تومان` / `بدهکار` | none |
| 7 | Add tenant, change tenant, change owner: `مانده … پس از ثبت` | as 4; `۰ تسویه` | as 4; `۰ ریال تسویه` | as 4; `۰ تومان تسویه` | In the heading |
| 8 | Change tenant, change owner (form): `مانده ماهانه`, `مانده عمرانی` | as 4 | as 4 | as 4 | none |
| 9 | Opening balances of a closed month | as 4 | as 4 | as 4 | In the text above |
| 10 | Upload card on the new and the correct expense form: the typed amount | label `مبلغ` | label `مبلغ (ریال)` | label `مبلغ (تومان)` | none |

- 4, 5, 7, 8 and 9 are one shared part, `BalanceCell`. Its new form `{amount} {پول} {word}` is the one the report and the payment form already have.
- 10: the number stays exactly as typed, so the unit goes into the label. It is the unit of the form, which also meets criterion 24. On a saved expense the card shows a formatted amount with its word, so its label stays `مبلغ`.
- 2, for screen readers: the hidden words after the total stay and follow the choice: `{پول} کل هزینه`.
- Already marked, only the word changes: `واحدها (مبلغ‌ها به {پول})` and `پیشین‌ها با مانده (مبلغ‌ها به {پول})` on the overview.

This is every number without a word that reading the code found. All other amounts have their word today.

## Form fields in toman

| Field | Label in rial, as today | Label in toman |
|---|---|---|
| Expense, payment, both corrections | `مبلغ (ریال)` | `مبلغ (تومان)` |
| Opening fund | `موجودی اول صندوق (ریال)` | `موجودی اول صندوق (تومان)` |
| Opening balances | `ماهانه (ریال)`, `عمرانی (ریال)` | `ماهانه (تومان)`, `عمرانی (تومان)` |

- No help text about decimals. Almost nobody types one, and on opening balances it would repeat up to 24 times. The messages explain it when it is needed.
- Saved amounts come into the field as `۱۲۳٬۴۵۶٫۷`, without a decimal when it is zero.
- Keypad: `inputmode="decimal"` in toman, `numeric` in rial as today.

### Messages

Board `compare / messages of the amount field / 360 / light`. The typed text stays in the field. The alert above the form stays as today (`ذخیره نشد. موارد زیر را درست کنید.` and, with a refused file, `هزینه ذخیره نشد. موارد زیر را درست کنید.`).

Toman, checked in this order. An expense and a payment have the same messages:

| Case | Examples | Expense and payment | Opening balances |
|---|---|---|---|
| Minus sign | `-5`, `-12.34` | `مبلغ باید بیشتر از صفر باشد.` | `بدون علامت منفی.` |
| Two or more decimal digits | `12.34`, `12.50`, `1.250` | `حداکثر یک رقم اعشار بنویسید، مثل ۱۲۳٬۴۵۶٫۷. هزارها را با نقطه جدا نکنید.` | the same |
| Not an amount | `12.`, `.5`, `1.2.3`, `12,5`, `1.250.000`, letters; for an expense or payment also empty | `مبلغ را به تومان وارد کنید، مثل ۱۲۵٬۰۰۰ یا ۱۲۳٬۴۵۶٫۷. ممیز را می‌توانید با نقطه بنویسید.` | the same; empty is zero |
| Zero | `0`, `0.0` | `مبلغ باید بیشتر از صفر باشد.` | allowed, as today |
| Too large | `922337203685477580.8` | `مبلغ خیلی بزرگ است.` | the same |

In English: "Write at most one decimal digit, such as … Do not separate thousands with a dot." and "Enter the amount in tomans, such as … You can write the decimal sign as a dot."

The second sentence about thousands is there because `1.250` most likely means 1,250. A person who is only told "one decimal digit" could correct it to `1.2`.

Rial messages do not change:

| Case | Expense | Payment | Opening balances |
|---|---|---|---|
| Not a whole amount | `مبلغ را به ریال و بدون اعشار وارد کنید.` | `مبلغ را به ریال وارد کنید.` | `فقط ریال کامل و بدون علامت منفی بنویسید.` |
| Too large | the same as above | `مبلغ خیلی بزرگ است.` | the same as above |
| Zero, minus | `مبلغ باید بیشتر از صفر باشد.` | `مبلغ باید بیشتر از صفر باشد.` | `بدون علامت منفی.` |

The two messages about the status on opening balances do not change.

## A form in another unit than the choice

Happens when a form was opened, the choice changed elsewhere, and the form comes back: with an error, after the month was closed, with `چیزی تغییر نکرده است.`, or after `نمایش پرداخت‌کننده`.

The form keeps its unit in the labels, the typed text, the messages and the balance of the payer. One extra text says so:

| Form | Where | Text |
|---|---|---|
| Expense, payment, corrections | Help under the amount field, above the error, part of `aria-describedby` | `این فرم با {پول} باز شده است. مبلغ را به {پول} بنویسید.` (This form was opened in rials. Write the amount in rials.) |
| Opening balances | Yellow message (`.alert.warning`) under the red one and above the blue one | `این فرم با {پول} باز شده است. همه مبلغ‌ها را به {پول} بنویسید.` |

- The text is absent when the form has the chosen unit.
- On opening balances one message at the top is enough, because every field has its unit in its label.
- A form still open in another tab cannot know of the change. It is right as it stands, because label, digits and sent unit belong together. When the payer part is refreshed by the script, the label and the new balance keep the unit of the form; the extra text then does not appear, because only the payer part is replaced.
- After saving, the next page shows the amount in the chosen unit.
- Reloading gives a fresh form in the chosen unit. Back gives the old form, with the old label, digits and hidden unit together.

## A form with an unknown unit

Nothing is saved. The form comes back in the chosen unit. Everything typed stays except the amounts, which are empty.

| Form | Alert, first paragraph | Alert, second paragraph |
|---|---|---|
| Expense, payment, corrections | `ذخیره نشد. معلوم نشد مبلغ با کدام واحد پول نوشته شده است.` (Not saved. It is not clear in which currency unit the amount was written.) | `مبلغ پاک شد. آن را دوباره وارد کنید.` (The amount was cleared. Enter it again.) |
| Opening balances | `ذخیره نشد. معلوم نشد مبلغ‌ها با کدام واحد پول نوشته شده است.` | `مبلغ‌ها پاک شد. همه را دوباره وارد کنید؛ جای خالی یعنی صفر.` (… Enter all of them again; empty means zero.) |

- Message on each emptied amount field: `مبلغ را دوباره به {پول} وارد کنید.`
- The alert has the two-paragraph form of `PageError` and gets the focus.
- On opening balances only fields that held something get the message. The statuses stay. An account with `بدهکار` and no amount is then refused by the present check. The fund has no status, so an empty fund would be saved as zero; that is why the alert says so.
- On a correction the field stays empty and is not filled with the saved amount.
- A chosen bill file must be chosen again, with the present text.

## User flow

1. Home, `حساب`, `تومان`, `→ بازگشت`: Home in tomans. The same from the manager side.
2. Manager in tomans: `ثبت هزینه`, amount `125000`, save. The list shows `۱۲۵٬۰۰۰ تومان`; a neighbour with rials sees `۱٬۲۵۰٬۰۰۰ ریال`.
3. Form opened in rials, toman chosen in another tab, form saved: rials are read, the next page shows tomans.
4. The same with an error in between: the form comes back in rials with the extra text, is corrected and saved.

## Largest amounts

Measured in Penpot with Vazirmatn, as a multiple of the font size. The decimal sign `٫` is wider than the separator: 0.45 against 0.29.

| Text | Weight 400 | Weight 600 |
|---|---|---|
| `۳۳٬۳۳۳٬۳۳۳٬۳۳۳٫۳` (widest toman) | 9.12 | 9.35 |
| `۳۳۳٬۳۳۳٬۳۳۳٬۳۳۳` (widest rial) | 8.70 | 8.91 |
| `تومان` / `ریال` | 2.24 / 1.57 | 2.28 / 1.62 |

With the sizes of today the toman number needs 260 px for a balance and 262 px in a row, and there are 254. So new limits are needed, also for rows, which have none today.

| Place, 200% text | Limit today → new | Size at 320 px | Toman at 320 px: width / room | Toman at 360 px: width / room |
|---|---|---|---|---|
| Balance, fund total | 8.7vw → **8.3vw** | 27.8 → 26.6 px | 248.3 / 254 | 279.4 / 286 |
| End balance on the report | 8.7vw → **8.3vw** | 27.8 → 26.6 px | 248.3 / 254 | 279.4 / 286 |
| Amounts in rows and cards, weight 600 | none → **min(1em, 8.3vw)** | 28 → 26.6 px | 248.3 / 254 | 261.8 / 286 |
| The same, weight 400 (shares, balances in rows) | none → **min(1em, 8.3vw)** | 28 → 26.6 px | 242.2 / 254 | 255.4 / 286 |
| Amount in a "saved" message | none → **min(1em, 8.3vw)** | 28 → 26.6 px | 242.2 / 256 | 255.4 / 288 |
| Sum in the heading on `/manager` and "close month" | 9.8vw → **9.3vw** | 31.4 → 29.8 px | 278.3 / 288 | 313.0 / 324 |
| Upload card of a saved expense | 7.5vw → **7.1vw** | 24 → 22.7 px | 212.4 / 220 | 239.0 / 248 |
| Small text, 24 px: `از …` with its word before it | none, no change | 24 px | 239.8 / 254 | 239.8 / 286 |

- One limit for both units. Two would save a rial user about 1 px and need a mark on the page.
- At 100% text nothing changes at 320 px and wider: the smallest limit, 22.7 px, is above the 14 px text it applies to, and 26.6 px is above the 24 px balance.
- The unit word and the status go to the next line when they do not fit, as today. A number is never split.
- New for `BalanceCell`: the value goes under its label as a whole before it parts from its words, as on the report. Without this, `۰ ریال تسویه` would be on two lines beside a name at large text.
- Opening balances, 100% text: the number needs 146 px. Room 155 px at 360 px (153 with a red edge), 150 px at 350 px, 228 px at 320 px. So `11rem` stays. With a minus sign in front of this number, 2 px of it scroll inside the field; that is an error anyway.
- `۹۲۲٬۳۳۷٬۲۰۳٬۶۸۵٬۴۷۷٬۵۸۰٫۷` is formatted right but does not fit on one line at 320 px and 200% text, as the longest rial amount does not today. Criterion 27 asks for the smaller number.

### A4

Board `resident / report / widest amounts, toman / A4 print`. With margins of 10 mm each of two account cards has 317 px for its content. The longest end balance with `تومان بستانکار` needs about 260 px and goes under its label. Nothing is cut off. The print rules of issue 78 stay.

The example of issue 78 has the same number of lines in tomans: each number has a digit less and the word is about 9 px wider. So it should still fit on one page. Confirm this in the browser, because only 7 px were free.

## Styles

No new colours, no new parts.

```css
.balance .amount, .card.fund .total { font-size: min(var(--text-amount-size), 8.3vw); }
.card.statement .end dd { font-size: min(var(--text-heading-2-size), 8.3vw); }
.overview h2.section .whole { font-size: min(1em, 9.3vw); }
.card.bill .card.uploading [data-row="amount"] { font-size: min(1em, 7.1vw); }
/* New, for every other amount in a card, a row or a message. */
<amounts> { font-size: min(1em, 8.3vw); }
/* A balance goes under its label whole. */
.card .facts dd:has(> .whole) { flex-basis: auto; }
```

`<amounts>` are the rows of the table above: values in `.facts`, `BalanceCell` also outside `.facts` (change tenant and owner), `.list-row > .amount strong`, the values of the overview, both amounts of `.entry`, `.card.shares`, and the amount in `PaymentSaved` and "expense saved". The developer chooses the selectors. Apply the limit once: `1em` inside `1em` is right, but a limited size inside the end balance or the fund total must not replace theirs. Names and other texts keep 28 px.

The form of the switch has the class `.appearance`, whose rule already gives the distance of 24 px between two forms.

## Every screen

"Word" means that only `ریال` becomes `{پول}` and the numbers follow the choice. # is the row of the criterion 9 table.

| Screen | What it gets |
|---|---|
| `/account` | The switch. Boards |
| Home | Balances: word. Share rows: word and #1. Instructions and the report row: unchanged. Boards |
| My account | Balance and row amounts: word. #2. Boards |
| `/units` | #4 |
| `/building` | Fund, month total, rows: word. #3 |
| `/building/bill/{id}`, `/manager/expenses/{id}/bill` | Amount and own share: word |
| `/report`, screen and print | Every amount: word. Print board |
| `/manager` | Fund, unpaid sum and rows: word. Both section headings with `{پول}`. Without units: the fund card. Boards |
| Expenses: list, detail, cancel | Word, also in shares, the upload card and messages |
| New expense | Form in the chosen unit, #10, `✓ هزینه ذخیره شد: آب، ۳۲۴٬۵۶۷ تومان.` Boards |
| Correct expense | The same form, filled in the chosen unit |
| Payments: list, detail, cancel | Word; `✓ پرداخت ۱۰۰٬۰۰۰ تومان برای واحد ۳، رضا نمونه، ثبت شد.` |
| New payment, correct payment | Form in the chosen unit; payer balance `مانده ماهانه او: ۱۳۷٬۰۴۷٫۳ تومان بدهکار` in the unit of the form. Boards |
| `/manager/units/{id}` | #5, #6 |
| Add tenant (check) | #7 |
| Change tenant, change owner | #7, #8 |
| Opening balances, form | Labels, messages. Boards |
| Opening balances, closed | Fund: word. #9 |
| Close month | Unpaid sum and rows, debts, fund: word |
| Payment instructions, categories, backup, months, other forms | Nothing |

## States

| Screen | Empty | Error | Loading | Filled |
|---|---|---|---|---|
| Switch | never chose: `ریال` active | unknown value: page unchanged | none, server rendered | boards |
| Pages with amounts | as today; `۰ تومان` | as today, no amounts | none | boards |
| Expense form | as today | boards: two decimals, kept in rial, unknown unit | upload card, #10 | boards |
| Payment form | as today | board: kept in rial | none | board |
| Opening balances | empty fields, as today | boards: two decimals, kept in rial, unknown unit | none | board |

## Boards

28 boards. All were exported and looked at.

| Boards | Sizes |
|---|---|
| `compare / numbers without a unit`; `compare / messages of the amount field` | 360 light |
| `compare / widest amounts` (rial beside toman, seven places) | 320 200% light |
| `all / account / currency rial`; `currency toman` | 360 light and dark; toman also 320 200% |
| `resident / home / filled, toman`; `my account / filled, toman` | 360 light and dark |
| `resident / home / filled, rial`; `my account / filled, rial` | 360 light |
| `manager / overview / filled, toman` | 360 light and dark |
| `manager / expenses / form, toman` | 360 light and dark |
| `manager / expenses / form error, …` (two decimal digits; kept in rial; unknown currency) | 360 light |
| `manager / payments / form, toman`; `form error, form kept in rial …` | 360 light |
| `manager / opening balances / filled, toman`; `error, toman`; `error, form kept in rial …`; `error, unknown currency` | 360 light |
| `resident / report / widest amounts, toman` | A4 print |

The figures on Home and My account agree: 860,000 rials owed, shares of 240,000 and 270,473, payment of 1,000,000, so 370,473 rials or 37,047.3 tomans owed. The instructions on the Home boards contain `۵۰۰٬۰۰۰ ریال` on purpose: text that people wrote is not converted.

Limits of the boards: Penpot draws `٬` as a comma; the app keeps `٬`. The A4 board has a grey page, a line height of 1.8 instead of 1.6 and is not complete, so it checks widths and not the length of the page. The unit name on opening balances is drawn inside the card. Select, radio and check box are the browser's own. Opening balances show one unit. Shadows are left out.

## Accessibility

- **Keyboard:** on `/account` the order is password, three options of the appearance, two of the currency, sign out. Options are submit buttons; Enter and Space work, also with scripts off. No other order changes.
- **Labels:** the switch is a `fieldset` with its `legend` and `aria-describedby` on the help. Each option has `aria-pressed`; `✓` is hidden from screen readers. Amount fields name their unit in the label, and the extra text is read with the field.
- **Screen readers:** `۳۷٬۰۴۷٫۳ تومان بدهکار` is one text. Check how NVDA and VoiceOver read `٫`.
- **Not by colour:** the active option has `✓`, ring and bold text. Errors have a thicker edge and a text.
- **Contrast:** only existing pairs of `docs/design/issue-73/notes.md`. Lowest here: text of the option that is not chosen on its track, 5.82 light and 5.44 dark; the ring of the chosen one, 4.07 and 4.00 (3 needed).
- **Touch:** options 44 px, fields 48 px.
- **Text size (WCAG 1.4.4):** at 320 px and 200% text, amounts in rows reach 190% and balances 111%. All stay at 22.7 px or more.
- **Small screens:** 320 px and wider, no sideways scrolling by calculation.

## What to test

1. The switch: both directions, light and dark, scripts off, focus on the right choice, `view` and `unit` kept. The appearance still works and keeps its own focus.
2. Each row of the criterion 9 table in both units; no other number without a word or note.
3. Every row of the messages table in all three kinds of form, with Persian and Latin digits and both decimal signs. All rial messages as before.
4. Extra text: form in rial with toman chosen and the other way round; with an error, a closed month, nothing changed, and `نمایش پرداخت‌کننده`. It is absent when both are the same.
5. Unknown unit on all five forms: fields empty, statuses and other fields kept, focus on the alert.
6. 320 and 360 px at 130%, 150% and 200% text, both units, with 333,333,333,333 rials everywhere. No number split, no sideways scrolling. Include both "saved" messages, both kinds of upload card and change tenant.
7. Opening balances at 320, 350, 360 and 390 px, 100% text, with this amount: `scrollWidth` equals `clientWidth` in the field.
8. Print preview of the report in both units: the seven-expense example on one page, the widest amounts not cut off.
9. Screenshots at 100% text with rial, before and after: only the places of the criterion 9 table and `/account` differ.
10. Reload in Firefox after changing the choice: the hidden unit field must not keep its old value. It needs `autocomplete="off"` as the text fields have.
11. The decimal key of an iPhone and an Android phone with Persian as the language: it gives `٫` or `.`.

## Open points, all decided as recommended

1. **Criterion 9, the table.** Recommended: approve as proposed. Its cost for rial users is one word at each place and one sentence on My account.
2. **My account: one sentence or two words in each row.** Recommended: the sentence. Every row already has the word beside its main amount. Against it: in a screenshot of one row, `مانده` has no word of its own.
3. **Criterion 7 as written cannot hold on `/account`.** With toman chosen, the switch itself must show the option `ریال`. Recommended: add "and the switch itself" to its exceptions.
4. **Smaller amounts for rial users too**, only on a narrow phone with very large text: about 1.3 px on balances and rows, 1.6 px on the heading. Recommended: accept.
5. **`/` as a decimal sign**, as some people write `۱۲۳/۷`. The criteria name only `٫` and `.`, so it is refused with "not an amount". Recommended: keep it refused; accepting it is a separate decision.
6. **Empty fund after an unknown unit.** The alert says that empty means zero, but the app cannot stop someone from saving it. This form appears only when somebody tampers with a page or through a fault, so more protection is not recommended.

Not checked: nothing was measured in a browser. The widths come from Penpot, which agreed with Chrome to 0.5 px for rial amounts in issue 75. The smallest spare room is 5.7 px. The width of `٫` in the app's own font file must be confirmed first.

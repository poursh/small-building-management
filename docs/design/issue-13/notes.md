# Correct, cancel and mark an expense paid (issue #13)

Penpot file: `version-1` (the connected file; it holds the pages the earlier notes call `New File 1`). Page: `issue-13`. Boards are named `manager / expenses / <state>`, 360 px wide, Persian, right to left. All names and amounts are invented. "Today" is 6 Dey 1405. No dark boards; colours follow issues 22 and 29. No prototype links.

Builds on `docs/design/issue-12/notes.md` and the approved boards on `issue-22`. Changes to those boards: no bill field or button (issue 14), a new `ثبت به‌عنوان پرداخت‌شده` button, a link from a replacement back to the old expense, `انصراف` on the correct form.

Only a manager. A resident gets the built not found page (403), for every address and sent form here, and never sees cancelled expenses.

## Detail page actions

Below the facts card, in order: `دیدن هزینه قبلی` (only on a replacement), the paid button, `اصلاح` and `لغو هزینه` side by side, then `سهم واحدها`.

| Expense | Paid button |
|---|---|
| Unpaid | Primary `ثبت به‌عنوان پرداخت‌شده` |
| Paid | Secondary `برگرداندن به «پرداخت‌نشده»` |

One press changes it, with no confirm page. The page reloads with `✓ وضعیت به «پرداخت‌شده» تغییر کرد.` (or `«پرداخت‌نشده»`). The button sends the wanted state, so sending it twice changes nothing more. Shares do not change; only the fund does.

| State | Board |
|---|---|
| Unpaid | `detail unpaid actions` |
| Just marked paid | `detail marked paid` |
| Replacement, just corrected: `✓ اصلاح ثبت شد. هزینه قبلی لغو شد.`, info `این هزینه جایگزین یک هزینه لغوشده است.` (the info stays on later visits) | `detail replacement` |
| Cancelled by a correction: warning `این هزینه اصلاح و لغو شده است و در مانده‌ها حساب نمی‌شود.`, `تاریخ لغو`, only `دیدن هزینه جایگزین` | `detail cancelled by correction` |
| Cancelled: `✓ هزینه لغو شد.` (once), warning `این هزینه لغو شده و در مانده‌ها حساب نمی‌شود.`, `تاریخ لغو`, no buttons | `detail cancelled success` |
| Load error, unknown expense | Approved `detail error`, not found |

A cancelled expense keeps its stored shares on the page. A replacement that is itself corrected has both `دیدن هزینه قبلی` and `دیدن هزینه جایگزین`.

## Correct (`/manager/expenses/{id}/correct`)

Header `اصلاح هزینه`, back to detail. Info box `با ذخیره، هزینه قبلی لغو و هزینه تازه به جای آن ثبت می‌شود. وزن واحدها همان وزن ثبت اول می‌ماند.`, then the fields of the add form filled with the stored values (category, account, split, unit, amount, date, description, paid), primary `ذخیره اصلاح`, secondary `انصراف`. There is no save and next.

- Every field may change. Errors and messages are those of the add form (issue 12).
- **Nothing differs:** `چیزی تغییر نکرده است.`, nothing is saved.
- **Weights:** a shared expense that stays shared keeps the units and weights stored at its first save, also through several corrections. New units are not added.
- **One unit corrected to all units,** with no shared save earlier in the chain: there are no stored weights, so current weights are used and the info box says `این هزینه تقسیم ثبت‌شده‌ای ندارد؛ با وزن فعلی واحدها تقسیم می‌شود.` instead of the second sentence.
- A new date or account charges whoever held that account on that date.
- Old and new are saved together or not at all. A resend stores no second replacement.

| State | Board |
|---|---|
| Filled | `correct form` |
| Nothing changed | `correct form nothing changed` |
| One unit to all units (the box text shows when the stored expense is one unit) | `correct form one unit to all` |
| Field errors | `issue-22`: `correct form error`, without the bill field |
| Already cancelled meanwhile: detail page with warning `این هزینه پیش‌تر لغو شده است.`, nothing saved | Not drawn |

## Cancel

`لغو هزینه` opens a confirm page. Warning, two paragraphs:

- `این هزینه لغو شود؟ سهم همه واحدها برمی‌گردد و مبلغ آن دیگر از صندوق کم نمی‌شود.` For one unit, `سهم واحد ۷ برمی‌گردد`. For an unpaid expense, drop the part about the fund.
- `ردیف حذف نمی‌شود و برای شما دیده می‌شود. لغو برگشت‌پذیر نیست.`

Facts card, danger `بله، لغو شود`, secondary `انصراف` (to detail). Success: the detail page as cancelled. A second send changes nothing. Board: `cancel confirm paid`. Nothing is ever deleted and there is no delete button.

## List

Cancelled rows stay in their month with `✕ لغوشده`. A corrected one also says `اصلاح شد`; a replacement says `جایگزین یک هزینه لغوشده`. If a correction moves the date to another month, each row is in its own month. A description and such a note are separate lines. Board: `filled with cancelled`. Empty and load error are as in issue 12.

A month total is not shown here; wherever one is added, cancelled expenses are not counted.

## User flow

- Paid: list, row, `ثبت به‌عنوان پرداخت‌شده`.
- Correct: row, `اصلاح`, change, `ذخیره اصلاح`, the new expense's page.
- Cancel: row, `لغو هزینه`, read, `بله، لغو شود`, the cancelled page.

## Accessibility

- **Keyboard:** native buttons and links in the order shown; Enter in the correct form presses `ذخیره اصلاح`. Focus ring as approved.
- **Labels:** as the add form. Success uses `role="status"`; `چیزی تغییر نکرده است.` and the error summary take focus. The `✕` is hidden from screen readers; the word `لغوشده` carries the meaning.
- **Destructive action:** `لغو هزینه` is danger style, named in words, and confirmed on its own page.
- **Contrast:** approved pairs. **Small screens:** `اصلاح` and `لغو هزینه` share a row at 360 px and stack below 320 px; controls 48 px high.

## Notes for issue 14

A replacement should keep the bill of the old expense; the approved correct form shows that.

## Decisions to check

1. Mark paid and unpaid act at once, without a confirm page.
2. A cancellation cannot be undone; a wrong one is entered again as a new expense.
3. Any change in the correct form, even only the description or the paid box, makes a replacement.
4. A one-unit expense corrected to all units uses current weights, because none were stored.

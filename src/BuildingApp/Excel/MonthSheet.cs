using System.Globalization;
using BuildingApp.Components.Shared;
using BuildingApp.Domain;
using BuildingApp.Persistence;
using BuildingApp.Residents;

namespace BuildingApp.Excel;

/// <summary>A row of a unit table: what someone had in an account over a month.</summary>
/// <param name="Start">The balance at the end of the month before; negative means they owe.</param>
/// <param name="Shares">The expenses of the month that charged them.</param>
public sealed record AccountRow(
    string Unit, string Role, long Start, IReadOnlyList<LedgerEntry> Shares, long Paid, long End);

/// <summary>An expense of the month with what stands in its last columns.</summary>
/// <param name="Unit">The unit as a file has it, when the expense is of that one alone.</param>
/// <param name="Share">What it charged the reader; null when nothing.</param>
public sealed record ExpenseRow(ExpenseEntry Expense, string? Unit, long? Share = null);

/// <summary>
/// What the files about a month have in common: docs/design/issue-85/notes.md. A sheet calculates nothing but
/// the sums of its columns and of a category.
/// </summary>
/// <param name="categories">The names of all categories.</param>
public abstract class MonthSheet(
    JalaliMonth month, IReadOnlyDictionary<int, string> categories, long fund, Currency currency, JalaliDate today)
{
    // Excel keeps fifteen digits of a number. The same amounts are texts in both currencies.
    private const long TooLong = 1_000_000_000_000_000;

    private const string Debt = "C40F2C";
    private const string Credit = "0B7421";
    private const string Settled = "445564";

    protected static readonly CellStyle Line = new();
    protected static readonly CellStyle Title = Line with { Size = 16, Bold = true };
    private static readonly CellStyle Heading = Line with { Size = 13, Bold = true };
    protected static readonly CellStyle Private = Line with { Bold = true, Colour = "753F07", Fill = "F9EDCC" };
    private static readonly CellStyle Header =
        Line with { Bold = true, Wrap = true, Fill = "D9E1E7", Edge = new(Above: false, "thin", "878D95") };
    private static readonly CellStyle Entry = Line with { Wrap = true, Edge = new(Above: false, "thin", "DAE1E8") };
    private static readonly CellStyle Total =
        Line with { Bold = true, Wrap = true, Fill = "F1F4F7", Edge = new(Above: true, "medium", "878D95") };

    private static readonly int[] LeastWidths = [8, 16, 16, 16, 24];
    private const int LeastWidth = 14;

    private readonly List<List<Cell>> rows = [];
    private bool hasTooLong;

    /// <summary>The sheet of the rows that were added.</summary>
    /// <param name="privateLine">The index of the row whose fill goes on to the last column.</param>
    /// <param name="largeAmounts">The index of the row before which the lines about large amounts stand, if there are any.</param>
    /// <param name="newPage">The index of the row that begins a new page.</param>
    protected Sheet Finish(string name, int? privateLine, int largeAmounts, int? newPage = null)
    {
        if (hasTooLong)
        {
            List<List<Cell>> lines =
            [
                [new(Line, "مبلغ‌های خیلی بزرگ در این فایل متن است تا هیچ رقمی گرد نشود.")],
                [new(Line, "اکسل این خانه‌ها را در جمع حساب نمی‌کند.")],
            ];
            rows.InsertRange(largeAmounts, lines);
            newPage += lines.Count;
        }

        var columns = rows.Max(row => row.Count);
        if (privateLine is { } filled)
        {
            rows[filled].AddRange(Enumerable.Repeat(new Cell(Private), columns - 1));
        }

        return new(name, [.. Enumerable.Range(0, columns).Select(Width)], rows) { NewPageAt = newPage };
    }

    /// <summary>How many rows there are so far, which is the index of the next one.</summary>
    protected int Count => rows.Count;

    protected void Add(CellStyle style, string text) => rows.Add([new(style, text)]);

    protected void AddHeading(string text)
    {
        rows.Add([]);
        Add(Heading, text);
    }

    protected void AddHeading(AccountKind kind) =>
        AddHeading(kind == AccountKind.Monthly ? "حساب ماهانه" : "حساب عمرانی");

    protected void AddCurrency(bool withBalances) =>
        Add(Line, $"همه مبلغ‌ها به {currency.Word} است.{(withBalances ? " عدد منفی یعنی بدهکار." : "")}");

    /// <summary>The role of someone at the end of the month.</summary>
    /// <param name="old">The monthly account had gone to someone else.</param>
    protected static string Role(bool owner, bool old) =>
        PaymentText.Role(owner) + (old ? "، حساب ماهانه قبلی" : "");

    /// <summary>A table with the sum of each column. Its categories are those that charged one of its rows.</summary>
    protected void AddTable(string share, string payments, IReadOnlyList<AccountRow> accounts)
    {
        var charged = accounts.SelectMany(account => account.Shares).Select(entry => entry.Expense!.CategoryId)
            .Distinct().Order().ToList();
        var before = JalaliDate.FromDateOnly(month.FirstDay.ToDateOnly().AddDays(-1)).YearMonth;

        rows.Add(
        [
            new(Header, "واحد"), new(Header, "نقش"), new(Header, EndOf(before)),
            .. charged.Select(category => Typed(categories[category], Header)),
            new(Header, share), new(Header, payments), new(Header, EndOf(month)), new(Header, "وضعیت"),
        ]);
        foreach (var account in accounts)
        {
            rows.Add(
            [
                Typed(Digits.ToPersian(account.Unit), Entry), new(Entry, account.Role),
                .. Figures([account], Entry),
                new(Entry with { Colour = ColourOf(account.End) ?? Settled }, currency.Balance(account.End).Word),
            ]);
        }

        // No word for the sum, which has debts and credits in it.
        rows.Add([new(Total, "جمع"), new(Total), .. Figures(accounts, Total), new(Total)]);

        IEnumerable<Cell> Figures(IReadOnlyList<AccountRow> of, CellStyle style) =>
        [
            Balance(of.Sum(account => account.Start), style),
            .. charged.Select(category => Amount(of.SelectMany(account => account.Shares)
                .Where(entry => entry.Expense!.CategoryId == category).Sum(entry => entry.Amount), style)),
            Amount(of.SelectMany(account => account.Shares).Sum(entry => entry.Amount), style),
            Amount(of.Sum(account => account.Paid), style),
            Balance(of.Sum(account => account.End), style with { Bold = true }),
        ];
    }

    protected void AddFund()
    {
        AddHeading(ReportText.FundLabel(today));
        // Only a deficit has a colour.
        var style = fund < 0 ? Entry with { Colour = Debt } : Entry;
        rows.Add([new(Entry, "مبلغ"), Amount(fund, style with { Bold = true })]);
        if (fund < 0)
        {
            rows[^1].Add(new(style, "کسری"));
        }

        Add(Line, ReportText.FundNote(month));
    }

    /// <param name="expenses">The oldest first.</param>
    /// <param name="not">What paid and unpaid do not speak of.</param>
    /// <param name="withShares">Whether there is a column for the shares of the reader.</param>
    protected void AddExpenses(IReadOnlyList<ExpenseRow> expenses, string not, bool withShares)
    {
        AddHeading($"هزینه‌های ساختمان در {month}");
        if (expenses.Count == 0)
        {
            Add(Line, "هزینه‌ای در این ماه نیست");
            return;
        }

        Add(Line, $"«پرداخت‌شده» و «پرداخت‌نشده» درباره پرداخت ساختمان تا امروز ({today}) است، نه {not}.");
        string[] headers = ["ردیف", "تاریخ", "حساب", "دسته", "توضیح", "مبلغ", "وضعیت پرداخت", "واحد"];
        rows.Add([.. (withShares ? headers.Append("سهم شما") : headers).Select(header => new Cell(Header, header))]);
        foreach (var (index, (expense, unit, share)) in expenses.Index())
        {
            rows.Add(
            [
                new(Entry with { Format = "0", LeftToRight = true }, Number: index + 1),
                new(Entry, JalaliDate.FromDateOnly(expense.Date).ToString()),
                new(Entry, ExpenseText.Kind(expense.Kind)),
                Typed(categories[expense.CategoryId], Entry),
                Typed(expense.Description ?? "", Entry),
                Amount(expense.Amount, Entry),
                new(Entry, ExpenseText.Status(expense.Paid)),
                new(Entry, unit ?? "مشترک"),
            ]);
            if (withShares)
            {
                rows[^1].Add(share is { } own ? Amount(own, Entry) : new(Entry, "ندارد"));
            }
        }

        // Nothing under the shares: their sum would add the two accounts together.
        rows.Add([.. rows[^1].Select(_ => new Cell(Total))]);
        rows[^1][0] = new(Total, "جمع");
        rows[^1][5] = Amount(expenses.Sum(row => row.Expense.Amount), Total);
    }

    private Cell Balance(long rials, CellStyle style) => Amount(rials, style with { Colour = ColourOf(rials) ?? style.Colour });

    private Cell Amount(long rials, CellStyle style)
    {
        var amount = currency.Exact(rials);
        var number = style with { LeftToRight = true, Format = decimal.IsInteger(amount) ? "#,##0" : "#,##0.0" };
        if (rials is > -TooLong and < TooLong)
        {
            return new(number, Number: amount);
        }

        hasTooLong = true;
        // The format of a text, so that Excel does not make a number of it when someone edits it. The column is wide
        // enough for one line.
        return new(number with { Format = "@", Wrap = false }, amount.ToString("#,##0.#", CultureInfo.InvariantCulture));
    }

    private string? ColourOf(long rials) => currency.Balance(rials).Status switch
    {
        BalanceStatus.Owes => Debt,
        BalanceStatus.Credit => Credit,
        _ => null,
    };

    // A number that does not fit is shown as ####, and a text with an amount would be cut in two.
    private int Width(int column) => rows.Where(row => row.Count > column).Select(row => row[column])
        .Select(cell => cell.Number is { } number ? number.ToString(cell.Style.Format, CultureInfo.InvariantCulture).Length + 2
            : cell.Style.Format is not null ? cell.Text!.Length + 2
            : 0)
        .Append(LeastWidths.ElementAtOrDefault(column) is > 0 and var least ? least : LeastWidth).Max();

    // The month and its year stay together.
    private static string EndOf(JalaliMonth month) => $"مانده در پایان\n{month}";

    // Excel decides by the first character, also when that is a sign.
    private static Cell Typed(string text, CellStyle style) =>
        new(style with { LeftToRight = TypedText.IsLeftToRight(text) }, text.Length == 0 ? null : text);
}

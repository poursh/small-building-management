using System.Globalization;
using BuildingApp.Components.Shared;
using BuildingApp.Domain;
using BuildingApp.Persistence;
using BuildingApp.Residents;

namespace BuildingApp.Excel;

/// <summary>
/// The sheet with the monthly report of one unit: docs/design/issue-85/notes.md. It has the figures of the
/// report page and calculates none itself but the sum of a category and of the expenses.
/// </summary>
public sealed class ReportSheet(
    HeldUnit unit, MonthReport report, ReportReady ready, IReadOnlyDictionary<int, string> categories, long fund,
    Currency currency, JalaliDate today)
{
    // Excel keeps fifteen digits of a number. The same amounts are texts in both currencies.
    private const long TooLong = 1_000_000_000_000_000;

    private const string Debt = "C40F2C";
    private const string Credit = "0B7421";
    private const string Settled = "445564";

    private static readonly CellStyle Line = new();
    private static readonly CellStyle Title = Line with { Size = 16, Bold = true };
    private static readonly CellStyle Heading = Line with { Size = 13, Bold = true };
    private static readonly CellStyle Private = Line with { Bold = true, Colour = "753F07", Fill = "F9EDCC" };
    private static readonly CellStyle Header =
        Line with { Bold = true, Wrap = true, Fill = "D9E1E7", Edge = new(Above: false, "thin", "878D95") };
    private static readonly CellStyle Entry = Line with { Wrap = true, Edge = new(Above: false, "thin", "DAE1E8") };
    private static readonly CellStyle Total =
        Line with { Bold = true, Wrap = true, Fill = "F1F4F7", Edge = new(Above: true, "medium", "878D95") };

    private static readonly int[] LeastWidths = [8, 16, 16, 16, 24];
    private const int LeastWidth = 14;

    private readonly JalaliMonth month = ready.Month;
    private readonly string name = UnitText.NameInFile(unit.Number);
    private readonly List<List<Cell>> rows = [];
    private bool hasTooLong;

    public Sheet Make()
    {
        Add(Title, ReportText.TitleOf(month));
        var privateLine = report.AnyTheirs ? rows.Count : (int?)null;
        if (report.AnyTheirs)
        {
            Add(Private, ReportText.PrivateFile(name));
        }

        Add(Line, $"{name} · {ReportText.Ready(ready)} {JalaliDate.FromDateOnly(ready.On)}");
        Add(Line, $"همه مبلغ‌ها به {currency.Word} است.{(report.AnyTheirs ? " عدد منفی یعنی بدهکار." : "")}");
        var afterCurrency = rows.Count;

        if (report.AnyTheirs)
        {
            // The monthly account first, also an old one, which the page has last.
            foreach (var account in report.Accounts.OrderBy(account => account.Of.Kind))
            {
                AddAccount(account);
            }
        }
        else
        {
            Add(Line, $"در {month} {name} به نام شما نبود.");
            Add(Line, "برای همین مانده و سهمی از این ماه ندارید. هزینه‌های ساختمان را در زیر ببینید.");
        }

        AddFund();
        AddExpenses();

        if (hasTooLong)
        {
            rows.InsertRange(afterCurrency,
            [
                [new(Line, "مبلغ‌های خیلی بزرگ در این فایل متن است تا هیچ رقمی گرد نشود.")],
                [new(Line, "اکسل این خانه‌ها را در جمع حساب نمی‌کند.")],
            ]);
        }

        var columns = rows.Max(row => row.Count);
        if (privateLine is { } filled)
        {
            rows[filled].AddRange(Enumerable.Repeat(new Cell(Private), columns - 1));
        }

        return new(ReportText.TitleOf(month), [.. Enumerable.Range(0, columns).Select(Width)], rows);
    }

    private void AddAccount(ReportAccount account)
    {
        AddHeading(account.Of.Kind == AccountKind.Monthly ? "حساب ماهانه" : "حساب عمرانی");
        if (account.Began is { } began)
        {
            Add(Line, $"شروع حساب شما در {JalaliDate.FromDateOnly(began)}");
        }

        if (!account.Theirs)
        {
            Add(Line, $"در {month} این حساب به نام شما نبود.");
            return;
        }

        // Only what charged this account: a category used elsewhere in the building is not theirs to know.
        var charged = account.Shares.GroupBy(share => share.Expense!.CategoryId).OrderBy(category => category.Key)
            .Select(category => (Name: categories[category.Key], Amount: category.Sum(share => share.Amount))).ToList();
        var before = JalaliDate.FromDateOnly(month.FirstDay.ToDateOnly().AddDays(-1)).YearMonth;
        var status = currency.Balance(account.End);

        rows.Add(
        [
            new(Header, "واحد"), new(Header, "نقش"), new(Header, EndOf(before)),
            .. charged.Select(category => Typed(category.Name, Header)),
            new(Header, "جمع سهم شما"), new(Header, "پرداخت‌های شما"), new(Header, EndOf(month)), new(Header, "وضعیت"),
        ]);
        rows.Add(
        [
            Typed(Digits.ToPersian(unit.Number), Entry),
            new(Entry, (account.Owner ? "مالک" : "مستأجر") + (account.Of.Old ? "، حساب ماهانه قبلی" : "")),
            .. Figures(Entry),
            new(Entry with { Colour = ColourOf(account.End) ?? Settled }, status.Word),
        ]);
        // The sum of the one row.
        rows.Add([new(Total, "جمع"), new(Total), .. Figures(Total), new(Total)]);

        IEnumerable<Cell> Figures(CellStyle style) =>
        [
            Balance(account.Start, style),
            .. charged.Select(category => Amount(category.Amount, style)),
            Amount(account.Charged, style), Amount(account.Paid, style),
            Balance(account.End, style with { Bold = true }),
        ];
    }

    private void AddFund()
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

    private void AddExpenses()
    {
        AddHeading($"هزینه‌های ساختمان در {month}");
        if (report.Expenses.Count == 0)
        {
            Add(Line, "هزینه‌ای در این ماه نیست");
            return;
        }

        Add(Line, $"«پرداخت‌شده» و «پرداخت‌نشده» درباره پرداخت ساختمان تا امروز ({today}) است، نه سهم شما.");
        string[] headers = ["ردیف", "تاریخ", "حساب", "دسته", "توضیح", "مبلغ", "وضعیت پرداخت", "واحد"];
        rows.Add([.. (report.AnyTheirs ? headers.Append("سهم شما") : headers).Select(header => new Cell(Header, header))]);
        // The page has the newest first.
        foreach (var (index, (expense, share)) in report.Expenses.Reverse().Index())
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
                // One of a single unit is here only when it is of this one.
                new(Entry, expense.Shares is [{ Weight: null }] ? name : "مشترک"),
            ]);
            if (report.AnyTheirs)
            {
                rows[^1].Add(share is { } own ? Amount(own, Entry) : new(Entry, "ندارد"));
            }
        }

        // Nothing under the shares: their sum would add the two accounts together.
        rows.Add([.. rows[^1].Select(_ => new Cell(Total))]);
        rows[^1][0] = new(Total, "جمع");
        rows[^1][5] = Amount(report.Expenses.Sum(row => row.Expense.Amount), Total);
    }

    private void Add(CellStyle style, string text) => rows.Add([new(style, text)]);

    private void AddHeading(string text)
    {
        rows.Add([]);
        Add(Heading, text);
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

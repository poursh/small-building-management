using System.Net;
using System.Text.RegularExpressions;
using BuildingApp.Domain;
using BuildingApp.Persistence;
using DocumentFormat.OpenXml.Spreadsheet;
using Microsoft.EntityFrameworkCore;
using static BuildingApp.Tests.PaymentWorld;
using static BuildingApp.Tests.ReportWorld;
using static BuildingApp.Tests.ResidentHomeTests;
using static BuildingApp.Tests.SettingsWorld;

namespace BuildingApp.Tests;

// The monthly report as an Excel file: docs/design/issue-85/notes.md. All names and amounts are invented.
// The clock of these tests starts at 1405/10/06. Every file read here is also checked by a validator.
public class ReportFileTests
{
    private const string Azar9 = "/report/file?month=1405-09";
    private const string Monthly = "حساب ماهانه";
    private const string Project = "حساب عمرانی";
    private const string Expenses = "هزینه‌های ساختمان در آذر ۱۴۰۵";
    private const string Before = "مانده در پایان\nآبان ۱۴۰۵";
    private const string After = "مانده در پایان\nآذر ۱۴۰۵";
    private const string Share = "جمع سهم شما";
    private const string Paid = "پرداخت‌های شما";
    private const string LargeNote = "مبلغ‌های خیلی بزرگ در این فایل متن است تا هیچ رقمی گرد نشود.";

    [Fact]
    public async Task The_worked_example_of_Azar_for_the_owner_who_lives_there()
    {
        await using var world = await SettingsWorld.Create();
        await Azar(world);

        var file = await Get(await Resident(world, Owner));

        Assert.Equal("گزارش آذر ۱۴۰۵", file.Name);
        object?[][] expected =
        [
            ["گزارش آذر ۱۴۰۵"],
            ["خصوصی: مانده حساب واحد ۳ در این فایل است."],
            ["واحد ۳ · آماده شد: ۱۴۰۵/۱۰/۰۶"],
            ["همه مبلغ‌ها به ریال است. عدد منفی یعنی بدهکار."],
            [Monthly],
            ["واحد", "نقش", Before, "برق مشاعات", "آب", "گاز", "نظافت", "بیمه و سرویس آسانسور", "سایر", Share, Paid, After, "وضعیت"],
            ["۳", "مالک", -1_150_000m, 210_000m, 270_000m, 240_000m, 500_000m, 350_000m, 640_000m, 2_210_000m, 2_500_000m, -860_000m, "بدهکار"],
            ["جمع", null, -1_150_000m, 210_000m, 270_000m, 240_000m, 500_000m, 350_000m, 640_000m, 2_210_000m, 2_500_000m, -860_000m],
            [Project],
            ["واحد", "نقش", Before, "لابی و محوطه", Share, Paid, After, "وضعیت"],
            ["۳", "مالک", 2_000_000m, 1_500_000m, 1_500_000m, 0m, 500_000m, "بستانکار"],
            ["جمع", null, 2_000_000m, 1_500_000m, 1_500_000m, 0m, 500_000m],
            ["موجودی صندوق، جمع امروز (۱۴۰۵/۱۰/۰۶)"],
            ["مبلغ", -12_820_000m, "کسری"],
            ["جمع پایان آذر نیست؛ ثبت‌های پس از آن هم حساب شده است."],
            [Expenses],
            ["«پرداخت‌شده» و «پرداخت‌نشده» درباره پرداخت ساختمان تا امروز (۱۴۰۵/۱۰/۰۶) است، نه سهم شما."],
            ["ردیف", "تاریخ", "حساب", "دسته", "توضیح", "مبلغ", "وضعیت پرداخت", "واحد", "سهم شما"],
            [1m, "۱۴۰۵/۰۹/۰۵", "ماهانه", "گاز", null, 2_880_000m, "پرداخت‌شده", "مشترک", 240_000m],
            [2m, "۱۴۰۵/۰۹/۱۰", "ماهانه", "نظافت", null, 6_000_000m, "پرداخت‌شده", "مشترک", 500_000m],
            [3m, "۱۴۰۵/۰۹/۱۲", "عمرانی", "لابی و محوطه", null, 18_000_000m, "پرداخت‌نشده", "مشترک", 1_500_000m],
            [4m, "۱۴۰۵/۰۹/۱۷", "ماهانه", "برق مشاعات", null, 2_520_000m, "پرداخت‌نشده", "مشترک", 210_000m],
            [5m, "۱۴۰۵/۰۹/۱۹", "ماهانه", "آب", null, 3_240_000m, "پرداخت‌شده", "مشترک", 270_000m],
            [6m, "۱۴۰۵/۰۹/۲۱", "ماهانه", "سایر", "تعمیر شیر آب", 640_000m, "پرداخت‌نشده", "واحد ۳", 640_000m],
            [7m, "۱۴۰۵/۰۹/۲۸", "ماهانه", "بیمه و سرویس آسانسور", null, 4_200_000m, "پرداخت‌شده", "مشترک", 350_000m],
            ["جمع", null, null, null, null, 37_480_000m],
        ];
        Assert.Equal(expected, file.Filled);
        // An empty row before every part.
        Assert.Equal([5, 10, 15, 19], Enumerable.Range(1, file.Rows.Count).Where(row => file.Rows[row - 1].Count == 0));
    }

    [Fact]
    public async Task The_tenant_who_came_in_the_month_and_the_later_buyer()
    {
        await using var world = await SettingsWorld.Create();
        await Azar(world);

        var tenant = await Get(await Resident(world, Tenant));
        var buyer = await Get(await Resident(world, Next));

        Assert.Equal(["شروع حساب شما در ۱۴۰۵/۰۹/۱۵"], tenant.Part(Monthly)[0]);
        Assert.Equal(["۴", "مستأجر", 0m, 210_000m, 270_000m, 350_000m, 830_000m, 1_000_000m, 170_000m, "بستانکار"], tenant.Part(Monthly)[2]);
        Assert.DoesNotContain(tenant.Rows, row => row is [Project, ..]);
        Assert.Equal(["ندارد", "ندارد", "ندارد", 210_000m, 270_000m, 350_000m, null],
            tenant.Part(Expenses).Skip(2).Select(row => row[8]));
        Assert.Equal(36_840_000m, tenant.Part(Expenses)[^1][5]);

        Assert.Equal<object?[]>(
        [
            ["گزارش آذر ۱۴۰۵"],
            ["واحد ۷ · آماده شد: ۱۴۰۵/۱۰/۰۶"],
            ["همه مبلغ‌ها به ریال است."],
            ["در آذر ۱۴۰۵ واحد ۷ به نام شما نبود."],
            ["برای همین مانده و سهمی از این ماه ندارید. هزینه‌های ساختمان را در زیر ببینید."],
            ["موجودی صندوق، جمع امروز (۱۴۰۵/۱۰/۰۶)"],
            ["مبلغ", -12_820_000m, "کسری"],
        ], buyer.Filled.Take(7));
        Assert.Equal(["ردیف", "تاریخ", "حساب", "دسته", "توضیح", "مبلغ", "وضعیت پرداخت", "واحد"], buyer.Part(Expenses)[1]);
        Assert.Equal(6 + 3, buyer.Part(Expenses).Count);
        Assert.Equal(36_840_000m, buyer.Part(Expenses)[^1][5]);
    }

    [Fact]
    public async Task The_owner_of_a_rented_unit_has_the_old_account_in_the_monthly_table_in_tomans()
    {
        await using var world = await SettingsWorld.Create();
        await Dey(world);
        await Spend(world, "آب", "11", "1405/11/01");
        await Later(world, 30);
        await ClosedWorld.Close(world, 11);
        var client = await Resident(world, Owner);
        await Choose(world, client, "toman");

        var file = await Get(client, "/report/file?month=1405-10");

        Assert.Contains(["همه مبلغ‌ها به تومان است. عدد منفی یعنی بدهکار."], file.Filled);
        Assert.Equal(["۵", "مالک، حساب ماهانه قبلی", -30_000m, 0m, 30_000m, 0m, "تسویه"], file.Part(Monthly)[1]);
        Assert.Equal(["۵", "مالک", 50_000m, 120_000m, 120_000m, 0m, -70_000m, "بدهکار"], file.Part(Project)[1]);
        Assert.Equal(2_352_000m, file.Part("هزینه‌های ساختمان در دی ۱۴۰۵")[^1][5]);
        // Bahman, in which the page leaves the old account out too: 1.1 tomans have their decimal.
        var later = await Get(client, "/report/file?month=1405-11");
        Assert.DoesNotContain(later.Rows, row => row is [Monthly, ..]);
        var at = later.Rows.FindIndex(row => row is [1m, ..]);
        Assert.Equal(1.1m, later.Rows[at][5]);
        Assert.Equal("#,##0.0", later.NumberFormat(at, 5));
        Assert.Equal("#,##0", file.NumberFormat(file.Rows.FindIndex(row => row is [1m, ..]), 5));
    }

    // A tenant who buys the unit was still the tenant in the month before.
    [Fact]
    public async Task The_role_is_the_one_at_the_end_of_the_month()
    {
        await using var world = await SettingsWorld.Create();
        var unit = await Rented(world, "1405/09/01");
        await BuyAsTenant(world, unit, "1405/10/05");
        await ClosedWorld.Close(world);

        var file = await Get(await Resident(world, Tenant));

        Assert.Equal("مستأجر", file.Part(Monthly)[1][1]);
        Assert.Equal(["در آذر ۱۴۰۵ این حساب به نام شما نبود."], file.Part(Project)[0]);
    }

    // Then they let it to someone else, so that what is left on the monthly account is the old one.
    [Fact]
    public async Task The_old_account_of_a_tenant_who_bought_the_unit_and_let_it_is_of_a_tenant()
    {
        await using var world = await SettingsWorld.Create();
        var unit = await Rented(world, "1405/09/01");
        await Spend(world, "آب", "1000", "1405/09/10");
        await BuyAsTenant(world, unit, "1405/10/02");
        await world.Change($"/manager/units/{unit}/tenant", "1405/10/04", NextName, Next);
        await ClosedWorld.Close(world);
        await Later(world, 30);
        await ClosedWorld.Close(world, 10);
        var client = await Resident(world, Tenant);

        // At the end of Azar the tenant, at the end of Dey the owner.
        Assert.Equal(["۳", "مستأجر، حساب ماهانه قبلی", 0m, 1_000m, 1_000m, 0m, -1_000m, "بدهکار"], (await Get(client)).Part(Monthly)[1]);
        Assert.Equal("مالک، حساب ماهانه قبلی", (await Get(client, "/report/file?month=1405-10")).Part(Monthly)[1][1]);
    }

    [Fact]
    public async Task An_opening_balance_alone_is_there_before_and_at_the_end()
    {
        await using var world = await SettingsWorld.Create();
        var unit = await world.Unit("1");
        await world.SaveBalances("5000", (await world.Holding(unit, AccountKind.Monthly), "700", "owes"));
        await ClosedWorld.Close(world);

        var file = await Get(await Resident(world, Owner));

        Assert.Equal(["۱", "مالک", -700m, 0m, 0m, -700m, "بدهکار"], file.Part(Monthly)[1]);
        Assert.Equal(["۱", "مالک", 0m, 0m, 0m, 0m, "تسویه"], file.Part(Project)[1]);
        Assert.Equal(["مبلغ", 5_000m], file.Part("موجودی صندوق، جمع امروز (۱۴۰۵/۱۰/۰۶)")[0]);
        Assert.Equal(["هزینه‌ای در این ماه نیست"], Assert.Single(file.Part(Expenses)));
    }

    [Fact]
    public async Task Each_row_and_column_adds_up_and_agrees_with_the_page()
    {
        await using var world = await SettingsWorld.Create();
        await Azar(world);
        await Later(world, 30);
        await Spend(world, "آب", "1234567", "1405/10/08");
        await Spend(world, "آب", "70", "1405/10/08", description: "دومی");
        await ClosedWorld.Close(world, 10);

        foreach (var phone in new[] { Owner, Tenant, Next })
        {
            var client = await Resident(world, phone);
            foreach (var month in new[] { "1405-09", "1405-10" })
            {
                var file = await Get(client, $"/report/file?month={month}");
                var page = await TestApp.Read(await client.GetAsync($"/report?month={month}"));
                foreach (var part in new[] { file.Part(Monthly), file.Part(Project) }.Where(part => part.Count > 1))
                {
                    var (row, totals) = (part[^2], part[^1]);
                    Assert.Equal(row.Skip(2).SkipLast(1), totals.Skip(2).SkipLast(1));
                    var amounts = row.OfType<decimal>().ToList();
                    Assert.Equal(amounts[^1], amounts[0] + amounts[^2] - amounts[^3]);
                    Assert.Equal(amounts[^3], amounts[1..^3].Sum());
                    Assert.All(new[] { amounts[0], amounts[^1], amounts[^2], amounts[^3] }, amount =>
                        Assert.Contains($">{Currency.Rial.Amount((long)Math.Abs(amount))}", page));
                }

                var list = file.Rows.Where(row => row is [decimal, ..]).ToList();
                Assert.Equal(Enumerable.Range(1, list.Count).Select(number => (object?)(decimal)number), list.Select(row => row[0]));
                Assert.Equal(list.Count, Regex.Count(page, "class=\"list-row entry\""));
                Assert.Equal(list.Sum(row => (decimal)row[5]!), file.Rows[^1][5]);
                Assert.Contains($">{Currency.Rial.Amount((long)(decimal)file.Rows[^1][5]!)}", page);
            }

            // Two of one day, in the order they were saved, are one column.
            var dey = await Get(client, "/report/file?month=1405-10");
            Assert.Equal([null, "دومی"], dey.Rows.Where(row => row is [decimal, ..]).Select(row => row[4]));
            Assert.Single(dey.Part(Monthly).SelectMany(row => row), cell => cell is "آب");
        }
    }

    [Theory]
    [InlineData("rial", "", 999_999_999_999_999, null)]
    [InlineData("rial", "", 1_000_000_000_000_000, "1,000,000,000,000,000")]
    [InlineData("toman", "", 999_999_999_999_999, null)]
    [InlineData("toman", "", 1_000_000_000_000_000, "100,000,000,000,000")]
    [InlineData("toman", "", 1_000_000_000_000_001, "100,000,000,000,000.1")]
    [InlineData("rial", "-", 999_999_999_999_999, null)]
    [InlineData("rial", "-", 1_000_000_000_000_000, "-1,000,000,000,000,000")]
    [InlineData("toman", "-", 999_999_999_999_999, null)]
    [InlineData("toman", "-", 1_000_000_000_000_000, "-100,000,000,000,000")]
    public async Task An_amount_of_more_than_fifteen_digits_is_a_text(string currency, string sign, long amount, string? text)
    {
        await using var world = await SettingsWorld.Create();
        var unit = await world.Unit("2");
        await world.SaveBalances($"{amount}",
            (await world.Holding(unit, AccountKind.Monthly), $"{amount}", sign == "" ? "credit" : "owes"));
        await ClosedWorld.Close(world);
        var client = await Resident(world, Owner);
        await Choose(world, client, currency);

        var file = await Get(client);

        var number = Currency.Known(currency)!.Exact(amount);
        object cell = text ?? (object)(sign == "" ? number : -number);
        Assert.Equal(["۲", "مالک", cell, 0m, 0m, cell, sign == "" ? "بستانکار" : "بدهکار"], file.Part(Monthly)[1]);
        Assert.Equal(["جمع", null, cell, 0m, 0m, cell, null], file.Part(Monthly)[2]);
        Assert.Equal(text is null ? [] : [LargeNote, "اکسل این خانه‌ها را در جمع حساب نمی‌کند."],
            file.Filled.Skip(4).TakeWhile(row => row[0] is not Monthly).Select(row => row[0]));
        // As wide as the number and two more, and never cut short: the third column is the balance.
        var length = (text ?? number.ToString("#,##0.#", System.Globalization.CultureInfo.InvariantCulture)).Length
            + (text is null ? sign.Length : 0);
        Assert.Equal((Math.Max(length + 2, 16) * 7 + 5) / 7d, file.Widths[2], 0.01);
        // An amount always has one line.
        var start = file.Rows.FindIndex(row => row.Count > 0 && row[0] is Monthly);
        Assert.Equal([18d, 18d], file.Sheet.Descendants<Row>().Skip(start + 2).Take(2).Select(row => row.Height!.Value));
    }

    [Fact]
    public async Task What_people_typed_is_text_as_they_typed_it()
    {
        string[] descriptions = ["=1+1", "+98 21", "-5", "@A1", "a & b <c>", "🔧 ابزار", "_x0041_", "=جمع"];
        await using var world = await SettingsWorld.Create();
        await world.Unit("-5/B");
        foreach (var description in descriptions)
        {
            await Spend(world, "آب", "10", "1405/09/10", description: description);
        }

        await Spend(world, "آب", "10", "1405/09/10", description: "before");
        await world.InDatabase(async database =>
        {
            (await database.Expenses.OrderBy(expense => expense.Id).LastAsync()).Description = "a\u0001\0b\uFFFF";
            (await database.ExpenseCategories.SingleAsync(category => category.Name == "آب")).Name = "=SUM(A1)";
            return await database.SaveChangesAsync();
        });
        await ClosedWorld.Close(world);

        var response = await (await Resident(world, Owner)).GetAsync(Azar9);
        var file = new SheetFile(await response.Content.ReadAsByteArrayAsync());

        Assert.Equal([.. descriptions, "ab"], file.Rows.Where(row => row is [decimal, ..]).Select(row => (string)row[4]!));
        // Each is read in its own direction, as on the page: 1 is from left to right.
        Assert.Equal([1, 1, 1, 1, 1, 2, 1, 2, 1], Enumerable.Range(0, file.Rows.Count).Where(row => file.Rows[row] is [decimal, ..])
            .Select(row => (int)file.Format(row, 4).Alignment!.ReadingOrder!.Value));
        Assert.Equal("=SUM(A1)", file.Part(Monthly)[0][3]);
        // Excel shows the signs of an isolate, which the page has here, as boxes.
        Assert.Equal("خصوصی: مانده حساب واحد \u200E-۵/B\u200E در این فایل است.", file.Rows[1][0]);
        Assert.Equal("-۵/B", file.Part(Monthly)[1][0]);
        Assert.Equal("report-1405-09-unit--5-B.xlsx", response.Content.Headers.ContentDisposition!.FileNameStar);
        Assert.Empty(file.Sheet.Descendants<CellFormula>());
        foreach (var (row, column) in file.Rows.SelectMany((row, at) => row.Select((_, column) => (at, column))))
        {
            var quoted = file.Rows[row][column] is string text && "=+-@".Contains(text[0]);
            Assert.Equal(quoted, file.Format(row, column).QuotePrefix?.Value ?? false);
        }
    }

    [Fact]
    public async Task The_answer_is_a_private_attachment_and_leaves_nothing_on_the_server()
    {
        await using var world = await SettingsWorld.Create();
        await world.Unit("طبقه 2");
        await world.Unit("3");
        await ClosedWorld.Close(world);
        var client = await Resident(world, Owner);
        var three = await world.InDatabase(database => database.Units.Where(unit => unit.Number == "3").Select(unit => unit.Id).SingleAsync());
        string[] Stored() => Directory.GetFiles(world.App.DataFolder, "*", SearchOption.AllDirectories);
        var stored = Stored();

        var response = await client.GetAsync($"{Azar9}&unit={three}");
        var named = await world.InDatabase(database => database.Units.Where(unit => unit.Number != "3").Select(unit => unit.Id).SingleAsync());
        var persian = await client.GetAsync($"{Azar9}&unit={named}");

        Assert.Equal("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", response.Content.Headers.ContentType!.ToString());
        Assert.Equal("attachment", response.Content.Headers.ContentDisposition!.DispositionType);
        Assert.Equal("report-1405-09-unit-3.xlsx", response.Content.Headers.ContentDisposition.FileName);
        Assert.Equal("private, no-store", string.Join(", ", response.Headers.GetValues("Cache-Control").Single().Split(", ").Order().Reverse()));
        Assert.Equal("nosniff", response.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.Equal("report-1405-09-unit-طبقه-2.xlsx", persian.Content.Headers.ContentDisposition!.FileNameStar);
        Assert.Matches("^[ -~]+$", persian.Content.Headers.ContentDisposition.FileName!);
        Assert.Equal(stored.Order(), Stored().Order());
    }

    [Theory]
    [InlineData("")]
    [InlineData("?month=")]
    [InlineData("?month=1405-10")] // open
    [InlineData("?month=1405-08")] // before the records
    [InlineData("?month=1405-13")]
    [InlineData("?month=1405-9")]
    [InlineData("?month=%DB%B1%DB%B4%DB%B0%DB%B5-%DB%B0%DB%B9")] // Persian digits
    [InlineData("?month=azar")]
    [InlineData("?month=1405-09&month=1405-09")]
    [InlineData("?month=1405-09&month=")]
    [InlineData("?month=&month=1405-09")]
    [InlineData("?month=1405-09&unit=")]
    [InlineData("?month=1405-09&unit=a")]
    [InlineData("?month=1405-09&unit=999")]
    [InlineData("?month=1405-09&unit=2")] // another's
    public async Task A_month_or_unit_without_a_report_for_them_is_not_found(string query)
    {
        await using var world = await SettingsWorld.Create();
        Assert.Equal(1, await world.Unit("1"));
        Assert.Equal(2, await world.Unit("2", NextName, Next));
        await ClosedWorld.Close(world);
        var client = await Resident(world, Owner);
        await Get(client, $"{Azar9}&unit=1");

        await NotFound(client, $"/report/file{query}");
    }

    [Fact]
    public async Task A_visitor_and_a_manager_are_refused_as_on_the_page()
    {
        await using var world = await SettingsWorld.Create();
        await world.Unit("1");
        await ClosedWorld.Close(world);

        var visitor = await world.App.Client().GetAsync(Azar9);
        var manager = await world.Manager.GetAsync(Azar9);
        var page = await world.Manager.GetAsync("/report?month=1405-09");

        Assert.StartsWith("/sign-in", TestApp.PathOf(visitor.Headers.Location));
        Assert.Equal((HttpStatusCode.Forbidden, HttpStatusCode.Forbidden), (page.StatusCode, manager.StatusCode));
        Assert.Equal(await TestApp.Read(page), await TestApp.Read(manager));
    }

    [Fact]
    public async Task A_manager_who_is_a_resident_gets_only_their_own_unit()
    {
        await using var world = await SettingsWorld.Create();
        var own = await world.Unit("2", "مدیر نمونه", TestApp.Manager);
        var other = await world.Unit("1");
        await Spend(world, "سایر", "777", "1405/09/10", unit: other);
        await ClosedWorld.Close(world);
        var client = world.App.Client();
        await TestApp.SignIn(client, TestApp.Manager, TestApp.Password);

        var file = await Get(client, $"{Azar9}&unit={own}");

        Assert.Equal("۲", file.Part(Monthly)[1][0]);
        Assert.Equal(["هزینه‌ای در این ماه نیست"], file.Part(Expenses)[0]);
        await NotFound(client, $"{Azar9}&unit={other}");
    }

    [Fact]
    public async Task A_reopened_month_has_no_file_until_it_is_closed_again_with_the_corrected_figures()
    {
        await using var world = await SettingsWorld.Create();
        var unit = await world.Unit("1");
        await ClosedWorld.Close(world);
        var client = await Resident(world, Owner);
        await Get(client);

        await ClosedWorld.Reopen(world);
        await NotFound(client, Azar9);

        await Pay(world, unit, "400", "1405/09/12");
        world.Clock.Advance(TimeSpan.FromHours(20));
        await ClosedWorld.Close(world);
        var file = await Get(await Resident(world, Owner));

        Assert.Contains(["واحد ۱ · به‌روز شد: ۱۴۰۵/۱۰/۰۷"], file.Filled);
        Assert.Equal(["۱", "مالک", 0m, 0m, 400m, 400m, "بستانکار"], file.Part(Monthly)[1]);
        Assert.Contains("موجودی صندوق، جمع امروز (۱۴۰۵/۱۰/۰۷)", file.Filled.Select(row => row[0]));
    }

    // The month is reopened, corrected and closed again between any two reads of one file.
    [Fact]
    public async Task A_file_never_mixes_the_figures_from_before_and_after_a_correction()
    {
        var before = new ReportPageTests.BeforeRead();
        await using var world = await SettingsWorld.Create(before.AddTo);
        var unit = await world.Unit("1");
        await ClosedWorld.Close(world);
        var holding = await world.Holding(unit, AccountKind.Monthly);
        var client = await Resident(world, Owner);

        for (var read = 1; ; read++)
        {
            before.Make(read, async () =>
            {
                await ClosedWorld.Reopen(world);
                await world.InDatabase(async database =>
                {
                    database.Payments.Add(new()
                    {
                        UnitId = unit, HoldingId = holding, Date = Day(9, 10), Amount = 1, Token = Guid.NewGuid(),
                    });
                    return await database.SaveChangesAsync();
                });
                await ClosedWorld.Close(world);
            });
            var file = await Get(client);
            if (!before.Made)
            {
                Assert.True(read > 10, $"Only {read} reads");
                break;
            }

            // Each correction adds one rial: the payments, the end balance and the fund are the same number.
            var fund = file.Rows.Single(row => row is ["مبلغ", ..])[1];
            Assert.Contains((decimal)fund!, new decimal[] { read - 1, read });
            Assert.Equal((read, fund, fund), (read, file.Part(Monthly)[1][4], file.Part(Monthly)[1][5]));
            Assert.Contains(fund is 0m ? "آماده شد" : "به‌روز شد", (string)file.Rows[2][0]!);
        }
    }

    // Unit 1 is rented, with a tenant before this one; unit 2 is the neighbour. Each has amounts, texts and
    // categories that only they may see.
    [Fact]
    public async Task No_part_of_the_file_has_anything_of_another_unit_or_an_earlier_holder()
    {
        await using var world = await SettingsWorld.Create();
        var one = await world.Unit("1");
        var two = await world.Unit("2", "هوشنگ خیالی", "09120000021");
        await world.Change($"/manager/units/{one}/tenant", "1405/09/01", TenantName, Tenant);
        await world.SaveBalances("", (await world.Holding(one, AccountKind.Monthly), "555003", "owes"),
            (await world.Holding(two, AccountKind.Monthly), "444004", "credit"));
        await Spend(world, "سایر", "777001", "1405/09/10", description: "یادداشت مستأجر پیشین", unit: one);
        await Spend(world, "تلفن", "888005", "1405/09/22", description: "یادداشت همسایه", unit: two);
        await Spend(world, "تلفن", "888006", "1405/09/23", kind: "project", description: "یادداشت همسایه", unit: two);
        // Paid, so that the fund is not what the two units paid together.
        await Spend(world, "آب", "2000", "1405/09/25", paid: true);
        await Pay(world, one, "666002", "1405/09/12");
        await Pay(world, two, "666007", "1405/09/12");
        await world.Change($"/manager/units/{one}/change-tenant", "1405/09/20", NextName, Next);
        await Pay(world, one, "300", "1405/09/26", phone: Next);
        await ClosedWorld.Close(world);

        var content = await (await (await Resident(world, Next)).GetAsync($"{Azar9}&unit={one}")).Content.ReadAsByteArrayAsync();

        Assert.Equal(["۱", "مستأجر", 0m, 1_000m, 1_000m, 300m, -700m, "بدهکار"], new SheetFile(content).Part(Monthly)[2]);
        var parts = SheetFile.Parts(content);
        Assert.Equal(
            ["[Content_Types].xml", "_rels/.rels", "xl/_rels/workbook.xml.rels", "xl/sharedStrings.xml", "xl/styles.xml", "xl/workbook.xml", "xl/worksheets/sheet1.xml"],
            parts.Keys.Order(StringComparer.Ordinal));
        string[] secrets =
        [
            "555003", "444004", "777001", "888005", "888006", "666002", "666007", "یادداشت", "همسایه", "تلفن", "سایر",
            OwnerName, TenantName, NextName, "هوشنگ خیالی", "0912", "مدیر",
            // What the two units paid together, for the month.
            "1332309", "1332009",
        ];
        foreach (var (name, text) in parts)
        {
            var plain = string.Concat(Digits.ToLatin(text).Where(c => c is not (',' or '\u066C')));
            Assert.All(secrets, secret => Assert.False(plain.Contains(secret), $"{name} has {secret}"));
            Assert.DoesNotContain("hidden", text, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("comment", text, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("creator", text, StringComparison.OrdinalIgnoreCase);
        }

        // The neighbour's file has the neighbour's, so that their absence above means something.
        var neighbour = string.Concat(SheetFile.Parts(await (await (await Resident(world, "09120000021")).GetAsync(Azar9))
            .Content.ReadAsByteArrayAsync()).Values);
        Assert.All(new[] { "444004", "888005", "888006", "666007", "یادداشت همسایه", "تلفن" }, own => Assert.Contains(own, neighbour));
        Assert.DoesNotContain("777001", neighbour);
    }

    [Fact]
    public async Task The_sheet_looks_and_prints_as_designed()
    {
        await using var world = await SettingsWorld.Create();
        await Azar(world);

        var file = await Get(await Resident(world, Owner));

        var view = file.Sheet.Descendants<SheetView>().Single();
        Assert.True(view.RightToLeft!.Value);
        Assert.False(view.ShowGridLines!.Value);
        Assert.Empty(view.Elements<Pane>());
        Assert.Empty(file.Sheet.Descendants<MergeCell>());
        // Title, private line, two lines, empty row, heading, header of three lines, the row and its total.
        Assert.Equal([28.8, 18, 18, 18, 18, 23.4, 51, 18, 18], file.Sheet.Descendants<Row>().Take(9).Select(row => Math.Round(row.Height!.Value, 2)));
        Assert.All(file.Sheet.Descendants<Row>(), row => Assert.True(row.CustomHeight!.Value));
        var print = file.Sheet.Descendants<PageSetup>().Single();
        Assert.Equal((9u, "landscape", 0u), (print.PaperSize!.Value, print.Orientation!.InnerText, print.FitToHeight!.Value));
        Assert.True(file.Sheet.Descendants<PageSetupProperties>().Single().FitToPage!.Value);
        Assert.Equal("&Lصفحه &P از &N&R&A", file.Sheet.Descendants<OddFooter>().Single().Text);

        var row = file.Rows.FindIndex(cells => cells is [Monthly, ..]) + 2;
        Assert.Equal(["C40F2C", "0A1317", "0A1317", "C40F2C", "C40F2C"], new[] { 2, 3, 10, 11, 12 }.Select(column => file.Colour(row, column)));
        Assert.Equal(["C40F2C", "C40F2C"], new[] { 2, 11 }.Select(column => file.Colour(row + 1, column)));
        row = file.Rows.FindIndex(cells => cells is [Project, ..]) + 2;
        Assert.Equal(["0B7421", "0B7421", "0B7421"], new[] { 2, 6, 7 }.Select(column => file.Colour(row, column)));
        row = file.Rows.FindIndex(cells => cells is ["مبلغ", ..]);
        Assert.Equal(["C40F2C", "C40F2C"], new[] { 1, 2 }.Select(column => file.Colour(row, column)));
        // The fill of the private line goes on to the last column.
        Assert.Equal(13, file.Rows[1].Count);
        Assert.All(Enumerable.Range(0, 13), column => Assert.Equal(file.Format(1, 0).FillId!.Value, file.Format(1, column).FillId!.Value));
        // The minus stands before the number.
        Assert.Equal(1u, file.Format(7, 2).Alignment!.ReadingOrder!.Value);
        // Everything is at the right. A number is by itself: Excel shows one with "right" at the left of this sheet.
        Assert.All(Enumerable.Range(0, 13), column => Assert.Equal(file.Rows[7][column] is decimal ? null : "right",
            file.Format(7, column).Alignment!.Horizontal?.InnerText));
        // Excel does not follow the alignment of the first style.
        Assert.DoesNotContain(file.Sheet.Descendants<Cell>(), cell => cell.StyleIndex!.Value == 0);
        Assert.Equal([8, 16, 16, 16, 24, 14], file.Widths.Take(6).Select(width => (int)width));
    }

    [Fact]
    public async Task The_page_leads_to_the_file_of_the_month_and_unit_it_shows()
    {
        await using var world = await SettingsWorld.Create();
        var (three, _, seven) = await Azar(world);
        var client = await Resident(world, Owner);

        foreach (var (address, href) in new[]
                 {
                     ("/report", Azar9), ("/report?month=1405-09", Azar9), ($"/report?unit={three}", $"{Azar9}&unit={three}"),
                 })
        {
            var html = await CurrencySteps.Get(client, address);
            var link = Regex.Match(html, "<a class=\"button secondary no-print\"[^>]*>").Value;
            Assert.Contains($"href=\"{href}\"", link);
            Assert.Contains("data-enhance-nav=\"false\"", link);
            // With it a browser could show a failed download in place of the page of the refusal.
            Assert.DoesNotContain("download=", link);
            Assert.DoesNotContain(" download ", link);
            Assert.Contains("aria-describedby=\"file-help\"", link);
            Assert.Contains($"{link}دانلود گزارش آذر ۱۴۰۵ (اکسل)</a>", html);
            Assert.Contains("<p id=\"file-help\" class=\"field-help no-print\">خصوصی: مانده حساب واحد ۳ در این فایل است.</p>", html);
            Assert.InRange(html.IndexOf(link, StringComparison.Ordinal), html.IndexOf("همه ردیف‌ها در", StringComparison.Ordinal),
                html.IndexOf("<h2 class=\"section\">هزینه‌های ساختمان", StringComparison.Ordinal));
        }

        var buyer = await CurrencySteps.Get(await Resident(world, Next), $"/report?unit={seven}");
        Assert.Contains($"href=\"{Azar9}&unit={seven}\"", buyer);
        Assert.DoesNotContain("file-help", buyer);

        await ClosedWorld.Reopen(world);
        Assert.DoesNotContain("/report/file", await CurrencySteps.Get(client, "/report"));
    }

    internal static async Task BuyAsTenant(SettingsWorld world, int unit, string date)
    {
        // A person the application knows has a password already.
        var address = $"/manager/units/{unit}/change-owner";
        var review = await TestApp.Submit(world.Manager, address, new()
        {
            ["Input.Date"] = date, ["Input.Name"] = TenantName, ["Input.Phone"] = Tenant, ["Input.Password"] = "",
        });
        Assert.Equal(HttpStatusCode.Redirect, (await world.Save(address, await review.Content.ReadAsStringAsync())).StatusCode);
    }

    // The session has the choice once it is checked again, which takes time to pass.
    internal static async Task Choose(SettingsWorld world, HttpClient client, string currency)
    {
        await CurrencySteps.Choose(client, currency);
        world.Clock.Advance(TimeSpan.FromSeconds(1));
    }

    private static async Task<SheetFile> Get(HttpClient client, string address = Azar9)
    {
        var response = await client.GetAsync(address);
        Assert.Equal((address, HttpStatusCode.OK), (address, response.StatusCode));
        return new(await response.Content.ReadAsByteArrayAsync());
    }
}

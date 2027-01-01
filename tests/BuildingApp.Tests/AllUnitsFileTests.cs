using System.Net;
using BuildingApp.Domain;
using BuildingApp.Persistence;
using BuildingApp.Residents;
using DocumentFormat.OpenXml.Spreadsheet;
using Microsoft.EntityFrameworkCore;
using static BuildingApp.Tests.PaymentWorld;
using static BuildingApp.Tests.ReportFileTests;
using static BuildingApp.Tests.ReportWorld;
using static BuildingApp.Tests.ResidentHomeTests;
using static BuildingApp.Tests.SettingsWorld;

namespace BuildingApp.Tests;

// The table of all units for the manager as an Excel file: docs/design/issue-86/notes.md. All names and amounts
// are invented. The clock of these tests starts at 1405/10/06. Every file read here is also checked by a
// validator, and its sums against each other and against what is stored.
public class AllUnitsFileTests
{
    private const string Azar9 = "/manager/settings/months/1405-09/file";
    private const string Dey10 = "/manager/settings/months/1405-10/file";
    private const string Monthly = "حساب ماهانه";
    private const string Project = "حساب عمرانی";
    private const string Expenses = "هزینه‌های ساختمان در آذر ۱۴۰۵";
    private const string Before = "مانده در پایان\nآبان ۱۴۰۵";
    private const string After = "مانده در پایان\nآذر ۱۴۰۵";
    private const string Share = "جمع سهم";
    private const string Paid = "پرداخت‌ها";

    [Fact]
    public async Task The_worked_example_of_Azar()
    {
        await using var world = await SettingsWorld.Create();
        await Azar(world);

        var file = await Get(world, Azar9);

        Assert.Equal("همه واحدها آذر ۱۴۰۵", file.Name);
        static string Number(int unit) => Digits.ToPersian($"{unit}");
        List<object?[]> expected =
        [
            ["گزارش همه واحدها، آذر ۱۴۰۵"],
            ["خصوصی: مانده همه واحدها در این فایل است. فقط برای مدیر است."],
            ["آماده شد: ۱۴۰۵/۱۰/۰۶"],
            ["همه مبلغ‌ها به ریال است. عدد منفی یعنی بدهکار."],
            ["نقش هر نفر، وضعیت پایان آذر ۱۴۰۵ است."],
            [Monthly],
            ["واحد", "نقش", Before, "برق مشاعات", "آب", "گاز", "نظافت", "بیمه و سرویس آسانسور", "سایر", Share, Paid, After, "وضعیت"],
        ];
        for (var unit = 1; unit <= 12; unit++)
        {
            expected.AddRange(unit switch
            {
                3 => [["۳", "مالک", -1_150_000m, 210_000m, 270_000m, 240_000m, 500_000m, 350_000m, 640_000m, 2_210_000m, 2_500_000m, -860_000m, "بدهکار"]],
                4 =>
                [
                    ["۴", "مستأجر", 0m, 210_000m, 270_000m, 0m, 0m, 350_000m, 0m, 830_000m, 1_000_000m, 170_000m, "بستانکار"],
                    ["۴", "مالک، حساب ماهانه قبلی", 0m, 0m, 0m, 240_000m, 500_000m, 0m, 0m, 740_000m, 0m, -740_000m, "بدهکار"],
                ],
                // Unit 7 was sold after the month, so its row is of the owner of Azar.
                _ => new object?[][]
                {
                    [Number(unit), "مالک", 0m, 210_000m, 270_000m, 240_000m, 500_000m, 350_000m, 0m, 1_570_000m, 0m, -1_570_000m, "بدهکار"],
                },
            });
        }

        expected.Add(["جمع", null, -1_150_000m, 2_520_000m, 3_240_000m, 2_880_000m, 6_000_000m, 4_200_000m, 640_000m, 19_480_000m, 3_500_000m, -17_130_000m]);
        expected.AddRange([[Project], ["واحد", "نقش", Before, "لابی و محوطه", Share, Paid, After, "وضعیت"]]);
        for (var unit = 1; unit <= 12; unit++)
        {
            expected.Add(unit == 3
                ? ["۳", "مالک", 2_000_000m, 1_500_000m, 1_500_000m, 0m, 500_000m, "بستانکار"]
                : [Number(unit), "مالک", 0m, 1_500_000m, 1_500_000m, 0m, -1_500_000m, "بدهکار"]);
        }

        expected.AddRange(
        [
            ["جمع", null, 2_000_000m, 18_000_000m, 18_000_000m, 0m, -16_000_000m],
            ["موجودی صندوق، جمع امروز (۱۴۰۵/۱۰/۰۶)"],
            ["مبلغ", -12_820_000m, "کسری"],
            ["جمع پایان آذر نیست؛ ثبت‌های پس از آن هم حساب شده است."],
            [Expenses],
            ["«پرداخت‌شده» و «پرداخت‌نشده» درباره پرداخت ساختمان تا امروز (۱۴۰۵/۱۰/۰۶) است، نه پرداخت واحدها."],
            ["ردیف", "تاریخ", "حساب", "دسته", "توضیح", "مبلغ", "وضعیت پرداخت", "واحد"],
            [1m, "۱۴۰۵/۰۹/۰۵", "ماهانه", "گاز", null, 2_880_000m, "پرداخت‌شده", "مشترک"],
            [2m, "۱۴۰۵/۰۹/۱۰", "ماهانه", "نظافت", null, 6_000_000m, "پرداخت‌شده", "مشترک"],
            [3m, "۱۴۰۵/۰۹/۱۲", "عمرانی", "لابی و محوطه", null, 18_000_000m, "پرداخت‌نشده", "مشترک"],
            [4m, "۱۴۰۵/۰۹/۱۷", "ماهانه", "برق مشاعات", null, 2_520_000m, "پرداخت‌نشده", "مشترک"],
            [5m, "۱۴۰۵/۰۹/۱۹", "ماهانه", "آب", null, 3_240_000m, "پرداخت‌شده", "مشترک"],
            [6m, "۱۴۰۵/۰۹/۲۱", "ماهانه", "سایر", "تعمیر شیر آب", 640_000m, "پرداخت‌نشده", "واحد ۳"],
            [7m, "۱۴۰۵/۰۹/۲۸", "ماهانه", "بیمه و سرویس آسانسور", null, 4_200_000m, "پرداخت‌شده", "مشترک"],
            ["جمع", null, null, null, null, 37_480_000m],
        ]);
        Assert.Equal(expected, file.Filled);
        await SameAsTheirOwn(world, file, 9, (Owner, 2), (Tenant, 1), (Next, 0), ("09120000014", 20));
    }

    [Fact]
    public async Task A_month_in_which_the_tenant_changed_in_tomans()
    {
        await using var world = await SettingsWorld.Create();
        await TenantChanged(world);
        await Choose(world, world.Manager, "toman");

        var file = await Get(world, Dey10);

        Assert.Contains(["همه مبلغ‌ها به تومان است. عدد منفی یعنی بدهکار."], file.Filled);
        SameRows(
        [
            ["واحد", "نقش", "مانده در پایان\nآذر ۱۴۰۵", "آب", "نظافت", Share, Paid, "مانده در پایان\nدی ۱۴۰۵", "وضعیت"],
            ["۱", "مالک", -50_000m, 108_189.1m, 200_000m, 308_189.1m, 400_000m, 41_810.9m, "بستانکار"],
            ["۲", "مستأجر", 0m, 0m, 200_000m, 200_000m, 200_000m, 0m, "تسویه"],
            ["۲", "مستأجر پیشین تا ۱۴۰۵/۱۰/۱۲", -120_000m, 108_189.1m, 0m, 108_189.1m, 0m, -228_189.1m, "بدهکار"],
            ["۲", "مالک، حساب ماهانه قبلی", -30_000m, 0m, 0m, 0m, 0m, -30_000m, "بدهکار"],
            ["۳", "مالک", 0m, 108_189.1m, 200_000m, 308_189.1m, 0m, -308_189.1m, "بدهکار"],
            ["جمع", null, -200_000m, 324_567.3m, 600_000m, 924_567.3m, 600_000m, -524_567.3m, null],
        ], file.Part(Monthly));
        // Nothing was charged to it, so it has no category.
        SameRows(
        [
            ["واحد", "نقش", "مانده در پایان\nآذر ۱۴۰۵", Share, Paid, "مانده در پایان\nدی ۱۴۰۵", "وضعیت"],
            ["۱", "مالک", 0m, 0m, 0m, 0m, "تسویه"], ["۲", "مالک", 0m, 0m, 0m, 0m, "تسویه"], ["۳", "مالک", 0m, 0m, 0m, 0m, "تسویه"],
            ["جمع", null, 0m, 0m, 0m, 0m, null],
        ], file.Part(Project));
        Assert.Equal(924_567.3m, file.Rows[^1][5]);
        var row = file.Rows.FindIndex(cells => cells is ["۱", ..]);
        Assert.Equal(("#,##0.0", "#,##0"), (file.NumberFormat(row, 3), file.NumberFormat(row, 4)));
        // The manager's choice alone counts here.
        await Choose(world, world.Manager, "rial");
        await SameAsTheirOwn(world, await Get(world, Dey10), 10, (Owner, 2), (Next, 1), ("09120000021", 4));
    }

    // Who left in the month had it in their name for a part of it; who left before is there while something is open.
    [Fact]
    public async Task Someone_who_had_left_is_there_while_there_is_something_of_theirs()
    {
        await using var world = await SettingsWorld.Create();
        var unit = await world.Unit("10");
        await world.Unit("9", TenantName, Tenant);
        await Spend(world, "آب", "2000", "1405/09/10");
        await Spend(world, "سایر", "500", "1405/09/10", kind: "project", unit: unit);
        await Pay(world, unit, "1000", "1405/09/12");
        await world.Change($"/manager/units/{unit}/change-owner", "1405/09/20", NextName, Next);
        await ClosedWorld.Close(world);
        await Later(world, 30);
        await Pay(world, unit, "500", "1405/10/10", kind: "project", phone: Owner);
        await ClosedWorld.Close(world, 10);
        await Later(world, 30);
        await ClosedWorld.Close(world, 11);

        var azar = await Get(world, Azar9);
        // In the order of the application, in which 9 comes before 10.
        SameRows(
        [
            ["۹", "مالک", 0m, 1_000m, 1_000m, 0m, -1_000m, "بدهکار"],
            ["۱۰", "مالک", 0m, 0m, 0m, 0m, 0m, "تسویه"],
            // Settled before and at the end, and still with entries.
            ["۱۰", "مالک پیشین تا ۱۴۰۵/۰۹/۱۹", 0m, 1_000m, 1_000m, 1_000m, 0m, "تسویه"],
        ], azar.Part(Monthly).Skip(1).SkipLast(1));
        SameRows(
        [
            ["۹", "مالک", 0m, 0m, 0m, 0m, 0m, "تسویه"],
            ["۱۰", "مالک", 0m, 0m, 0m, 0m, 0m, "تسویه"],
            ["۱۰", "مالک پیشین تا ۱۴۰۵/۰۹/۱۹", 0m, 500m, 500m, 0m, -500m, "بدهکار"],
        ], azar.Part(Project).Skip(1).SkipLast(1));
        Assert.Equal("واحد ۱۰", azar.Rows.Single(row => row is [decimal, _, "عمرانی", ..])[7]);

        // Owing at the start and settled at the end.
        var dey = await Get(world, Dey10);
        Assert.Equal(["مالک", "مالک"], Roles(dey, Monthly));
        Assert.Equal(["۱۰", "مالک پیشین تا ۱۴۰۵/۰۹/۱۹", -500m, 0m, 500m, 0m, "تسویه"], dey.Part(Project)[3]);
        var bahman = await Get(world, "/manager/settings/months/1405-11/file");
        Assert.Equal((2, 2), (Roles(bahman, Monthly).Count, Roles(bahman, Project).Count));
    }

    [Fact]
    public async Task The_role_is_the_one_at_the_end_of_the_month()
    {
        await using var world = await SettingsWorld.Create();
        var unit = await Rented(world, "1405/09/01");
        await Spend(world, "آب", "1000", "1405/09/10");
        // The tenant buys the unit and lets it to someone else.
        await BuyAsTenant(world, unit, "1405/10/02");
        await world.Change($"/manager/units/{unit}/tenant", "1405/10/04", NextName, Next);
        await ClosedWorld.Close(world);
        await Later(world, 30);
        await ClosedWorld.Close(world, 10);

        var (azar, dey) = (await Get(world, Azar9), await Get(world, Dey10));

        Assert.Equal(["مستأجر"], Roles(azar, Monthly));
        Assert.Equal(["مالک"], Roles(azar, Project));
        Assert.Equal(["مستأجر", "مالک، حساب ماهانه قبلی"], Roles(dey, Monthly));
        Assert.Equal(["مالک"], Roles(dey, Project));
    }

    [Fact]
    public async Task A_unit_added_later_has_no_row_without_an_owner_and_zeros_with_one()
    {
        await using var world = await SettingsWorld.Create();
        await world.Unit("1");
        await Spend(world, "آب", "1000", "1405/09/10");
        await ClosedWorld.Close(world);
        await UnitScreenTests.Seed(world.App, ("2", 1m));

        var without = await Get(world, Azar9);
        await world.Unit("3");
        var with = await Get(world, Azar9);

        Assert.Equal(["۱"], without.Part(Monthly).Skip(1).SkipLast(1).Select(row => row[0]));
        SameRows(
        [
            ["۱", "مالک", 0m, 1_000m, 1_000m, 0m, -1_000m, "بدهکار"], ["۳", "مالک", 0m, 0m, 0m, 0m, 0m, "تسویه"],
        ], with.Part(Monthly).Skip(1).SkipLast(1));
    }

    [Fact]
    public async Task An_empty_month_has_zeros_and_no_categories()
    {
        await using var world = await SettingsWorld.Create();
        await world.Unit("1");
        await Spend(world, "آب", "1000", "1405/09/10");
        await CancelExpense(world, 1);
        await Spend(world, "آب", "1000", "1405/10/01");
        await ClosedWorld.Close(world);

        var file = await Get(world, Azar9);

        foreach (var account in new[] { Monthly, Project })
        {
            SameRows(
            [
                ["واحد", "نقش", Before, Share, Paid, After, "وضعیت"],
                ["۱", "مالک", 0m, 0m, 0m, 0m, "تسویه"],
                ["جمع", null, 0m, 0m, 0m, 0m, null],
            ], file.Part(account));
        }

        Assert.Equal(["هزینه‌ای در این ماه نیست"], Assert.Single(file.Part(Expenses)));
    }

    // Both kinds of account, of one unit and of all, cancelled ones, other months and a change in between.
    [Fact]
    public async Task The_tables_agree_with_what_is_stored_in_every_month()
    {
        await using var world = await SettingsWorld.Create();
        await Azar(world);
        await Later(world, 30);
        var units = await world.InDatabase(database => database.Units.Select(unit => unit.Id).ToListAsync());
        await Spend(world, "آب", "1234567", "1405/10/08");
        await Spend(world, "آب", "70", "1405/10/08", description: "دومی");
        await Spend(world, "سایر", "333", "1405/10/09", kind: "project", unit: units[3]);
        await Spend(world, "تلفن", "999", "1405/10/09");
        await CancelExpense(world, await world.InDatabase(database => database.Expenses.MaxAsync(expense => expense.Id)));
        await Pay(world, units[3], "700", "1405/10/10", phone: "09120000014");
        await Pay(world, units[6], "800", "1405/10/02", kind: "project", phone: "09120000014");
        await Pay(world, units[6], "900", "1405/10/20", kind: "project");
        await Cancel(world, await Pay(world, units[0], "5", "1405/10/20"));
        await ClosedWorld.Close(world, 10);

        var (azar, dey) = (await Get(world, Azar9), await Get(world, Dey10));

        // Get has compared the sums. The two months follow each other.
        foreach (var account in new[] { Monthly, Project })
        {
            static decimal Number(SheetFile file, string account, int fromEnd) => (decimal)file.Part(account)[^1][^fromEnd]!;
            Assert.Equal(Number(azar, account, 2), (decimal)dey.Part(account)[^1][2]!);
        }

        Assert.DoesNotContain("تلفن", dey.Rows.SelectMany(row => row));
        Assert.Single(dey.Part(Monthly)[0], cell => cell is "آب");
        Assert.Equal(2_400m, dey.Part(Monthly)[^1][^3] is decimal paid ? paid + (decimal)dey.Part(Project)[^1][^3]! : 0);
        await SameAsTheirOwn(world, dey, 10, (Owner, 2), (Tenant, 1), (Next, 2), ("09120000014", 20));
    }

    [Theory]
    [InlineData("rial", "credit", 999_999_999_999_999, false)]
    [InlineData("rial", "credit", 1_000_000_000_000_000, true)]
    [InlineData("rial", "owes", 999_999_999_999_999, false)]
    [InlineData("rial", "owes", 1_000_000_000_000_000, true)]
    [InlineData("toman", "credit", 999_999_999_999_999, false)]
    [InlineData("toman", "credit", 1_000_000_000_000_001, true)]
    [InlineData("toman", "owes", 999_999_999_999_999, false)]
    [InlineData("toman", "owes", 1_000_000_000_000_001, true)]
    public async Task An_amount_of_more_than_fifteen_digits_is_a_text(string currency, string status, long amount, bool isText)
    {
        await using var world = await SettingsWorld.Create();
        var unit = await world.Unit("2");
        await world.SaveBalances("", (await world.Holding(unit, AccountKind.Monthly), $"{amount}", status));
        await ClosedWorld.Close(world);
        await Choose(world, world.Manager, currency);

        var file = await Get(world, Azar9);

        var number = Currency.Known(currency)!.Exact(status == "owes" ? -amount : amount);
        var written = number.ToString("#,##0.#", System.Globalization.CultureInfo.InvariantCulture);
        object cell = isText ? written : number;
        Assert.Equal(["۲", "مالک", cell, 0m, 0m, cell, status == "owes" ? "بدهکار" : "بستانکار"], file.Part(Monthly)[1]);
        Assert.Equal(["جمع", null, cell, 0m, 0m, cell, null], file.Part(Monthly)[2]);
        Assert.Equal(isText, file.Filled[5][0] is "مبلغ‌های خیلی بزرگ در این فایل متن است تا هیچ رقمی گرد نشود.");
        Assert.Equal((Math.Max(written.Length + 2, 16) * 7 + 5) / 7d, file.Widths[2], 0.01);
    }

    // No amount is too long by itself, and the lines above the tables do not move the page break off its place.
    [Fact]
    public async Task A_sum_can_be_too_long_where_no_amount_is()
    {
        await using var world = await SettingsWorld.Create();
        var (one, two) = (await world.Unit("1"), await world.Unit("2"));
        await world.SaveBalances("", (await world.Holding(one, AccountKind.Monthly), "600000000000000", "owes"),
            (await world.Holding(two, AccountKind.Monthly), "600000000000000", "owes"));
        await ClosedWorld.Close(world);

        var file = await Get(world, Azar9);

        Assert.Equal([-600_000_000_000_000m, -600_000_000_000_000m, "-1,200,000,000,000,000"], file.Part(Monthly).Skip(1).Select(row => row[2]));
        Assert.Equal("اکسل این خانه‌ها را در جمع حساب نمی‌کند.", file.Filled[6][0]);
        Assert.Equal(Expenses, file.Rows[(int)file.Sheet.Descendants<Break>().Single().Id!.Value][0]);
    }

    [Fact]
    public async Task The_sheet_looks_and_prints_as_designed()
    {
        await using var world = await SettingsWorld.Create();
        await Azar(world);

        var file = await Get(world, Azar9);

        var view = file.Sheet.Descendants<SheetView>().Single();
        Assert.True(view.RightToLeft!.Value);
        Assert.False(view.ShowGridLines!.Value);
        // Unit and role stay while the rest is scrolled, and no row does.
        var pane = view.Elements<Pane>().Single();
        Assert.Equal((2d, null, "C1", PaneStateValues.Frozen),
            (pane.HorizontalSplit!.Value, pane.VerticalSplit?.Value, pane.TopLeftCell!.Value, pane.State!.Value));
        var broken = file.Sheet.Descendants<Break>().Single();
        Assert.True(broken.ManualPageBreak!.Value);
        // The expenses begin on a page of their own.
        Assert.Equal(Expenses, file.Rows[(int)broken.Id!.Value][0]);
        Assert.Equal("landscape", file.Sheet.Descendants<PageSetup>().Single().Orientation!.InnerText);
        Assert.Equal(13, file.Widths.Count);
        Assert.Equal([8, 16, 16, 16, 24, 14], file.Widths.Take(6).Select(width => (int)width));
        // The yellow line goes over all columns.
        Assert.Equal(13, file.Rows[1].Count);
        Assert.Single(Enumerable.Range(0, 13).Select(column => file.Format(1, column).FillId!.Value).Distinct());

        // The role of the old account takes two lines and has them.
        var old = file.Rows.FindIndex(row => row is [_, "مالک، حساب ماهانه قبلی", ..]);
        Assert.InRange(file.Sheet.Descendants<Row>().ElementAt(old).Height!.Value, 34.5, 51);
        Assert.Equal(["C40F2C", "C40F2C"], new[] { 11, 12 }.Select(column => file.Colour(old, column)));
        // The row of the sums has the colours and no word.
        var total = file.Rows.FindIndex(row => row is ["جمع", ..]);
        Assert.Equal(["C40F2C", "0A1317", "C40F2C"], new[] { 2, 9, 11 }.Select(column => file.Colour(total, column)));
        Assert.Null(file.Rows[total][12]);
        Assert.Empty(file.Sheet.Descendants<CellFormula>());
    }

    [Fact]
    public async Task No_part_of_the_file_has_a_name_or_a_phone_number()
    {
        await using var world = await SettingsWorld.Create();
        await TenantChanged(world);

        var content = await (await world.Manager.GetAsync(Dey10)).Content.ReadAsByteArrayAsync();

        var parts = SheetFile.Parts(content);
        Assert.Equal(
            ["[Content_Types].xml", "_rels/.rels", "xl/_rels/workbook.xml.rels", "xl/sharedStrings.xml", "xl/styles.xml", "xl/workbook.xml", "xl/worksheets/sheet1.xml"],
            parts.Keys.Order(StringComparer.Ordinal));
        var people = await world.InDatabase(database => database.People.Select(person => person.Name).ToListAsync());
        Assert.Equal(4, people.Count);
        foreach (var (name, text) in parts)
        {
            Assert.All(people.SelectMany(person => person.Split(' ')).Append("0912"), secret =>
                Assert.False(Digits.ToLatin(text).Contains(secret), $"{name} has {secret}"));
            Assert.DoesNotContain("creator", text, StringComparison.OrdinalIgnoreCase);
        }
    }

    [Fact]
    public async Task The_answer_is_a_private_attachment_and_leaves_nothing_on_the_server()
    {
        await using var world = await SettingsWorld.Create();
        await world.Unit("1");
        await ClosedWorld.Close(world);
        string[] Stored() => [.. Directory.GetFiles(world.App.DataFolder, "*", SearchOption.AllDirectories).Order()];
        var stored = Stored();

        var response = await world.Manager.GetAsync(Azar9);

        Assert.Equal("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", response.Content.Headers.ContentType!.ToString());
        Assert.Equal("attachment", response.Content.Headers.ContentDisposition!.DispositionType);
        Assert.Equal("building-report-1405-09.xlsx", response.Content.Headers.ContentDisposition.FileName);
        Assert.True(response.Headers.CacheControl is { Private: true, NoStore: true });
        Assert.Equal("nosniff", response.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.Equal(stored, Stored());
    }

    [Theory]
    [InlineData("1405-10")] // open
    [InlineData("1405-08")] // before the records
    [InlineData("1405-13")]
    [InlineData("1405-9")]
    [InlineData("%DB%B1%DB%B4%DB%B0%DB%B5-%DB%B0%DB%B9")] // Persian digits
    [InlineData("azar")]
    [InlineData("1405-09%0A")]
    [InlineData("%201405-09")]
    [InlineData("1405-09,1405-09")]
    [InlineData("1405-09/1405-09")]
    [InlineData("1405-09%2F1405-09")]
    public async Task A_month_that_is_not_closed_or_not_one_is_not_found(string month)
    {
        await using var world = await SettingsWorld.Create();
        await world.Unit("1");
        await ClosedWorld.Close(world);
        await Get(world, Azar9);

        await NotFound(world.Manager, $"/manager/settings/months/{month}/file");
    }

    [Fact]
    public async Task A_reopened_month_has_no_file_until_it_is_closed_again()
    {
        await using var world = await SettingsWorld.Create();
        var unit = await world.Unit("1");
        await ClosedWorld.Close(world);
        await ClosedWorld.Reopen(world);
        await NotFound(world.Manager, Azar9);

        await Pay(world, unit, "400", "1405/09/12");
        world.Clock.Advance(TimeSpan.FromHours(20));
        await TestApp.SignIn(world.Manager, TestApp.Manager, TestApp.Password);
        await ClosedWorld.Close(world);
        var file = await Get(world, Azar9);

        Assert.Equal("به‌روز شد: ۱۴۰۵/۱۰/۰۷", file.Rows[2][0]);
        Assert.Equal(["۱", "مالک", 0m, 0m, 400m, 400m, "بستانکار"], file.Part(Monthly)[1]);
    }

    [Fact]
    public async Task A_resident_is_refused_every_month_in_the_same_way_and_a_visitor_signs_in()
    {
        await using var world = await SettingsWorld.Create();
        await world.Unit("1");
        await ClosedWorld.Close(world);
        var resident = await Resident(world, Owner);
        var refused = new List<string>();

        foreach (var month in new[] { "1405-09", "1405-10", "1405-13", "azar" })
        {
            var address = $"/manager/settings/months/{month}/file";
            var response = await resident.GetAsync(address);
            Assert.Equal((address, HttpStatusCode.Forbidden), (address, response.StatusCode));
            refused.Add(await TestApp.Read(response));
            Assert.StartsWith("/sign-in", TestApp.PathOf((await world.App.Client().GetAsync(address)).Headers.Location));
        }

        Assert.Single(refused.Distinct());
        Assert.Contains("صفحه پیدا نشد", refused[0]);
    }

    [Fact]
    public async Task A_manager_who_is_a_resident_gets_this_file_only_here()
    {
        await using var world = await SettingsWorld.Create();
        await world.Unit("2", "مدیر نمونه", TestApp.Manager);
        await world.Unit("1");
        await ClosedWorld.Close(world);
        var client = world.App.Client();
        await TestApp.SignIn(client, TestApp.Manager, TestApp.Password);

        var all = new SheetFile(await client.GetByteArrayAsync(Azar9));
        var own = new SheetFile(await client.GetByteArrayAsync("/report/file?month=1405-09"));

        Assert.Equal(["۱", "۲"], all.Part(Monthly).Skip(1).SkipLast(1).Select(row => row[0]));
        Assert.Equal(["۲"], own.Part(Monthly).Skip(1).SkipLast(1).Select(row => row[0]));
    }

    // The month is reopened, corrected and closed again between any two reads of one file.
    [Fact]
    public async Task A_file_never_mixes_the_figures_from_before_and_after_a_correction()
    {
        var before = new ReportPageTests.BeforeRead();
        await using var world = await SettingsWorld.Create(before.AddTo);
        var (one, two) = (await world.Unit("1"), await world.Unit("2"));
        await ClosedWorld.Close(world);
        var holdings = new[] { (one, await world.Holding(one, AccountKind.Monthly)), (two, await world.Holding(two, AccountKind.Monthly)) };

        for (var read = 1; ; read++)
        {
            before.Make(read, async () =>
            {
                await ClosedWorld.Reopen(world);
                await world.InDatabase(async database =>
                {
                    foreach (var (unit, holding) in holdings)
                    {
                        database.Payments.Add(new()
                        {
                            UnitId = unit, HoldingId = holding, Date = Day(9, 10), Amount = 1, Token = Guid.NewGuid(),
                        });
                    }

                    return await database.SaveChangesAsync();
                });
                await ClosedWorld.Close(world);
            });
            var response = await world.Manager.GetAsync(Azar9);
            Assert.Equal((read, HttpStatusCode.OK), (read, response.StatusCode));
            var file = new SheetFile(await response.Content.ReadAsByteArrayAsync());
            if (!before.Made)
            {
                Assert.True(read > 10, $"Only {read} reads");
                break;
            }

            // Each correction adds one rial to both units, so they have the same and the fund has the two.
            var paid = file.Part(Monthly)[1][4];
            Assert.Contains((decimal)paid!, new decimal[] { read - 1, read });
            Assert.Equal((read, paid, (object)((decimal)paid * 2)),
                (read, file.Part(Monthly)[2][4], file.Rows.Single(row => row is ["مبلغ", ..])[1]));
            Assert.StartsWith(paid is 0m ? "آماده شد" : "به‌روز شد", (string)file.Rows[2][0]!);
        }
    }

    /// <summary>
    /// Dey 1405, closed: three units, unit 2 with a tenant until 10/12, another one after that, and something left
    /// of its owner from before both.
    /// </summary>
    private static async Task TenantChanged(SettingsWorld world)
    {
        var one = await world.Unit("1");
        var two = await world.Unit("2", "مریم فرضی", "09120000021");
        await world.Unit("3", "مریم فرضی", "09120000021");
        await world.SaveBalances("", (await world.Holding(one, AccountKind.Monthly), "500000", "owes"),
            (await world.Holding(two, AccountKind.Monthly), "300000", "owes"));
        await world.Change($"/manager/units/{two}/tenant", "1405/09/02", TenantName, Tenant);
        await Spend(world, "سایر", "1200000", "1405/09/10", unit: two);
        await ClosedWorld.Close(world);
        await Later(world, 30);
        await world.Change($"/manager/units/{two}/change-tenant", "1405/10/13", NextName, Next);
        await Spend(world, "آب", "3245673", "1405/10/05");
        await Spend(world, "نظافت", "6000000", "1405/10/20", paid: true);
        await Pay(world, one, "4000000", "1405/10/15");
        await Pay(world, two, "2000000", "1405/10/25", phone: Next);
        await ClosedWorld.Close(world, 10);
    }

    private static void SameRows(object?[][] expected, IEnumerable<List<object?>> rows) =>
        Assert.Equal(expected, rows.Select(row => row.ToArray()));

    private static List<object?> Roles(SheetFile file, string account) =>
        [.. file.Part(account).Skip(1).SkipLast(1).Select(row => row[1])];

    /// <summary>
    /// The file of a month, in which each row and column adds up, the shares are the expenses of the month and the
    /// payments are all that are stored.
    /// </summary>
    private static async Task<SheetFile> Get(SettingsWorld world, string address)
    {
        var response = await world.Manager.GetAsync(address);
        Assert.Equal((address, HttpStatusCode.OK), (address, response.StatusCode));
        var file = new SheetFile(await response.Content.ReadAsByteArrayAsync());
        var currency = file.Rows[3][0] is string line && line.Contains(Currency.Toman.Word) ? Currency.Toman : Currency.Rial;

        // A text is an amount that is too long for a number.
        static decimal Number(object? cell) => cell is string text
            ? decimal.Parse(text, System.Globalization.CultureInfo.InvariantCulture) : (decimal)cell!;

        decimal shares = 0, payments = 0;
        foreach (var account in new[] { Monthly, Project })
        {
            var rows = file.Part(account).Skip(1).Select(row => row.Skip(2).SkipLast(1).Select(Number).ToList()).ToList();
            foreach (var row in rows)
            {
                Assert.Equal(row[^3], row[1..^3].Sum());
                Assert.Equal(row[^1], row[0] + row[^2] - row[^3]);
            }

            Assert.Equal(rows[^1], Enumerable.Range(0, rows[0].Count).Select(column => rows[..^1].Sum(row => row[column])));
            shares += rows[^1][^3];
            payments += rows[^1][^2];
        }

        var month = int.Parse(address.Split('/')[^2][^2..]);
        var (first, last) = (Day(month, 1), new JalaliMonth(1405, month).LastDay.ToDateOnly());
        var (spent, paid) = await world.InDatabase(async database => (
            await database.Expenses.Include(e => e.Shares).Where(e => e.CancelledOn == null && e.Date >= first && e.Date <= last).ToListAsync(),
            await database.Payments.Where(p => p.CancelledOn == null && p.Date >= first && p.Date <= last).Select(p => p.Amount).ToListAsync()));
        Assert.Equal(currency.Exact(paid.Sum()), payments);
        Assert.Equal(currency.Exact(spent.Sum(expense => expense.Amount)), shares);
        var list = file.Rows.Where(row => row is [decimal, ..]).ToList();
        Assert.Equal(spent.Count, list.Count);
        Assert.Equal(shares, list.Count == 0 ? 0 : Number(file.Rows[^1][5]));
        Assert.Equal(shares, list.Sum(row => Number(row[5])));
        return file;
    }

    /// <summary>Each account on the report of these people, in rials, is a row here with the same figures.</summary>
    /// <param name="people">A phone number, and how many accounts with figures the person has in the month.</param>
    private static async Task SameAsTheirOwn(SettingsWorld world, SheetFile all, int month, params (string Phone, int Accounts)[] people)
    {
        foreach (var (phone, accounts) in people)
        {
            var person = await Person(world, phone);
            var units = await world.InDatabase(database => Task.FromResult(database.ResidentUnits(person).Select(unit => unit.Unit.Id).Distinct().ToList()));
            var client = await Resident(world, phone);
            var found = 0;
            foreach (var unit in units)
            {
                var own = new SheetFile(await client.GetByteArrayAsync($"/report/file?month=1405-{month:00}&unit={unit}"));
                foreach (var account in new[] { Monthly, Project })
                {
                    var table = own.Part(account).SkipWhile(row => row is not ["واحد", ..]).ToList();
                    if (table.Count > 0)
                    {
                        found++;
                        Assert.Contains(all.Part(account).Skip(1), row => Same(table[0], table[1], all.Part(account)[0], row));
                    }
                }
            }

            Assert.Equal((phone, accounts), (phone, found));
        }

        static bool Same(List<object?> headers, List<object?> own, List<object?> allHeaders, List<object?> row)
        {
            static string Plain(object? header) => ((string)header!).Replace("‌های شما", "‌ها").Replace(" شما", "");
            var theirs = headers.Zip(own).ToDictionary(cell => Plain(cell.First), cell => cell.Second);
            // A category that charged only others is 0 here and not in their own file.
            return allHeaders.Zip(row).All(cell => theirs.TryGetValue(Plain(cell.First), out var value)
                ? Equals(value, cell.Second) : cell.Second is 0m);
        }
    }
}

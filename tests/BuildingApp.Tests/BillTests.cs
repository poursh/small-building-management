using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.RegularExpressions;
using BuildingApp.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace BuildingApp.Tests;

// Bill images: docs/design/issue-14/notes.md. All names, numbers, amounts and files are invented.
// The clock of these tests stands at 1405/10/06.
public class BillTests
{
    private const string List = "/manager/expenses";
    private const string New = "/manager/expenses/new";
    private const int Limit = 5_242_880;
    private const string TooLarge = "حجم فایل بیش از ۵ مگابایت است. فایل کوچک‌تر انتخاب کنید.";
    private const string WrongType = "این فایل JPG، PNG یا PDF نیست. فایل دیگری انتخاب کنید.";
    private const string EmptyFile = "این فایل خالی است. فایل دیگری انتخاب کنید.";
    private const string NothingChosen = "یک فایل انتخاب کنید.";
    private const string NotStored = "فایل ذخیره نشد. دوباره تلاش کنید.";
    private const string Again = "فایل را دوباره انتخاب کنید.";
    private const string FormSummary = "هزینه ذخیره نشد. موارد زیر را درست کنید.";
    private const string Hint = "JPG، PNG یا PDF، حداکثر ۵ مگابایت.";
    private const string Everyone = "همه ساکنان آن را می‌بینند.";
    private const string ManagerOnly = "فقط مدیر آن را می‌بیند.";
    private const string Uploaded = "✓ قبض بارگذاری شد.";
    private const string Unchanged = "قبض قبلی تغییر نکرده است.";

    private static readonly byte[] Jpeg = [0xFF, 0xD8, 0xFF, 0xE0, 1, 2, 3];
    private static readonly byte[] Png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 1, 2];
    private static readonly byte[] Pdf = "%PDF-1.7 invented"u8.ToArray();

    [Theory]
    [InlineData("bill.jpg", "image/jpeg", ".jpg")]
    [InlineData("BILL.JPEG", "image/jpeg", ".jpg")]
    [InlineData("bill.png", "image/png", ".png")]
    [InlineData("..\\..\\bill.pdf", "application/pdf", ".pdf")]
    public async Task A_bill_attached_to_a_new_expense_is_stored_in_the_data_folder_under_a_generated_name(
        string name, string type, string extension)
    {
        await using var world = await World();
        var content = Content(extension);

        var response = await Send(world.Manager, New, ExpenseScreenTests.Fields(amount: "100"), name, content);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        var stored = Assert.Single(Files(world));
        Assert.Matches($"^[0-9a-f]{{32}}\\{extension}$", Path.GetFileName(stored));
        Assert.Equal(content, await File.ReadAllBytesAsync(stored));
        Assert.Equal(Path.GetFileName(stored), Assert.Single(await Expenses(world)).Bill);

        var download = await world.Manager.GetAsync(Address(1));
        Assert.Equal(HttpStatusCode.OK, download.StatusCode);
        Assert.Equal(content, await download.Content.ReadAsByteArrayAsync());
        Assert.Equal(type, download.Content.Headers.ContentType!.MediaType);
        Assert.Equal("attachment", download.Content.Headers.ContentDisposition!.DispositionType);
        Assert.Equal($"bill-1{extension}", download.Content.Headers.ContentDisposition.FileName);
        Assert.True(download.Headers.CacheControl!.NoStore);
        Assert.True(download.Headers.CacheControl.Private);
        Assert.Equal("nosniff", Assert.Single(download.Headers.GetValues("X-Content-Type-Options")));
        Assert.Contains("sandbox", Assert.Single(download.Headers.GetValues("Content-Security-Policy")));
    }

    [Fact]
    public async Task The_forms_have_the_file_field_and_a_form_without_a_file_saves_as_before()
    {
        await using var world = await World();

        var html = await world.Page(New);

        foreach (var part in new[]
        {
            "enctype=\"multipart/form-data\"", ">فایل قبض (اختیاری)</label>", "type=\"file\"", "name=\"Input.File\"",
            "انتخاب فایل", Hint, "در حال بارگذاری قبض…", "صفحه را نبندید.", "در حال ذخیره…",
        })
        {
            Assert.Contains(part, html);
        }

        Assert.True(html.IndexOf("پرداخت شده است", StringComparison.Ordinal)
            < html.IndexOf("type=\"file\"", StringComparison.Ordinal));
        // A browser sends an empty part with no name when nothing is chosen.
        var response = await Send(world.Manager, New, ExpenseScreenTests.Fields(amount: "100"), "", []);
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Null(Assert.Single(await Expenses(world)).Bill);
        Assert.Empty(Files(world));
    }

    [Theory]
    [InlineData("notes.txt", "text", WrongType)]
    [InlineData("notes.pdf", "text", WrongType)]
    [InlineData("page.png", "<script>alert(1)</script>", WrongType)]
    [InlineData("program.jpg", "MZ invented", WrongType)]
    [InlineData("picture.svg", "<svg/>", WrongType)]
    [InlineData("bill.exe", "%PDF-1.7", WrongType)]
    [InlineData("bill", "%PDF-1.7", WrongType)]
    [InlineData("empty.pdf", "", EmptyFile)]
    public async Task A_refused_file_saves_nothing(string name, string content, string message)
    {
        await using var world = await World();

        var response = await Send(world.Manager, New,
            ExpenseScreenTests.Fields(amount: "100", description: "توضیح نمونه"), name,
            Encoding.UTF8.GetBytes(content));

        var html = await TestApp.Read(response);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains($"tabindex=\"-1\" autofocus>{FormSummary}</div>", html);
        Assert.Contains($">{message}</p>", html);
        Assert.Contains("aria-invalid=\"true\"", html);
        Assert.Contains("value=\"توضیح نمونه\"", html);
        Assert.Empty(await Expenses(world));
        Assert.Empty(Files(world));
    }

    [Fact]
    public async Task A_picture_of_one_type_named_as_another_is_refused()
    {
        await using var world = await World();

        var response = await Send(world.Manager, New, ExpenseScreenTests.Fields(amount: "100"), "bill.jpg", Png);

        Assert.Contains(WrongType, await TestApp.Read(response));
        Assert.Empty(Files(world));
    }

    [Theory]
    [InlineData(Limit, true)]
    [InlineData(Limit + 1, false)]
    [InlineData(31_000_000, false)]
    public async Task The_size_limit_is_five_megabytes_on_the_real_server(int size, bool accepted)
    {
        await using var app = new TestApp(kestrel: true);
        var manager = await app.SignedIn(TestApp.Manager);
        await UnitScreenTests.Seed(app, ("1", 1m));
        var content = new byte[size];
        Pdf.CopyTo(content, 0);

        var response = await Send(manager, New, ExpenseScreenTests.Fields(amount: "100"), "bill.pdf", content);

        var bills = Path.Combine(app.DataFolder, "bills");
        if (accepted)
        {
            Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
            Assert.Equal(size, new FileInfo(Assert.Single(Directory.GetFiles(bills))).Length);
            return;
        }

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var html = await TestApp.Read(response);
        Assert.Contains("value=\"100\"", html);
        Assert.Contains(FormSummary, html);
        Assert.Contains($">{TooLarge}</p>", html);
        Assert.Empty(Directory.GetFiles(bills));
    }

    [Theory]
    [InlineData("/new")]
    [InlineData("/1/correct")]
    public async Task A_request_too_large_for_the_server_keeps_what_was_typed(string page)
    {
        await using var app = new TestApp(kestrel: true);
        var manager = await app.SignedIn(TestApp.Manager);
        await UnitScreenTests.Seed(app, ("1", 1m));
        await TestApp.Submit(manager, New, ExpenseScreenTests.Fields(amount: "100"));
        var typed = ExpenseScreenTests.Fields(amount: "7654", date: "1405/10/02", description: "توضیح تازه", paid: true);

        var response = await Send(manager, List + page, typed, "bill.pdf", new byte[31_000_000]);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var html = await TestApp.Read(response);
        Assert.Contains($"tabindex=\"-1\" autofocus>{FormSummary}</div>", html);
        Assert.Contains($">{TooLarge}</p>", html);
        Assert.Contains("value=\"7654\"", html);
        Assert.Contains("value=\"1405/10/02\"", html);
        Assert.Contains("value=\"توضیح تازه\"", html);
        Assert.Matches("name=\"Input.Paid\"[^>]*checked", html);
        Assert.Empty(Directory.GetFiles(Path.Combine(app.DataFolder, "bills")));
        // Nothing was saved, and the page that came back saves what it shows.
        var saved = await Post(manager, List + page, html, typed, "", []);
        Assert.Equal(HttpStatusCode.Redirect, saved.StatusCode);
        Assert.Contains("۷٬۶۵۴ ریال", WebUtility.HtmlDecode(await manager.GetStringAsync($"{List}/2")));
    }

    [Fact]
    public async Task A_request_too_large_for_the_server_is_refused_on_the_expense_page()
    {
        await using var app = new TestApp(kestrel: true);
        var manager = await app.SignedIn(TestApp.Manager);
        await UnitScreenTests.Seed(app, ("1", 1m));
        await TestApp.Submit(manager, New, ExpenseScreenTests.Fields(amount: "100"));

        var response = await Send(manager, $"{List}/1", [], "bill.pdf", new byte[31_000_000]);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var html = await TestApp.Read(response);
        Assert.Contains("قبض بارگذاری نشد.", html);
        Assert.Contains($">{TooLarge}</p>", html);
        Assert.Empty(Directory.GetFiles(Path.Combine(app.DataFolder, "bills")));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("wrong")]
    public async Task An_oversized_form_without_the_right_antiforgery_token_is_refused(string? token)
    {
        await using var app = new TestApp(kestrel: true);
        var manager = await Manager(app);
        var fields = Hidden(Upload(await manager.GetStringAsync(New)), ExpenseScreenTests.Fields(amount: "100"));
        fields.Remove("__RequestVerificationToken");
        if (token is not null)
        {
            fields["__RequestVerificationToken"] = token;
        }

        var response = await Post(manager, New, "", fields, "bill.pdf", new byte[31_000_000]);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("صفحه", await TestApp.Read(response));
        await NothingStored(app);
    }

    [Theory]
    [InlineData(TestApp.Resident, HttpStatusCode.Forbidden)]
    [InlineData("", HttpStatusCode.Found)]
    public async Task An_oversized_form_of_someone_who_is_not_a_manager_is_refused(
        string visitor, HttpStatusCode expected)
    {
        await using var app = new TestApp(kestrel: true);
        await Manager(app);
        var client = visitor.Length == 0 ? app.Client() : await app.SignedIn(visitor);
        // The body is only sent when the server asks for it.
        client.DefaultRequestHeaders.ExpectContinue = true;

        var response = await Post(client, New, "", new() { ["_handler"] = "expense" }, "bill.pdf",
            new byte[31_000_000]);

        Assert.Equal(expected, response.StatusCode);
        await NothingStored(app);
    }

    [Theory]
    // Cut off: no closing boundary.
    [InlineData("--edge\r\nContent-Disposition: form-data; name=\"Input.File\"; filename=\"a.pdf\"\r\n\r\n", "")]
    // Headers of a part longer than any browser writes.
    [InlineData("--edge\r\nX-Long: ", "\r\n--edge--\r\n")]
    // No part at all where the boundary says there are parts.
    [InlineData("", "")]
    public async Task A_broken_oversized_body_is_refused(string start, string end)
    {
        await using var app = new TestApp(kestrel: true);
        var manager = await Manager(app);
        var bytes = Encoding.ASCII.GetBytes(start + new string('a', 31_000_000) + end);
        var body = new ByteArrayContent(bytes);
        body.Headers.TryAddWithoutValidation("Content-Type", "multipart/form-data; boundary=edge");

        var response = await manager.PostAsync(New, body);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        await NothingStored(app);
    }

    [Theory]
    [InlineData("same")]
    [InlineData("other")]
    public async Task An_oversized_form_with_more_parts_than_any_form_has_is_refused(string names)
    {
        await using var app = new TestApp(kestrel: true);
        var manager = await Manager(app);
        var page = Upload(await manager.GetStringAsync(New));
        var body = new MultipartFormDataContent();
        foreach (var (key, value) in Hidden(page, ExpenseScreenTests.Fields(amount: "100")))
        {
            body.Add(new StringContent(value), $"\"{key}\"");
        }

        for (var part = 0; part < 200; part++)
        {
            body.Add(new StringContent("x"), names == "same" ? "extra" : $"extra{part}");
        }

        body.Add(new ByteArrayContent(new byte[31_000_000]), "\"Input.File\"", "bill.pdf");

        var response = await manager.PostAsync(New, body);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        await NothingStored(app);
    }

    [Fact]
    public async Task A_body_larger_than_the_application_reads_is_refused()
    {
        await using var app = new TestApp(kestrel: true);
        var manager = await Manager(app);
        var page = Upload(await manager.GetStringAsync(New));
        manager.DefaultRequestHeaders.ExpectContinue = true;

        var response = await Post(manager, New, page, ExpenseScreenTests.Fields(amount: "100"), "bill.pdf",
            new byte[110_000_000]);

        Assert.Equal(HttpStatusCode.RequestEntityTooLarge, response.StatusCode);
        await NothingStored(app);
    }

    [Fact]
    public async Task A_wrong_field_asks_for_the_chosen_file_again_and_stores_nothing()
    {
        await using var world = await World();

        var html = await TestApp.Read(
            await Send(world.Manager, New, ExpenseScreenTests.Fields(amount: ""), "bill.pdf", Pdf));

        Assert.Contains($">{Again}</p>", html);
        Assert.Contains("ذخیره نشد. موارد زیر را درست کنید.", html);
        Assert.Empty(Files(world));
    }

    [Fact]
    public async Task A_form_with_a_bill_sent_twice_stores_one_file()
    {
        await using var world = await World();
        var page = await world.Manager.GetStringAsync(New);

        await Post(world.Manager, New, page, ExpenseScreenTests.Fields(amount: "100"), "bill.pdf", Pdf);
        await Post(world.Manager, New, page, ExpenseScreenTests.Fields(amount: "100"), "bill.pdf", Pdf);

        Assert.Single(await Expenses(world));
        Assert.Single(Files(world));
    }

    [Fact]
    public async Task A_bill_that_cannot_be_written_saves_nothing()
    {
        await using var world = await World();
        BreakBillFolder(world);

        var html = await TestApp.Read(
            await Send(world.Manager, New, ExpenseScreenTests.Fields(amount: "100"), "bill.pdf", Pdf));

        Assert.Contains($">{NotStored}</p>", html);
        Assert.Contains($">{Again}</p>", html);
        Assert.Contains(FormSummary, html);
        Assert.Empty(await Expenses(world));
    }

    [Fact]
    public async Task The_expense_page_uploads_and_replaces_the_bill()
    {
        await using var world = await World();
        await Add(world);
        var empty = await world.Page($"{List}/1");
        foreach (var part in new[]
        {
            ">قبض</h2>", "قبضی بارگذاری نشده است.", ">فایل قبض</label>", "انتخاب فایل", $"{Hint} {Everyone}",
            ">بارگذاری قبض</button>",
        })
        {
            Assert.Contains(part, empty);
        }

        Assert.DoesNotContain("دیدن قبض", empty);
        Assert.True(empty.IndexOf("class=\"facts\"", StringComparison.Ordinal)
            < empty.IndexOf(">قبض</h2>", StringComparison.Ordinal));
        Assert.True(empty.IndexOf(">قبض</h2>", StringComparison.Ordinal)
            < empty.IndexOf("ثبت به‌عنوان پرداخت‌شده", StringComparison.Ordinal));

        var uploaded = await Send(world.Manager, $"{List}/1", [], "bill.pdf", Pdf);

        Assert.Equal(HttpStatusCode.Redirect, uploaded.StatusCode);
        var filled = await world.Page(TestApp.PathOf(uploaded.Headers.Location));
        foreach (var part in new[]
        {
            $"role=\"status\">{Uploaded}</div>", Everyone, $"href=\"{List}/1/bill\">دیدن قبض</a>", "جایگزینی قبض",
            "انتخاب فایل جدید", $"{Hint} قبض قبلی پاک می‌شود.", ">جایگزین کردن قبض</button>",
        })
        {
            Assert.Contains(part, filled);
        }

        var first = Assert.Single(Files(world));

        await Send(world.Manager, $"{List}/1", [], "bill.png", Png);

        var second = Assert.Single(Files(world));
        Assert.NotEqual(first, second);
        Assert.Equal(Png, await world.Manager.GetByteArrayAsync(Address(1)));
    }

    [Theory]
    [InlineData("bill.pdf", "text", WrongType)]
    [InlineData("", "", NothingChosen)]
    [InlineData("bill.pdf", "", EmptyFile)]
    public async Task A_refused_upload_leaves_the_bill_as_it_was(string name, string content, string message)
    {
        await using var world = await World();
        await Add(world);

        var without = await TestApp.Read(
            await Send(world.Manager, $"{List}/1", [], name, Encoding.UTF8.GetBytes(content)));

        Assert.Contains("tabindex=\"-1\" autofocus>قبض بارگذاری نشد.</div>", without);
        Assert.Contains($">{message}</p>", without);
        Assert.DoesNotContain(Unchanged, without);
        Assert.Empty(Files(world));

        await Send(world.Manager, $"{List}/1", [], "bill.jpg", Jpeg);
        var html = await TestApp.Read(
            await Send(world.Manager, $"{List}/1", [], name, Encoding.UTF8.GetBytes(content)));

        Assert.Contains(Unchanged, html);
        Assert.Equal(Jpeg, await File.ReadAllBytesAsync(Assert.Single(Files(world))));
    }

    [Fact]
    public async Task An_upload_that_cannot_be_written_says_so()
    {
        await using var world = await World();
        await Add(world);
        BreakBillFolder(world);

        var html = await TestApp.Read(await Send(world.Manager, $"{List}/1", [], "bill.pdf", Pdf));

        Assert.Contains($">{NotStored}</p>", html);
        Assert.Null(Assert.Single(await Expenses(world)).Bill);
    }

    [Fact]
    public async Task A_correction_keeps_the_bill_unless_a_new_one_is_chosen()
    {
        await using var world = await World();
        await Add(world, "bill.pdf", Pdf);
        var form = await world.Page($"{List}/1/correct");
        Assert.Contains("اگر فایلی انتخاب نکنید، قبض فعلی برای هزینه تازه می‌ماند.", form);
        Assert.Contains($"href=\"{List}/1/bill\">دیدن قبض فعلی</a>", form);

        await Send(world.Manager, $"{List}/1/correct", ExpenseScreenTests.Fields(amount: "200"), "", []);

        var kept = await Expenses(world);
        Assert.Equal(kept[0].Bill, kept[1].Bill);
        Assert.Single(Files(world));

        // Only the file differs, which is a change.
        await Send(world.Manager, $"{List}/2/correct", ExpenseScreenTests.Fields(amount: "200"), "bill.png", Png);

        var changed = await Expenses(world);
        Assert.Equal(3, changed.Count);
        Assert.Equal(kept[1].Bill, changed[1].Bill);
        Assert.NotEqual(changed[1].Bill, changed[2].Bill);
        Assert.Equal(Pdf, await world.Manager.GetByteArrayAsync(Address(2)));
        Assert.Equal(Png, await world.Manager.GetByteArrayAsync(Address(3)));
    }

    [Fact]
    public async Task Replacing_a_carried_bill_keeps_it_for_the_cancelled_expense()
    {
        await using var world = await World();
        await Add(world, "bill.pdf", Pdf);
        await Send(world.Manager, $"{List}/1/correct", ExpenseScreenTests.Fields(amount: "200"), "", []);

        await Send(world.Manager, $"{List}/2", [], "bill.png", Png);

        Assert.Equal(2, Files(world).Length);
        Assert.Equal(Pdf, await world.Manager.GetByteArrayAsync(Address(1)));
        Assert.Equal(Png, await world.Manager.GetByteArrayAsync(Address(2)));
    }

    [Fact]
    public async Task A_cancelled_expense_shows_its_bill_and_takes_no_other()
    {
        await using var world = await World();
        await Add(world, "bill.pdf", Pdf);
        var open = await world.Manager.GetStringAsync($"{List}/1");
        await TestApp.Submit(world.Manager, $"{List}/1/cancel", []);

        var html = await world.Page($"{List}/1");

        Assert.Contains(ManagerOnly, html);
        Assert.Contains($"href=\"{List}/1/bill\">دیدن قبض</a>", html);
        Assert.DoesNotContain("type=\"file\"", html);
        Assert.DoesNotContain("<button", html);

        var response = await Post(world.Manager, $"{List}/1", Upload(open), [], "bill.png", Png);
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal(Pdf, await File.ReadAllBytesAsync(Assert.Single(Files(world))));
    }

    [Fact]
    public async Task A_cancelled_expense_without_a_bill_has_no_card()
    {
        await using var world = await World();
        await Add(world);
        await TestApp.Submit(world.Manager, $"{List}/1/cancel", []);

        Assert.DoesNotContain(">قبض</h2>", await world.Page($"{List}/1"));
    }

    [Fact]
    public async Task The_bill_page_shows_a_picture_or_offers_the_pdf()
    {
        await using var world = await World();
        await Add(world, "bill.jpg", Jpeg);
        var address = $"{List}/1/bill";

        var image = await world.Page(address);

        foreach (var part in new[]
        {
            "<h1>قبض آب</h1>", $"<a href=\"{List}/1\">→ بازگشت</a>", "۱۰۰ ریال", "۱۴۰۵/۱۰/۰۶",
            $"src=\"{Address(1)}\"", "alt=\"تصویر قبض آب، ۱۴۰۵/۱۰/۰۶\"", "دانلود فایل",
        })
        {
            Assert.Contains(part, image);
        }

        await Send(world.Manager, $"{List}/1", [], "bill.pdf", Pdf);
        var pdf = await world.Page(address);
        Assert.Contains("این قبض PDF است. برای دیدن، دانلودش کنید.", pdf);
        Assert.Contains($"href=\"{Address(1)}\"", pdf);
        Assert.DoesNotContain("<img", pdf);

        File.Delete(Assert.Single(Files(world)));
        var error = await world.Page(address);
        foreach (var part in new[]
        {
            "فایل قبض باز نشد.", "قبض در دسترس نیست", "قبض را از صفحه هزینه دوباره بارگذاری کنید.",
            $"href=\"{List}/1\">بازگشت به هزینه</a>",
        })
        {
            Assert.Contains(part, error);
        }

        Assert.Equal(HttpStatusCode.NotFound, (await world.Manager.GetAsync(Address(1))).StatusCode);
    }

    [Fact]
    public async Task There_is_no_bill_page_or_file_without_a_bill()
    {
        await using var world = await World();
        await Add(world);

        foreach (var address in new[] { $"{List}/1/bill", $"{List}/9/bill", Address(1), Address(9) })
        {
            Assert.Equal(HttpStatusCode.NotFound, (await world.Manager.GetAsync(address)).StatusCode);
        }
    }

    [Fact]
    public async Task A_visitor_downloads_nothing()
    {
        await using var world = await World();
        await Add(world, "bill.pdf", Pdf);

        foreach (var id in new[] { 1, 9 })
        {
            var response = await world.App.Client().GetAsync(Address(id));

            Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
            Assert.StartsWith("/sign-in", TestApp.PathOf(response.Headers.Location));
        }
    }

    [Fact]
    public async Task Residents_download_shared_bills_and_those_of_their_own_unit_only()
    {
        await using var world = await SettingsWorld.Create();
        var rented = await world.Unit("1");
        var other = await world.Unit("2", SettingsWorld.NextName, SettingsWorld.Next);
        await world.Change($"/manager/units/{rented}/tenant", "1405/10/02",
            SettingsWorld.TenantName, SettingsWorld.Tenant);
        await Add(world, "bill.pdf", Pdf);
        await AddOneUnit(world, rented, "1405/10/06");
        // Before the tenant came, and another account: the project.
        await AddOneUnit(world, rented, "1405/10/01");
        await AddOneUnit(world, rented, "1405/10/03", "project");
        await Add(world, "bill.pdf", Pdf);
        await TestApp.Submit(world.Manager, $"{List}/5/cancel", []);

        var owner = await Resident(world, SettingsWorld.Owner);
        var tenant = await Resident(world, SettingsWorld.Tenant);
        var neighbour = await Resident(world, SettingsWorld.Next);

        await Gets(world.Manager, [true, true, true, true, true]);
        await Gets(owner, [true, true, true, true, false]);
        await Gets(tenant, [true, true, false, true, false]);
        await Gets(neighbour, [true, false, false, false, false]);
        Assert.NotEqual(rented, other);

        // The refusal is the not-found page, the same as for a bill that is not there.
        var refused = await neighbour.GetAsync(Address(2));
        var missing = await neighbour.GetAsync(Address(99));
        Assert.Contains("صفحه پیدا نشد", await TestApp.Read(refused));
        Assert.Contains("صفحه پیدا نشد", await TestApp.Read(missing));
        // No resident has the manager's screens for it.
        Assert.Equal(HttpStatusCode.Forbidden, (await owner.GetAsync($"{List}/1/bill")).StatusCode);
    }

    [Fact]
    public async Task Someone_who_left_the_unit_no_longer_gets_its_bills()
    {
        await using var world = await SettingsWorld.Create();
        var rented = await world.Unit("1");
        await world.Change($"/manager/units/{rented}/tenant", "1405/10/02",
            SettingsWorld.TenantName, SettingsWorld.Tenant);
        // The same person owns another unit, so can still sign in after leaving this one.
        await world.Unit("2", SettingsWorld.TenantName, SettingsWorld.Tenant);
        await AddOneUnit(world, rented, "1405/10/03");
        var tenant = await Resident(world, SettingsWorld.Tenant);
        Assert.Equal(HttpStatusCode.OK, (await tenant.GetAsync(Address(1))).StatusCode);

        await world.Change($"/manager/units/{rented}/change-tenant", "1405/10/05", noNew: true);

        tenant = await Resident(world, SettingsWorld.Tenant);
        Assert.Equal(HttpStatusCode.NotFound, (await tenant.GetAsync(Address(1))).StatusCode);
    }

    [Fact]
    public async Task A_resident_cannot_upload()
    {
        await using var world = await World();
        await Add(world);
        var resident = await world.App.SignedIn(TestApp.Resident);
        var token = Regex.Match(await resident.GetStringAsync("/account/password"),
            "name=\"__RequestVerificationToken\" value=\"([^\"]*)\"").Groups[1].Value;

        var response = await Post(resident, $"{List}/1", "", new()
        {
            ["_handler"] = "bill", ["Input.Upload"] = "true", ["__RequestVerificationToken"] = token,
        }, "bill.pdf", Pdf);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Empty(Files(world));
    }

    [Fact]
    public async Task A_bill_is_still_there_after_the_application_is_made_again()
    {
        await using var world = await World();
        await Add(world, "bill.pdf", Pdf);
        await using var again = new AppFactory(world.App.DataFolder);
        var client = again.CreateClient(new() { AllowAutoRedirect = false });

        var signIn = await TestApp.SignIn(client, TestApp.Manager, TestApp.Password);

        Assert.Equal(HttpStatusCode.Redirect, signIn.StatusCode);
        Assert.Equal(Pdf, await client.GetByteArrayAsync(Address(1)));
    }

    private static async Task<HttpClient> Manager(TestApp app)
    {
        var manager = await app.SignedIn(TestApp.Manager);
        await UnitScreenTests.Seed(app, ("1", 1m));
        return manager;
    }

    private static Dictionary<string, string> Hidden(string form, Dictionary<string, string> fields)
    {
        foreach (Match hidden in Regex.Matches(form, "<input type=\"hidden\" name=\"([^\"]+)\" value=\"([^\"]*)\""))
        {
            fields[hidden.Groups[1].Value] = WebUtility.HtmlDecode(hidden.Groups[2].Value);
        }

        return fields;
    }

    private static async Task NothingStored(TestApp app)
    {
        using var scope = app.Factory.Services.CreateScope();
        Assert.Empty(await scope.ServiceProvider.GetRequiredService<AppDbContext>().Expenses.ToListAsync());
        Assert.Empty(Directory.GetFiles(Path.Combine(app.DataFolder, "bills")));
    }

    private static string Address(int expense) => $"/expenses/{expense}/bill";

    private static byte[] Content(string extension) => extension switch
    {
        ".jpg" => Jpeg,
        ".png" => Png,
        _ => Pdf,
    };

    private static async Task<SettingsWorld> World()
    {
        var world = await SettingsWorld.Create();
        await UnitScreenTests.Seed(world.App, ("1", 1m), ("2", 1m));
        return world;
    }

    /// <summary>A shared expense of 100 rials, with this file when one is named.</summary>
    private static async Task Add(SettingsWorld world, string name = "", byte[]? content = null) =>
        Assert.Equal(HttpStatusCode.Redirect, (await Send(
            world.Manager, New, ExpenseScreenTests.Fields(amount: "100"), name, content ?? [])).StatusCode);

    private static async Task AddOneUnit(SettingsWorld world, int unit, string date, string kind = "monthly")
    {
        var fields = ExpenseScreenTests.Fields(amount: "100", date: date, kind: kind);
        fields["Input.Split"] = "one";
        fields["Input.Unit"] = unit.ToString();
        var response = await Send(world.Manager, New, fields, "bill.pdf", Pdf);
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
    }

    private static async Task<HttpClient> Resident(SettingsWorld world, string phone)
    {
        var client = world.App.Client();
        var response = await TestApp.SignIn(client, phone, "first-pass-1");
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        return client;
    }

    private static async Task Gets(HttpClient client, bool[] allowed)
    {
        for (var index = 0; index < allowed.Length; index++)
        {
            var response = await client.GetAsync(Address(index + 1));
            Assert.Equal((index + 1, allowed[index] ? HttpStatusCode.OK : HttpStatusCode.NotFound),
                (index + 1, response.StatusCode));
        }
    }

    /// <summary>The form of a page that takes a file.</summary>
    private static string Upload(string page) => Regex.Matches(page, "<form.*?</form>", RegexOptions.Singleline)
        .Select(match => match.Value)
        .Single(form => form.Contains("multipart/form-data"));

    private static async Task<HttpResponseMessage> Send(
        HttpClient client, string address, Dictionary<string, string> fields, string name, byte[] content) =>
        await Post(client, address, Upload(await client.GetStringAsync(address)), fields, name, content);

    private static Task<HttpResponseMessage> Post(
        HttpClient client, string address, string page, Dictionary<string, string> fields, string name,
        byte[] content)
    {
        var body = new MultipartFormDataContent();
        var form = page.Contains("<form") && page.Contains("multipart/form-data") ? Upload(page) : page;
        var all = Hidden(form, new(fields));

        foreach (var (key, value) in all)
        {
            body.Add(new StringContent(value), $"\"{key}\"");
        }

        var file = new ByteArrayContent(content);
        file.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
        file.Headers.TryAddWithoutValidation("Content-Disposition",
            $"form-data; name=\"Input.File\"; filename=\"{name}\"");
        body.Add(file);
        return client.PostAsync(address, body);
    }

    private static void BreakBillFolder(SettingsWorld world)
    {
        var bills = Path.Combine(world.App.DataFolder, "bills");
        Directory.Delete(bills, recursive: true);
        File.WriteAllText(bills, "in the way");
    }

    private static string[] Files(SettingsWorld world) =>
        Directory.GetFiles(Path.Combine(world.App.DataFolder, "bills"));

    private static Task<List<ExpenseEntry>> Expenses(SettingsWorld world) =>
        world.InDatabase(database => database.Expenses.OrderBy(expense => expense.Id).ToListAsync());
}

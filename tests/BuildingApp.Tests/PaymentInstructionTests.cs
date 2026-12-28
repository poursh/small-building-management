using System.Net;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using static BuildingApp.Tests.SettingsWorld;

namespace BuildingApp.Tests;

// Payment instructions and the settings index: docs/design/issue-11/notes.md. The card numbers
// are invented; none starts as a real card does.
public class PaymentInstructionTests
{
    private const string Settings = "/manager/settings";
    private const string Summary = "ذخیره نشد. موارد زیر را درست کنید.";
    private const string Saved = "✓ روش پرداخت ذخیره شد.";
    private const string WrongCard = "شماره کارت ۱۶ رقم است.";
    private const string NoName = "نام صاحب کارت را بنویسید.";
    private const string Unseen = "تا ذخیره نشود، ساکنان روش پرداخت را نمی‌بینند.";
    private const string Seen = "ساکنان همین متن، شماره کارت و نام را در صفحه خانه می‌بینند.";
    private const string Card = "0000 1111 2222 3333";

    [Fact]
    public async Task The_empty_form_is_the_approved_one()
    {
        await using var world = await SettingsWorld.Create();

        var html = await world.Page(Instructions);

        foreach (var part in new[]
        {
            "<h1>روش پرداخت</h1>", "<a href=\"/manager/settings\">→ بازگشت</a>", Unseen,
            ">توضیح برای ساکنان</label>", "<textarea", "rows=\"5\"", "maxlength=\"1000\"",
            ">شماره کارت</label>", "۱۶ رقم</p>", "inputmode=\"numeric\"", ">به نام</label>", ">ذخیره</button>",
        })
        {
            Assert.Contains(part, html);
        }

        Assert.DoesNotContain(Seen, html);
        Assert.DoesNotContain("<nav", html);
        Assert.DoesNotContain("✓", html);
    }

    [Fact]
    public async Task Multi_line_Persian_instructions_are_saved_shown_and_edited()
    {
        await using var world = await SettingsWorld.Create();

        var response = await Save(world, "مبلغ را تا دهم ماه واریز کنید.\r\nرسید را بفرستید.",
            "۰۰۰۰-۱۱۱۱-۲۲۲۲-۳۳۳۳", "  سارا  نمونه ");

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        var html = await world.Page(TestApp.PathOf(response.Headers.Location));
        Assert.Contains($"<div class=\"alert success\" role=\"status\">{Saved}</div>", html);
        Assert.Contains(Seen, html);
        Assert.DoesNotContain(Unseen, html);
        Assert.Equal("مبلغ را تا دهم ماه واریز کنید.\nرسید را بفرستید.", TextOf(html));
        Assert.Equal(Card, ValueOf(html, "Input.Card"));
        Assert.Equal("سارا نمونه", ValueOf(html, "Input.Name"));
        Assert.Equal(
            "مبلغ را تا دهم ماه واریز کنید.\nرسید را بفرستید.", await Stored(world, "payment.text"));
        Assert.Equal("0000111122223333", await Stored(world, "payment.card"));

        await Save(world, "متن تازه", "", "");

        html = await world.Page(Instructions);
        Assert.Equal("متن تازه", TextOf(html));
        Assert.Equal("", ValueOf(html, "Input.Card"));
        Assert.Contains(Seen, html);

        await Save(world, "  ", "", "");

        html = await world.Page(Instructions);
        Assert.Contains(Unseen, html);
        Assert.DoesNotContain(Seen, html);
        Assert.Null(await Stored(world, "payment.text"));
    }

    [Theory]
    [InlineData("1234", "سارا نمونه", WrongCard)]
    [InlineData("0000 1111 2222 3333 4", "سارا نمونه", WrongCard)]
    [InlineData("0000.1111.2222.3333", "سارا نمونه", WrongCard)]
    [InlineData(Card, " ", NoName)]
    public async Task A_wrong_card_or_a_missing_name_saves_nothing(string card, string name, string message)
    {
        await using var world = await SettingsWorld.Create();

        var response = await Save(world, "متن نمونه", card, name);

        var html = await TestApp.Read(response);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Matches($"tabindex=\"-1\" autofocus><a data-enhance-nav=\"false\" href=\"[^\"]*#(card|holder)\">{Summary}</a>", html);
        Assert.Contains($">{message}</p>", html);
        Assert.Single(Regex.Matches(html, "aria-invalid=\"true\""));
        Assert.Equal("متن نمونه", TextOf(html));
        Assert.Equal(card, ValueOf(html, "Input.Card"));
        Assert.Null(await Stored(world, "payment.text"));
    }

    [Fact]
    public async Task A_text_of_a_thousand_characters_is_kept_and_a_longer_one_is_not_saved()
    {
        await using var world = await SettingsWorld.Create();
        // A line break is one character, as the browser counts it.
        var longest = string.Join("\r\n", new string('ا', 499), new string('ب', 500));

        Assert.Equal(HttpStatusCode.Redirect, (await Save(world, longest, "", "")).StatusCode);
        await Assert.ThrowsAnyAsync<Exception>(async () =>
        {
            var response = await Save(world, new string('پ', 1001), "", "");
            response.EnsureSuccessStatusCode();
        });

        Assert.Equal(1000, (await Stored(world, "payment.text"))!.Length);
    }

    [Fact]
    public async Task The_settings_index_says_what_is_not_done()
    {
        await using var world = await SettingsWorld.Create();

        var html = await world.Page(Settings);

        Assert.Contains("دو مورد هنوز کامل نشده است.", html);
        Assert.Equal(3, Regex.Matches(html, "class=\"list-row\"").Count);
        Assert.Equal(3, Regex.Matches(html, "باز کردن <span aria-hidden=\"true\">‹</span>").Count);
        Assert.Equal(2, Regex.Matches(html, "<span class=\"detail warning\">ثبت نشده</span>").Count);
        Assert.Matches($"(?s)دسته‌های هزینه.*href=\"{Balances}\".*مانده‌های اول دوره.*href=\"{Instructions}\".*روش پرداخت", html);

        await world.SaveBalances("");

        html = await world.Page(Settings);
        Assert.Contains("یک مورد هنوز کامل نشده است.", html);
        Assert.Contains("ثبت شده تا پایان آبان ۱۴۰۵", html);

        await Save(world, "متن نمونه", "", "");

        html = await world.Page(Settings);
        Assert.DoesNotContain("کامل نشده است", html);
        Assert.Contains("<span class=\"detail\">ثبت شده</span>", html);

        await Save(world, "", Card, "سارا نمونه");

        Assert.Contains("کارت به نام <bdi>سارا نمونه</bdi>", await world.Page(Settings));
    }

    [Fact]
    public async Task A_resident_cannot_send_the_form()
    {
        await using var world = await SettingsWorld.Create();
        var page = await world.Manager.GetStringAsync(Instructions);
        var resident = await world.App.SignedIn(TestApp.Resident);

        var response = await TestApp.Post(resident, Instructions, page, Fields("متن نمونه", "", ""));

        Assert.NotEqual(HttpStatusCode.Redirect, response.StatusCode);
        Assert.False(response.IsSuccessStatusCode);
        Assert.Null(await Stored(world, "payment.text"));
    }

    private static Dictionary<string, string> Fields(string text, string card, string name) =>
        new() { ["Input.Text"] = text, ["Input.Card"] = card, ["Input.Name"] = name };

    private static Task<HttpResponseMessage> Save(SettingsWorld world, string text, string card, string name) =>
        TestApp.Submit(world.Manager, Instructions, Fields(text, card, name));

    private static Task<string?> Stored(SettingsWorld world, string key) => world.InDatabase(database =>
        database.Settings.Where(setting => setting.Key == key).Select(setting => setting.Value)
            .SingleOrDefaultAsync());

    private static string TextOf(string html) =>
        Regex.Match(html, "<textarea[^>]*>(.*?)</textarea>", RegexOptions.Singleline).Groups[1].Value
            .Replace("\r\n", "\n");

    private static string ValueOf(string html, string name)
    {
        var input = Regex.Match(html, $"<input[^>]*name=\"{Regex.Escape(name)}\"[^>]*>").Value;
        Assert.NotEqual("", input);
        return Regex.Match(input, " value=\"([^\"]*)\"").Groups[1].Value;
    }
}

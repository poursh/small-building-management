using System.Net;
using System.Text.RegularExpressions;

namespace BuildingApp.Tests;

/// <summary>Chooses the unit of an account on its menu.</summary>
internal static class CurrencySteps
{
    /// <param name="asked">Null sends no value.</param>
    public static async Task<HttpResponseMessage> Choose(
        HttpClient client, string? asked, string address = "/account", Dictionary<string, string>? more = null) =>
        await Send(client, await client.GetStringAsync(address), asked, address, more);

    public static Task<HttpResponseMessage> Send(
        HttpClient client, string page, string? asked, string address = "/account", Dictionary<string, string>? more = null)
    {
        // The menu has more forms; only the hidden fields of this one are sent.
        var form = Assert.Single(Regex.Matches(page, "<form[^>]*>.*?</form>", RegexOptions.Singleline),
            form => form.Value.Contains("name=\"currency\"")).Value;
        var fields = new Dictionary<string, string>(more ?? []);
        if (asked is not null)
        {
            fields["currency"] = asked;
        }

        return TestApp.Post(client, address, form, fields);
    }

    public static async Task<string> Get(HttpClient client, string address)
    {
        var response = await client.GetAsync(address);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await TestApp.Read(response);
    }
}

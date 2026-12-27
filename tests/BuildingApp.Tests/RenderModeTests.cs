namespace BuildingApp.Tests;

public class RenderModeTests
{
    [Fact]
    public void No_component_uses_an_interactive_render_mode()
    {
        var components = Directory.GetFiles(
            Path.Combine(RepositoryFolder.Root, "src"), "*.razor", SearchOption.AllDirectories);

        Assert.NotEmpty(components);
        Assert.All(components, file =>
            Assert.DoesNotContain("@rendermode", File.ReadAllText(file)));
    }

    [Fact]
    public async Task Home_page_is_rendered_without_interactive_markers()
    {
        await using var app = new TestApp();
        var client = await app.SignedIn(TestApp.Resident);

        var html = await client.GetStringAsync("/");

        Assert.Contains("<h1", html);
        Assert.DoesNotContain("<!--Blazor:", html);
    }
}

namespace BuildingApp.Tests;

public class RenderModeTests
{
    [Fact]
    public void No_component_uses_an_interactive_render_mode()
    {
        var components = Directory.GetFiles(
            Path.Combine(RepositoryRoot(), "src"), "*.razor", SearchOption.AllDirectories);

        Assert.NotEmpty(components);
        Assert.All(components, file =>
            Assert.DoesNotContain("@rendermode", File.ReadAllText(file)));
    }

    [Fact]
    public async Task Home_page_is_rendered_without_interactive_markers()
    {
        using var folder = new TempFolder();
        await using var app = new AppFactory(folder.Path);

        var html = await app.CreateClient().GetStringAsync("/");

        Assert.Contains("<h1", html);
        Assert.DoesNotContain("<!--Blazor:", html);
    }

    private static string RepositoryRoot()
    {
        var folder = new DirectoryInfo(AppContext.BaseDirectory);
        while (!File.Exists(Path.Combine(folder!.FullName, "BuildingApp.slnx")))
        {
            folder = folder.Parent;
        }

        return folder.FullName;
    }
}

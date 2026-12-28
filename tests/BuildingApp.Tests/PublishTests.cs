using System.Diagnostics;

namespace BuildingApp.Tests;

public class PublishTests
{
    /// <summary>
    /// Publishes the way the Dockerfile does: restore with only the project file present, then
    /// publish without restoring. Running the application from the sources does not show what
    /// such a publish leaves out.
    /// </summary>
    [Fact]
    public async Task Publish_after_a_project_file_only_restore_includes_the_script_and_styles()
    {
        using var folder = new TempFolder();
        var sources = Path.Combine(RepositoryFolder.Root, "src", "BuildingApp");
        var copy = Path.Combine(folder.Path, "BuildingApp");
        var output = Path.Combine(folder.Path, "published");
        Directory.CreateDirectory(copy);
        File.Copy(Path.Combine(sources, "BuildingApp.csproj"), Path.Combine(copy, "BuildingApp.csproj"));

        await Dotnet(copy, "restore");
        CopySources(sources, copy);
        await Dotnet(copy, "publish", "--configuration", "Release", "--no-restore", "--output", output);

        Assert.True(File.Exists(Path.Combine(output, "wwwroot", "_framework", "blazor.web.js")));
        Assert.True(File.Exists(Path.Combine(output, "wwwroot", "app.css")));
        Assert.True(File.Exists(Path.Combine(output, "wwwroot", "dark.css")));
    }

    private static void CopySources(string from, string to)
    {
        foreach (var file in Directory.GetFiles(from, "*", SearchOption.AllDirectories))
        {
            var relative = Path.GetRelativePath(from, file);
            if (relative.Split(Path.DirectorySeparatorChar)[0] is "bin" or "obj" or "data")
            {
                continue;
            }

            var target = Path.Combine(to, relative);
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            File.Copy(file, target, overwrite: true);
        }
    }

    private static async Task Dotnet(string workingFolder, params string[] arguments)
    {
        // A build server left running would keep the output open, and the test waiting.
        var start = new ProcessStartInfo("dotnet", [.. arguments, "--disable-build-servers"])
        {
            WorkingDirectory = workingFolder,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        using var process = Process.Start(start)!;
        var output = process.StandardOutput.ReadToEndAsync();
        var errors = process.StandardError.ReadToEndAsync();
        await process.WaitForExitAsync();

        Assert.True(process.ExitCode == 0, await output + await errors);
    }
}

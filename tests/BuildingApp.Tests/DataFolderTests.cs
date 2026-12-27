namespace BuildingApp.Tests;

public class DataFolderTests
{
    [Fact]
    public void Database_and_bill_folder_are_created_under_the_data_folder()
    {
        using var folder = new TempFolder();
        var dataFolder = Path.Combine(folder.Path, "not-yet-there");
        using var app = new AppFactory(dataFolder);

        app.CreateClient();

        Assert.True(File.Exists(Path.Combine(dataFolder, "building.db")));
        Assert.True(Directory.Exists(Path.Combine(dataFolder, "bills")));
    }
}

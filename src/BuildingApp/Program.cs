using BuildingApp;
using BuildingApp.Attachments;
using BuildingApp.BackupArchive;
using BuildingApp.Components;
using BuildingApp.Excel;
using BuildingApp.Persistence;
using BuildingApp.Security;
using Microsoft.EntityFrameworkCore;

// A server command does its work and ends. Its arguments are not read as settings.
var isCommand = args is [ManagerCommand.Name, ..];
var builder = WebApplication.CreateBuilder(isCommand ? [] : args);
if (isCommand)
{
    builder.Logging.ClearProviders();
}

// Add services to the container.
builder.Services.AddRazorComponents();
builder.Services.AddSingleton<DataFolder>();
builder.Services.AddSingleton<BillFiles>();
builder.Services.AddSingleton<BackupStore>();
builder.Services.AddDbContext<AppDbContext>((services, options) =>
    options.UseSqlite($"Data Source={services.GetRequiredService<DataFolder>().Database}"));
builder.Services.AddSignIn();
builder.Services.AddScoped<BuildingApp.Residents.ResidentRegistry>();
builder.Services.AddMemoryCache();
builder.Services.AddScoped<BuildingApp.Components.Shared.Confirmations>();
builder.Services.AddHealthChecks();

var app = builder.Build();

// Create the database, or bring it up to date, before the first request.
using (var scope = app.Services.CreateScope())
{
    await scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.MigrateAsync();
}

if (isCommand)
{
    return await ManagerCommand.RunAsync(app.Services, args[1..], Console.Out);
}

// A backup is not kept over a restart. Not before the command above, which may run beside the server.
app.Services.GetRequiredService<BackupStore>().RemoveAll();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UsePrivateDownloads();
app.UseAuthentication();
app.UseAuthorization();
// Before the antiforgery check, which reads the form.
app.UseOversizedBillAnswer();
app.UseAntiforgery();
app.UsePersianAntiforgeryRefusal();

app.MapStaticAssets().AllowAnonymous();
app.MapHealthChecks("/health").AllowAnonymous();
app.MapBillDownload();
app.MapBackupDownload();
app.MapReportDownload();
app.MapAllUnitsDownload();
app.MapRazorComponents<App>();

app.Run();
return 0;

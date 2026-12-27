using BuildingApp.Components;
using BuildingApp.Persistence;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorComponents();
builder.Services.AddSingleton<DataFolder>();
builder.Services.AddDbContext<AppDbContext>((services, options) =>
    options.UseSqlite($"Data Source={services.GetRequiredService<DataFolder>().Database}"));
builder.Services.AddHealthChecks();

var app = builder.Build();

// Create the database, or bring it up to date, before the first request.
using (var scope = app.Services.CreateScope())
{
    await scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.MigrateAsync();
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.MapStaticAssets();
app.MapHealthChecks("/health");
app.MapRazorComponents<App>();

app.Run();

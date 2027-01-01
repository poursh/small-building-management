using System.Collections.Concurrent;
using System.IO.Compression;
using System.Net;
using System.Text.RegularExpressions;
using BuildingApp.BackupArchive;
using BuildingApp.Domain;
using BuildingApp.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace BuildingApp.Tests;

// Backup download: docs/design/issue-20/notes.md. All names, numbers, amounts and files are invented.
public class BackupTests
{
    private const string Page = "/manager/settings/backup";

    private const string About =
        "یک فایل شامل پایگاه داده و تصویر قبض‌ها. این فایل اطلاعات خصوصی دارد؛ آن را جای امن نگه دارید.";
    private const string Make = ">ساخت و دانلود پشتیبان</button>";
    private const string Ready = "✓ فایل پشتیبان آماده شد. اگر دانلود شروع نشد، دکمه زیر را بزنید.";
    private const string Again = ">ساخت پشتیبان تازه</button>";
    private const string Failed =
        "پشتیبان ساخته نشد. دوباره تلاش کنید. اگر تکرار شد، فضای دیسک سرور را بررسی کنید.";
    private const string Retry = ">تلاش دوباره</button>";
    private const string Gone = "این فایل پشتیبان دیگر روی سرور نیست. پشتیبان تازه بسازید.";

    private static readonly byte[] Bill = [.. "%PDF-1.7 invented bill"u8];

    [Fact]
    public async Task The_settings_index_leads_to_the_page()
    {
        await using var world = await SettingsWorld.Create();

        var settings = await world.Page("/manager/settings");
        var page = await world.Page(Page);

        Assert.Matches($"(?s)روش پرداخت.*href=\"{Page}\".*<strong>پشتیبان‌گیری</strong>"
            + ".*دانلود پایگاه داده و قبض‌ها.*باز کردن", settings);
        foreach (var part in new[]
        {
            "<h1>پشتیبان‌گیری</h1>", "<a href=\"/manager/settings\">→ بازگشت</a>", "دانلود پشتیبان</h2>", About, Make,
            // What the script shows while the file is made.
            "در حال آماده‌سازی پشتیبان…", "ممکن است چند دقیقه طول بکشد. صفحه را نبندید.", "در حال آماده‌سازی…",
        })
        {
            Assert.Contains(part, page);
        }

        Assert.DoesNotContain("<nav", page);
        Assert.DoesNotContain("✓", page);
        Assert.DoesNotContain(Gone, page);
    }

    [Fact]
    public async Task The_button_makes_one_file_with_the_database_and_all_bill_files()
    {
        await using var world = await SettingsWorld.Create();
        AddBill(world.App.DataFolder, "one.pdf", Bill);
        AddBill(world.App.DataFolder, "two.jpg", [0xFF, 0xD8, 0xFF, 1]);

        var address = await MakeBackup(world.Manager);
        var html = await world.Page(address);
        var download = await world.Manager.GetAsync(DownloadOf(html));

        Assert.Contains($"role=\"status\">{Ready}</div>", html);
        // Each label and its value are one row, which app.css keeps on one line while they fit.
        Assert.Matches("<dl class=\"facts\">"
            + "\\s*<div>\\s*<dt>نام فایل:</dt>\\s*<dd><bdi dir=\"ltr\">backup-14051006.zip</bdi></dd>\\s*</div>"
            + "\\s*<div>\\s*<dt>حجم:</dt>\\s*<dd>۱ مگابایت</dd>\\s*</div>"
            + "\\s*</dl>", html);
        Assert.Contains(">دانلود فایل</a>", html);
        Assert.Contains(Again, html);
        Assert.DoesNotContain(Make, html);
        Assert.Equal(HttpStatusCode.OK, download.StatusCode);
        Assert.Equal("application/zip", download.Content.Headers.ContentType!.MediaType);
        Assert.Equal("attachment", download.Content.Headers.ContentDisposition!.DispositionType);
        Assert.Equal("backup-14051006.zip", download.Content.Headers.ContentDisposition.FileName);
        Assert.Equal("no-store, private", download.Headers.CacheControl!.ToString());
        Assert.Equal("nosniff", download.Headers.GetValues("X-Content-Type-Options").Single());
        using var zip = new ZipArchive(await download.Content.ReadAsStreamAsync());
        Assert.Equal(["bills/one.pdf", "bills/two.jpg", "building.db"], Names(zip));
        Assert.Equal(Bill, Content(zip, "bills/one.pdf"));
    }

    [Fact]
    public async Task A_backup_restored_into_an_empty_folder_shows_the_same_records_balances_and_bills()
    {
        await using var world = await SettingsWorld.Create();
        var unit = await world.Unit("1");
        var monthly = await world.Holding(unit, AccountKind.Monthly);
        await world.SaveBalances("5000", (monthly, "1200", "owes"));
        AddBill(world.App.DataFolder, "kept.pdf", Bill);
        await world.InDatabase(async database =>
        {
            database.Expenses.Add(new ExpenseEntry
            {
                CategoryId = 1, Date = SettingsWorld.Start, Token = Guid.NewGuid(), Bill = "kept.pdf",
                Shares = [new ExpenseShare { UnitId = unit, Amount = 700 }],
            });
            database.Payments.Add(new PaymentEntry
            {
                UnitId = unit, HoldingId = monthly, Date = SettingsWorld.Start, Amount = 300, Token = Guid.NewGuid(),
            });
            return await database.SaveChangesAsync();
        });
        string[] addresses =
        [
            "/manager", "/manager/units", $"/manager/units/{unit}", "/manager/expenses", "/manager/expenses/1",
            "/manager/payments", "/manager/payments/1",
        ];
        var before = new List<string>();
        foreach (var address in addresses)
        {
            before.Add(Body(await world.Page(address)));
        }

        var bytes = await Download(world.Manager);

        using var restored = new TempFolder();
        ZipFile.ExtractToDirectory(new MemoryStream(bytes), restored.Path);
        await using var factory = new AppFactory(restored.Path, new TestClock());
        var client = factory.CreateClient(new() { AllowAutoRedirect = false });
        // The same password as before: the accounts are in the file. The keys are not.
        var signIn = await TestApp.SignIn(client, TestApp.Manager, TestApp.Password);
        Assert.Equal(HttpStatusCode.Redirect, signIn.StatusCode);
        foreach (var (address, expected) in addresses.Zip(before))
        {
            Assert.Equal(expected, Body(await TestApp.Read(await client.GetAsync(address))));
        }

        Assert.Equal(Bill, await client.GetByteArrayAsync("/expenses/1/bill"));
    }

    [Fact]
    public async Task A_restored_backup_keeps_the_unit_each_person_chose()
    {
        await using var world = await SettingsWorld.Create();
        await world.Unit("1");
        await world.SaveBalances("1234567");
        await CurrencySteps.Choose(await ResidentHomeTests.Resident(world, SettingsWorld.Owner), "toman");

        var bytes = await Download(world.Manager);

        using var restored = new TempFolder();
        ZipFile.ExtractToDirectory(new MemoryStream(bytes), restored.Path);
        await using var factory = new AppFactory(restored.Path, new TestClock());
        foreach (var (phone, password, address, fund) in new[]
        {
            (SettingsWorld.Owner, "first-pass-1", "/building", "۱۲۳٬۴۵۶٫۷ تومان"),
            (TestApp.Manager, TestApp.Password, "/manager", "۱٬۲۳۴٬۵۶۷ ریال"),
        })
        {
            var client = factory.CreateClient(new() { AllowAutoRedirect = false });
            await TestApp.SignIn(client, phone, password);
            Assert.Contains(fund, await TestApp.Read(await client.GetAsync(address)));
        }
    }

    [Fact]
    public async Task A_backup_taken_while_entries_are_saved_opens_without_errors()
    {
        await using var app = new TestApp();
        var manager = await app.SignedIn(TestApp.Manager);
        using var stop = new CancellationTokenSource();
        var saved = 0;
        // Two rows at a time, in one transaction: a copy made halfway would hold one of them.
        var writer = Task.Run(async () =>
        {
            while (!stop.IsCancellationRequested)
            {
                using var scope = app.Factory.Services.CreateScope();
                var database = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                database.Settings.Add(new Setting { Key = $"pair.{saved}.a", Value = new string('x', 4000) });
                database.Settings.Add(new Setting { Key = $"pair.{saved}.b", Value = new string('x', 4000) });
                await database.SaveChangesAsync();
                saved++;
            }
        });

        // The writer is stopped also when the test fails: a save still running at the end would keep the
        // database open, and the failure to delete it would be reported in place of what went wrong.
        try
        {
            while (saved < 100 && !writer.IsCompleted)
            {
                await Task.Delay(10);
            }

            for (var round = 0; round < 5; round++)
            {
                var at = saved;
                var bytes = await Download(manager);

                using var restored = new TempFolder();
                ZipFile.ExtractToDirectory(new MemoryStream(bytes), restored.Path);
                var path = Path.Combine(restored.Path, "building.db");
                Assert.Equal("ok", Scalar(path, "PRAGMA integrity_check"));
                var rows = (long)Scalar(path, "SELECT COUNT(*) FROM Settings WHERE Key LIKE 'pair.%'")!;
                Assert.True(rows % 2 == 0 && rows >= at * 2, $"{rows} rows, {at} pairs saved before");
            }
        }
        finally
        {
            stop.Cancel();
            await writer;
        }
    }

    [Fact]
    public async Task A_bill_replaced_while_the_backup_is_made_is_copied_again()
    {
        await using var app = new TestApp();
        var manager = await app.SignedIn(TestApp.Manager);
        await AddExpense(app, "old.pdf");
        AddBill(app.DataFolder, "old.pdf", Bill);
        var copies = 0;
        Store(app).DatabaseCopied = () =>
        {
            if (++copies > 1)
            {
                return;
            }

            AddBill(app.DataFolder, "new.pdf", Bill);
            using var scope = app.Factory.Services.CreateScope();
            var database = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            database.Expenses.Single().Bill = "new.pdf";
            database.SaveChanges();
            File.Delete(Path.Combine(app.DataFolder, "bills", "old.pdf"));
        };

        var bytes = await Download(manager);

        Assert.Equal(2, copies);
        using var restored = new TempFolder();
        ZipFile.ExtractToDirectory(new MemoryStream(bytes), restored.Path);
        Assert.Equal("new.pdf", Scalar(Path.Combine(restored.Path, "building.db"), "SELECT Bill FROM Expenses"));
        Assert.Equal(Bill, File.ReadAllBytes(Path.Combine(restored.Path, "bills", "new.pdf")));
        Assert.False(File.Exists(Path.Combine(restored.Path, "bills", "old.pdf")));
    }

    [Fact]
    public async Task A_bill_that_stays_missing_is_logged_and_the_backup_is_still_made()
    {
        var log = new Warnings();
        await using var app = new TestApp(services: services => services.AddSingleton<ILoggerProvider>(log));
        var manager = await app.SignedIn(TestApp.Manager);
        await AddExpense(app, "lost.pdf");
        await AddExpense(app, "kept.pdf");
        AddBill(app.DataFolder, "kept.pdf", Bill);
        var copies = 0;
        Store(app).DatabaseCopied = () => copies++;

        var ready = await MakeBackup(manager);

        Assert.Equal(3, copies);
        Assert.Contains(Ready, await TestApp.Read(await manager.GetAsync(ready)));
        var warning = Assert.Single(log.Messages, message => message.Contains("backup"));
        Assert.Contains("lost.pdf", warning);
        Assert.DoesNotContain("kept.pdf", warning);
    }

    [Fact]
    public async Task A_failure_after_the_database_is_copied_leaves_no_file_behind()
    {
        await using var app = new TestApp();
        var manager = await app.SignedIn(TestApp.Manager);
        var copied = 0;
        Store(app).DatabaseCopied = () =>
        {
            copied = Directory.GetFiles(Kept(app.DataFolder), "*.db").Length;
            // The zip is begun, and then the bill files cannot be listed.
            Directory.Delete(Path.Combine(app.DataFolder, "bills"), recursive: true);
        };

        var html = await TestApp.Read(await TestApp.Submit(manager, Page, []));

        Assert.Equal(1, copied);
        Assert.Contains(Failed, html);
        Assert.Empty(Directory.GetFiles(Kept(app.DataFolder)));
    }

    // SQLite reports this as an extended form of busy, which lasts while another connection rebuilds the
    // index of the write-ahead log. It is forced here by the locks of SQLite's own, on Windows: elsewhere a
    // process is not held back by its own locks, and the backup rebuilds the index itself.
    [Fact]
    public async Task A_backup_waits_while_the_database_is_being_recovered()
    {
        await using var app = new TestApp();
        var manager = await app.SignedIn(TestApp.Manager);
        var path = Path.Combine(app.DataFolder, "building.db");
        // An open connection keeps the index file.
        using var connection = new SqliteConnection($"Data Source={path};Pooling=False");
        connection.Open();
        using (var command = connection.CreateCommand())
        {
            command.CommandText = "SELECT COUNT(*) FROM Settings";
            command.ExecuteScalar();
        }

        var page = await manager.GetStringAsync(Page);
        Task? release = null;
        FileStream? index = null;
        Store(app).Copying = () =>
        {
            if (!OperatingSystem.IsWindows() || index is not null)
            {
                return;
            }

            index = new FileStream($"{path}-shm", FileMode.Open, FileAccess.ReadWrite, FileShare.ReadWrite);
            // The header, spoilt; and the write and recovery locks, which follow byte 120.
            index.Write(new byte[96]);
            index.Flush();
            index.Lock(120, 1);
            index.Lock(122, 1);
            release = Task.Delay(500).ContinueWith(_ => index.Dispose());
        };

        var response = await TestApp.Post(manager, Page, page, []);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        if (release is not null)
        {
            await release;
        }
    }

    [Theory]
    [InlineData("")]
    [InlineData(TestApp.Resident)]
    public async Task Only_a_manager_gets_the_file_or_makes_one(string visitor)
    {
        await using var app = new TestApp();
        var manager = await app.SignedIn(TestApp.Manager);
        var page = await manager.GetStringAsync(Page);
        var ready = await MakeBackup(manager);
        var download = DownloadOf(await TestApp.Read(await manager.GetAsync(ready)));
        var client = visitor.Length == 0 ? app.Client() : await app.SignedIn(visitor);

        foreach (var address in new[] { Page, ready, download, $"{Page}/no-such-file" })
        {
            var response = await client.GetAsync(address);

            if (visitor.Length == 0)
            {
                Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
                Assert.StartsWith("/sign-in", TestApp.PathOf(response.Headers.Location));
            }
            else
            {
                Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
                Assert.Contains("صفحه پیدا نشد", await TestApp.Read(response));
            }
        }

        var before = Directory.GetFiles(Kept(app.DataFolder));
        var sent = await TestApp.Post(client, Page, page, []);

        Assert.False(sent.IsSuccessStatusCode);
        Assert.Equal(before, Directory.GetFiles(Kept(app.DataFolder)));
    }

    [Fact]
    public async Task Only_one_file_is_kept_and_it_is_not_in_a_public_folder()
    {
        await using var app = new TestApp();
        var manager = await app.SignedIn(TestApp.Manager);

        var first = await MakeBackup(manager);
        var download = DownloadOf(await TestApp.Read(await manager.GetAsync(first)));
        var second = await MakeBackup(manager);

        // The one file, and no copy of the database beside it.
        var kept = Assert.Single(Directory.GetFiles(Kept(app.DataFolder), "*", SearchOption.AllDirectories));
        Assert.Equal(".zip", Path.GetExtension(kept));
        var web = app.Factory.Services.GetRequiredService<Microsoft.AspNetCore.Hosting.IWebHostEnvironment>();
        Assert.Empty(Directory.GetFiles(web.WebRootPath, "*.zip", SearchOption.AllDirectories));
        Assert.Contains(Gone, await TestApp.Read(await manager.GetAsync(first)));
        Assert.Contains(Ready, await TestApp.Read(await manager.GetAsync(second)));
        var old = await manager.GetAsync(download);
        Assert.Equal(HttpStatusCode.Redirect, old.StatusCode);
        var html = await TestApp.Read(await manager.GetAsync(TestApp.PathOf(old.Headers.Location)));
        Assert.Contains($"<div class=\"alert warning\" role=\"alert\">{Gone}</div>", html);
        Assert.Contains(About, html);
        Assert.Contains(Make, html);
    }

    [Fact]
    public async Task The_file_is_removed_an_hour_after_it_was_made()
    {
        var clock = new TimerClock();
        await using var app = new TestApp(clock);
        var manager = await app.SignedIn(TestApp.Manager);
        var ready = await MakeBackup(manager);

        clock.Advance(TimeSpan.FromMinutes(59));
        Assert.Single(Directory.GetFiles(Kept(app.DataFolder)));
        Assert.Contains(Ready, await TestApp.Read(await manager.GetAsync(ready)));

        clock.Advance(TimeSpan.FromMinutes(1));

        // Without a request.
        Assert.Empty(Directory.GetFiles(Kept(app.DataFolder)));
        Assert.Contains(Gone, await TestApp.Read(await manager.GetAsync(ready)));
    }

    [Fact]
    public async Task A_start_removes_what_an_earlier_run_left()
    {
        using var folder = new TempFolder();
        Directory.CreateDirectory(Kept(folder.Path));
        var left = Path.Combine(Kept(folder.Path), "left.db");
        File.WriteAllText(left, "invented");

        await using var factory = new AppFactory(folder.Path);
        await factory.CreateClient().GetAsync("/health");

        Assert.False(File.Exists(left));
    }

    [Fact]
    public async Task A_backup_that_cannot_be_written_says_so_and_can_be_tried_again()
    {
        await using var app = new TestApp();
        var manager = await app.SignedIn(TestApp.Manager);
        if (Directory.Exists(Kept(app.DataFolder)))
        {
            Directory.Delete(Kept(app.DataFolder), recursive: true);
        }

        File.WriteAllText(Kept(app.DataFolder), "in the way");

        var response = await TestApp.Submit(manager, Page, []);
        var html = await TestApp.Read(response);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains($"role=\"alert\">{Failed}</div>", html);
        Assert.Contains(Retry, html);
        Assert.DoesNotContain(Make, html);

        File.Delete(Kept(app.DataFolder));
        Assert.Equal(HttpStatusCode.Redirect, (await TestApp.Post(manager, Page, html, [])).StatusCode);
    }

    private static BackupStore Store(TestApp app) => app.Factory.Services.GetRequiredService<BackupStore>();

    private static async Task AddExpense(TestApp app, string bill)
    {
        using var scope = app.Factory.Services.CreateScope();
        var database = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        database.Expenses.Add(new ExpenseEntry
        {
            CategoryId = 1, Date = SettingsWorld.Start, Token = Guid.NewGuid(), Bill = bill,
        });
        await database.SaveChangesAsync();
    }

    private static string Kept(string dataFolder) => Path.Combine(dataFolder, "backup");

    private static void AddBill(string dataFolder, string name, byte[] content) =>
        File.WriteAllBytes(Path.Combine(dataFolder, "bills", name), content);

    /// <summary>Presses the button; the address of the ready page.</summary>
    private static async Task<string> MakeBackup(HttpClient manager)
    {
        var response = await TestApp.Submit(manager, Page, []);
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        return TestApp.PathOf(response.Headers.Location);
    }

    private static string DownloadOf(string html) =>
        Regex.Match(html, $"href=\"({Page}/[^\"#]+)\"").Groups[1].Value;

    private static async Task<byte[]> Download(HttpClient manager)
    {
        var ready = await MakeBackup(manager);
        return await manager.GetByteArrayAsync(DownloadOf(await manager.GetStringAsync(ready)));
    }

    private static string[] Names(ZipArchive zip) =>
        [.. zip.Entries.Select(entry => entry.FullName).Order(StringComparer.Ordinal)];

    private static byte[] Content(ZipArchive zip, string name)
    {
        using var content = new MemoryStream();
        using var entry = zip.GetEntry(name)!.Open();
        entry.CopyTo(content);
        return content.ToArray();
    }

    // What the page shows, without the values that differ with each visitor.
    private static string Body(string html) => Regex.Replace(
        Regex.Match(html, "(?s)<body>.*?<script").Value,
        "<input type=\"hidden\"[^>]*>|<!--.*?-->", "", RegexOptions.Singleline);

    private static object? Scalar(string database, string sql)
    {
        using var connection = new SqliteConnection($"Data Source={database};Pooling=False");
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        return command.ExecuteScalar();
    }

    /// <summary>Keeps the warnings that are logged.</summary>
    private sealed class Warnings : ILoggerProvider, ILogger
    {
        public ConcurrentQueue<string> Messages { get; } = new();

        public ILogger CreateLogger(string categoryName) => this;

        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => logLevel == LogLevel.Warning;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            if (IsEnabled(logLevel))
            {
                Messages.Enqueue(formatter(state, exception));
            }
        }

        public void Dispose()
        {
        }
    }

    /// <summary>A clock whose timers go off when a test moves it past their time.</summary>
    private sealed class TimerClock : TimeProvider
    {
        private readonly List<Timer> timers = [];
        private DateTimeOffset now = new(2026, 12, 27, 8, 0, 0, TimeSpan.Zero);

        public override DateTimeOffset GetUtcNow() => now;

        public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
        {
            var timer = new Timer(this, () => callback(state));
            timer.Change(dueTime, period);
            lock (timers)
            {
                timers.Add(timer);
            }

            return timer;
        }

        public void Advance(TimeSpan time)
        {
            now += time;
            Timer[] due;
            lock (timers)
            {
                due = [.. timers.Where(timer => timer.Due <= now)];
            }

            foreach (var timer in due)
            {
                timer.Fire();
            }
        }

        private sealed class Timer(TimerClock clock, Action callback) : ITimer
        {
            public DateTimeOffset Due { get; private set; } = DateTimeOffset.MaxValue;

            public bool Change(TimeSpan dueTime, TimeSpan period)
            {
                Due = dueTime == Timeout.InfiniteTimeSpan ? DateTimeOffset.MaxValue : clock.now + dueTime;
                return true;
            }

            public void Fire()
            {
                Due = DateTimeOffset.MaxValue;
                callback();
            }

            public void Dispose() => Due = DateTimeOffset.MaxValue;

            public ValueTask DisposeAsync()
            {
                Dispose();
                return ValueTask.CompletedTask;
            }
        }
    }
}

using System.Globalization;
using BuildingApp.Security;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace BuildingApp.Persistence;

public class AppDbContext(DbContextOptions<AppDbContext> options) : IdentityDbContext<IdentityUser>(options)
{
    public DbSet<Setting> Settings => Set<Setting>();

    public DbSet<SignInFailure> SignInFailures => Set<SignInFailure>();

    public DbSet<Unit> Units => Set<Unit>();

    public DbSet<Person> People => Set<Person>();

    public DbSet<Holding> Holdings => Set<Holding>();

    public DbSet<ExpenseCategory> ExpenseCategories => Set<ExpenseCategory>();

    public DbSet<OpeningBalance> OpeningBalances => Set<OpeningBalance>();

    public DbSet<ExpenseEntry> Expenses => Set<ExpenseEntry>();

    public DbSet<ExpenseShare> ExpenseShares => Set<ExpenseShare>();

    public DbSet<PaymentEntry> Payments => Set<PaymentEntry>();

    public DbSet<MonthClosing> MonthClosings => Set<MonthClosing>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.Entity<Setting>().HasKey(setting => setting.Key);
        modelBuilder.Entity<SignInFailure>().HasKey(failure => failure.Phone);
        modelBuilder.Entity<Unit>(unit =>
        {
            unit.HasIndex(u => u.Key).IsUnique();
            // Whole hundredths: SQLite has no exact decimal type.
            unit.Property(u => u.Weight).HasConversion(
                weight => (long)(weight * 100), hundredths => hundredths / 100m);
        });
        // The first categories are written by their migration and are no part of the model, so that
        // no later migration can put back a name the manager has changed.
        modelBuilder.Entity<ExpenseCategory>().HasIndex(category => category.Key).IsUnique();
        modelBuilder.Entity<Person>()
            .HasOne<IdentityUser>().WithOne().HasForeignKey<Person>(person => person.Id)
            .OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<ExpenseEntry>(expense =>
        {
            expense.HasOne<ExpenseCategory>().WithMany().HasForeignKey(e => e.CategoryId)
                .OnDelete(DeleteBehavior.Restrict);
            expense.HasIndex(e => e.Token).IsUnique();
            // An expense is corrected once.
            expense.HasOne<ExpenseEntry>().WithOne().HasForeignKey<ExpenseEntry>(e => e.ReplacesId)
                .OnDelete(DeleteBehavior.Restrict);
            expense.HasMany(e => e.Shares).WithOne().HasForeignKey(s => s.ExpenseId);
        });
        modelBuilder.Entity<ExpenseShare>(share =>
        {
            share.HasKey(s => new { s.ExpenseId, s.UnitId });
            share.HasOne<Unit>().WithMany().HasForeignKey(s => s.UnitId).OnDelete(DeleteBehavior.Restrict);
            share.Property(s => s.Weight).HasConversion(
                weight => (long?)(weight * 100), hundredths => hundredths / 100m);
        });
        // A table that refers to a holding (payments, opening balances) must do so with
        // DeleteBehavior.Restrict, set explicitly: adding a tenant and correcting an entry can remove
        // a holding, and that must fail rather than take entries with it.
        modelBuilder.Entity<Holding>(holding =>
        {
            // SQL must not follow the server's culture, which may use the Persian calendar.
            var booksStart = Holding.BooksStart.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            holding.HasOne<Unit>().WithMany().HasForeignKey(h => h.UnitId).OnDelete(DeleteBehavior.Restrict);
            holding.HasOne<Person>().WithMany().HasForeignKey(h => h.PersonId).OnDelete(DeleteBehavior.Restrict);
            // One current holder for each account of a unit.
            holding.HasIndex(h => new { h.UnitId, h.Kind }).IsUnique().HasFilter("\"Until\" IS NULL");
            holding.ToTable(table => table.HasCheckConstraint("CK_Holdings_Period",
                $"\"From\" >= '{booksStart}' AND (\"Until\" IS NULL OR \"Until\" > \"From\")"));
        });
        modelBuilder.Entity<OpeningBalance>(balance =>
        {
            balance.HasKey(b => b.HoldingId);
            balance.HasOne<Holding>().WithOne().HasForeignKey<OpeningBalance>(b => b.HoldingId)
                .OnDelete(DeleteBehavior.Restrict);
            balance.ToTable(table => table.HasCheckConstraint("CK_OpeningBalances_Amount", "\"Amount\" <> 0"));
        });
        modelBuilder.Entity<PaymentEntry>(payment =>
        {
            payment.HasOne<Holding>().WithMany().HasForeignKey(p => p.HoldingId).OnDelete(DeleteBehavior.Restrict);
            payment.HasOne<Unit>().WithMany().HasForeignKey(p => p.UnitId).OnDelete(DeleteBehavior.Restrict);
            payment.HasOne<Person>().WithMany().HasForeignKey(p => p.PersonId).OnDelete(DeleteBehavior.Restrict);
            payment.HasIndex(p => p.Token).IsUnique();
            // A payment is corrected once.
            payment.HasOne<PaymentEntry>().WithOne().HasForeignKey<PaymentEntry>(p => p.ReplacesId)
                .OnDelete(DeleteBehavior.Restrict);
            payment.ToTable(table =>
            {
                table.HasCheckConstraint("CK_Payments_Amount", "\"Amount\" > 0");
                // Only a cancelled payment can lose its period, and then it names the payer itself.
                table.HasCheckConstraint("CK_Payments_Payer",
                    "(\"HoldingId\" IS NULL) = (\"PersonId\" IS NOT NULL) "
                    + "AND (\"HoldingId\" IS NOT NULL OR \"CancelledOn\" IS NOT NULL)");
            });
        });
        modelBuilder.Entity<MonthClosing>().HasOne<IdentityUser>().WithMany().HasForeignKey(line => line.By)
            .OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<IdentityRole>().HasData(Role(RoleNames.Manager), Role(RoleNames.Resident));
    }

    // Fixed values, so that the model does not change from one build to the next.
    private static IdentityRole Role(string name) => new()
    {
        Id = name,
        Name = name,
        NormalizedName = name.ToUpperInvariant(),
        ConcurrencyStamp = name,
    };
}

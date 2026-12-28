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
        modelBuilder.Entity<Person>()
            .HasOne<IdentityUser>().WithOne().HasForeignKey<Person>(person => person.Id)
            .OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<Holding>(holding =>
        {
            holding.HasOne<Unit>().WithMany().HasForeignKey(h => h.UnitId).OnDelete(DeleteBehavior.Restrict);
            holding.HasOne<Person>().WithMany().HasForeignKey(h => h.PersonId).OnDelete(DeleteBehavior.Restrict);
            // One current holder for each account of a unit.
            holding.HasIndex(h => new { h.UnitId, h.Kind }).IsUnique().HasFilter("\"Until\" IS NULL");
            holding.ToTable(table => table.HasCheckConstraint("CK_Holdings_Period",
                $"\"From\" >= '{Holding.BooksStart:yyyy-MM-dd}' AND (\"Until\" IS NULL OR \"Until\" > \"From\")"));
        });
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

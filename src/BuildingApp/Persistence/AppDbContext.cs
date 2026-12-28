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

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.Entity<Setting>().HasKey(setting => setting.Key);
        modelBuilder.Entity<SignInFailure>().HasKey(failure => failure.Phone);
        modelBuilder.Entity<Unit>(unit =>
        {
            unit.Property(u => u.Number).UseCollation("NOCASE");
            unit.HasIndex(u => u.Number).IsUnique();
            // Whole hundredths: SQLite has no exact decimal type.
            unit.Property(u => u.Weight).HasConversion(
                weight => (long)(weight * 100), hundredths => hundredths / 100m);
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

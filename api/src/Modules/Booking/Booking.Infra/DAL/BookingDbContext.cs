using Csiusa.Booking.Domain.Organizations;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Csiusa.Booking.Infra.DAL;

public sealed class BookingDbContext(DbContextOptions<BookingDbContext> options) : DbContext(options)
{
    public const string Schema = "booking";

    public DbSet<Domain.Bookings.Booking> Bookings => Set<Domain.Bookings.Booking>();

    public DbSet<Organization> Organizations => Set<Organization>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schema);

        modelBuilder.Entity<Organization>(b =>
        {
            b.ToTable("organizations");
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).ValueGeneratedNever();
            b.HasQueryFilter(x => !x.IsDeleted);
            b.ComplexProperty(x => x.Profile, profile =>
            {
                foreach (var property in typeof(OrganizationProfile).GetProperties())
                {
                    profile.Property(property.PropertyType, property.Name).HasColumnName(property.Name);
                }
            });
        });

        modelBuilder.Entity<Domain.Bookings.Booking>(b =>
        {
            b.ToTable("bookings");
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).ValueGeneratedNever();
        });
    }
}

// Lets `dotnet ef migrations add` run without starting the whole API host.
[System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "CA1812",
    Justification = "Instantiated by dotnet-ef at design time through reflection.")]
internal sealed class BookingDbContextDesignTimeFactory : IDesignTimeDbContextFactory<BookingDbContext>
{
    public BookingDbContext CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<BookingDbContext>()
            .UseNpgsql("Host=localhost;Database=design_time_only",
                o => o.MigrationsHistoryTable("__EFMigrationsHistory", BookingDbContext.Schema))
            .Options);
}

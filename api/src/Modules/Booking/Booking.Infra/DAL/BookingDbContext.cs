using Csiusa.Booking.Domain.Organizations;
using Csiusa.Booking.Domain.Services;
using Csiusa.Booking.Domain.Specialists;
using Csiusa.Booking.Domain.WorkWeeks;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Csiusa.Booking.Infra.DAL;

public sealed class BookingDbContext(DbContextOptions<BookingDbContext> options) : DbContext(options)
{
    public const string Schema = "booking";

    public DbSet<Domain.Bookings.Booking> Bookings => Set<Domain.Bookings.Booking>();

    public DbSet<Organization> Organizations => Set<Organization>();

    public DbSet<Service> Services => Set<Service>();

    public DbSet<Specialist> Specialists => Set<Specialist>();

    public DbSet<WorkWeek> WorkWeeks => Set<WorkWeek>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schema);
        // For the constraint that keeps a Specialist's Bookings apart. EF Core cannot express that one, so it is SQL in
        // the migrations.
        modelBuilder.HasPostgresExtension("btree_gist");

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

        modelBuilder.Entity<Service>(b =>
        {
            b.ToTable("services");
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).ValueGeneratedNever();
            b.Property(x => x.Price).HasPrecision(10, 2);
            b.HasQueryFilter(x => !x.IsDeleted);
            b.HasOne<Organization>().WithMany().HasForeignKey(x => x.OrganizationId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Specialist>(b =>
        {
            b.ToTable("specialists");
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).ValueGeneratedNever();
            b.HasQueryFilter(x => !x.IsDeleted);
            b.HasOne<Organization>().WithMany().HasForeignKey(x => x.OrganizationId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<WorkWeek>(b =>
        {
            b.ToTable("work_weeks");
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).ValueGeneratedNever();
            b.Property(x => x.Hours).StoredAsJson();
            b.Property(x => x.HoursWhenConfirmed).StoredAsJson();
            b.HasOne<Organization>().WithMany().HasForeignKey(x => x.OrganizationId).OnDelete(DeleteBehavior.Restrict);
            // WorkWeekRepository.LockAsync relies on it to start a week only once.
            b.HasIndex(x => new { x.OrganizationId, x.Monday }).IsUnique();
        });

        modelBuilder.Entity<Domain.Bookings.Booking>(b =>
        {
            b.ToTable("bookings");
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).ValueGeneratedNever();
            b.HasOne<Organization>().WithMany().HasForeignKey(x => x.OrganizationId).OnDelete(DeleteBehavior.Restrict);
            b.HasOne<Service>().WithMany().HasForeignKey(x => x.ServiceId).OnDelete(DeleteBehavior.Restrict);
            b.HasOne<Specialist>().WithMany().HasForeignKey(x => x.SpecialistId).OnDelete(DeleteBehavior.Restrict);
            b.HasOne<Specialist>().WithMany().HasForeignKey(x => x.HeldSpecialistId).OnDelete(DeleteBehavior.Restrict);
            b.Property(x => x.Status).HasConversion<string>();
            b.HasIndex(x => new { x.OrganizationId, x.StartsAt });
            b.HasIndex(x => x.CustomerId);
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

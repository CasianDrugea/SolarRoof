using Microsoft.EntityFrameworkCore;
using SolarRoof.Api.Entities;

namespace SolarRoof.Api.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<User> Users => Set<User>();
    public DbSet<RoofSimulation> RoofSimulations => Set<RoofSimulation>();
    public DbSet<ProsumerInstallation> ProsumerInstallations => Set<ProsumerInstallation>();
    public DbSet<SystemParameter> SystemParameters => Set<SystemParameter>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.HasPostgresExtension("postgis");

        modelBuilder.Entity<User>(entity =>
        {
            entity.HasIndex(u => u.Email).IsUnique();
            entity.Property(u => u.Email).HasMaxLength(150);
            entity.Property(u => u.FullName).HasMaxLength(100);
            entity.Property(u => u.Role).HasMaxLength(20);
        });

        modelBuilder.Entity<RoofSimulation>(entity =>
        {
            entity.Property(s => s.RoofPolygon).HasColumnType("geometry(Polygon, 4326)");
            entity.HasIndex(s => s.RoofPolygon).HasMethod("GIST");
            entity.Property(s => s.BuildingLabel).HasMaxLength(120);
            entity.Property(s => s.Orientation).HasMaxLength(5);

            entity.HasOne(s => s.User)
                  .WithMany(u => u.Simulations)
                  .HasForeignKey(s => s.UserId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<ProsumerInstallation>(entity =>
        {
            entity.Property(p => p.Location).HasColumnType("geometry(Point, 4326)");
            entity.HasIndex(p => p.Location).HasMethod("GIST");
            entity.Property(p => p.Status).HasMaxLength(20);

            entity.HasOne(p => p.SubmittedByUser)
                  .WithMany()
                  .HasForeignKey(p => p.SubmittedByUserId)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(p => p.ReviewedByAdmin)
                  .WithMany()
                  .HasForeignKey(p => p.ReviewedByAdminId)
                  .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<SystemParameter>(entity =>
        {
            entity.HasOne(sp => sp.UpdatedByAdmin)
                  .WithMany()
                  .HasForeignKey(sp => sp.UpdatedByAdminId)
                  .OnDelete(DeleteBehavior.Restrict);
        });
    }
}

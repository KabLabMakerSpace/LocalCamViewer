using LocalCamViewer.Core.Models;
using Microsoft.EntityFrameworkCore;

namespace LocalCamViewer.Web.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<Camera> Cameras => Set<Camera>();

    public DbSet<AppSetting> Settings => Set<AppSetting>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Camera>(entity =>
        {
            entity.ToTable("Cameras");
            entity.HasKey(c => c.Id);
            entity.Property(c => c.Name).HasMaxLength(120).IsRequired();
            entity.Property(c => c.Group).HasMaxLength(120);
            entity.Property(c => c.PrimaryRtspUrl).HasMaxLength(500).IsRequired();
            entity.Property(c => c.SubstreamRtspUrl).HasMaxLength(500);
            entity.Property(c => c.SnapshotUrl).HasMaxLength(500);
            entity.HasIndex(c => c.SortOrder);
            entity.HasIndex(c => c.Group);
        });

        modelBuilder.Entity<AppSetting>(entity =>
        {
            entity.ToTable("Settings");
            entity.HasKey(s => s.Key);
            entity.Property(s => s.Key).HasMaxLength(80);
            entity.Property(s => s.Value).HasMaxLength(1000);
        });
    }
}

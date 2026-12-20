using FragTracker.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace FragTracker.Data;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<ProPlayer> Players => Set<ProPlayer>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        var player = model.Entity<ProPlayer>();
        // Retain the exact SQL types of the pre-exam table.
        player.Property(x => x.Team).HasColumnType("nvarchar(max)");
        player.Property(x => x.Game).HasColumnType("nvarchar(max)");
    }
}

public sealed class DesignDbContext : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args) => new(new DbContextOptionsBuilder<AppDbContext>()
        .UseSqlServer("Server=localhost;Database=FragTracker;Integrated Security=true").Options);
}

using Microsoft.EntityFrameworkCore;
using VolleyballManager.Core.Models;

namespace VolleyballManager.Core.Data;

/// <summary>
/// Connection to the local SQLite database (Entity Framework Core).
/// Every DbSet below is one table in the database file.
/// </summary>
public class AppDbContext : DbContext
{
    private readonly string _dbPath;

    public AppDbContext(string dbPath)
    {
        _dbPath = dbPath;
    }

    public DbSet<Player> Players => Set<Player>();
    public DbSet<Team> Teams => Set<Team>();
    public DbSet<VolleyEvent> Events => Set<VolleyEvent>();
    public DbSet<Attendance> Attendances => Set<Attendance>();
    public DbSet<Registration> Registrations => Set<Registration>();

    /// <summary>Default database file: %LocalAppData%\VolleyballManager\volleyball.db</summary>
    public static string DefaultDbPath
    {
        get
        {
            string folder = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "VolleyballManager");
            Directory.CreateDirectory(folder);
            return Path.Combine(folder, "volleyball.db");
        }
    }

    protected override void OnConfiguring(DbContextOptionsBuilder options)
    {
        options.UseSqlite($"Data Source={_dbPath}");
    }

    /// <summary>Table settings: required fields, unique values and links between tables.</summary>
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Team>(team =>
        {
            team.Property(t => t.Name).IsRequired().HasMaxLength(50);
            team.HasIndex(t => t.Name).IsUnique();
        });

        modelBuilder.Entity<Player>(player =>
        {
            player.Property(p => p.Name).IsRequired().HasMaxLength(50);
            // If a team is deleted, its players stay, just without a team.
            player.HasOne<Team>().WithMany().HasForeignKey(p => p.TeamId).OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<VolleyEvent>(ev =>
        {
            ev.ToTable("Events");
            ev.Property(e => e.Title).IsRequired().HasMaxLength(100);
            ev.Property(e => e.Location).IsRequired().HasMaxLength(100);
        });

        modelBuilder.Entity<Attendance>(a =>
        {
            a.HasOne<VolleyEvent>().WithMany().HasForeignKey(x => x.EventId).OnDelete(DeleteBehavior.Cascade);
            a.HasOne<Player>().WithMany().HasForeignKey(x => x.PlayerId).OnDelete(DeleteBehavior.Cascade);
            a.HasIndex(x => new { x.EventId, x.PlayerId }).IsUnique(); // a player is on a training only once
        });

        modelBuilder.Entity<Registration>(r =>
        {
            r.HasOne<VolleyEvent>().WithMany().HasForeignKey(x => x.EventId).OnDelete(DeleteBehavior.Cascade);
            r.HasOne<Team>().WithMany().HasForeignKey(x => x.TeamId).OnDelete(DeleteBehavior.Cascade);
            r.HasIndex(x => new { x.EventId, x.TeamId }).IsUnique(); // a team is registered only once
        });
    }
}

using Api.Domain;

using Microsoft.EntityFrameworkCore;

namespace Api.Data;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Match> Matches => Set<Match>();
    public DbSet<Player> Players => Set<Player>();
    public DbSet<MatchPlayer> MatchPlayers => Set<MatchPlayer>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Match : Un matchGuid ne peut apparaître que dans un seul match
        // (les nulls sont autorisés plusieurs fois : SQLite les traite comme distincts)
        modelBuilder.Entity<Match>()
            .HasIndex(m => m.MatchGuid)
            .IsUnique();

        // Player : Un joueur n'existe qu'une fois par (Platform, PlatformId)
        modelBuilder.Entity<Player>()
            .HasIndex(p => new { p.Platform, p.PlatformId })
            .IsUnique();

        // MatchPlayer : Un joueur n'apparaît qu'une fois par match
        modelBuilder.Entity<MatchPlayer>()
            .HasIndex(mp => new { mp.MatchId, mp.PlayerId })
            .IsUnique();
    }
}
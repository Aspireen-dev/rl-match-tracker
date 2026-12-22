using Api.Data;
using Api.Ingestion;

using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;

namespace Api.Tests;

// Factory de test : héberge l'app réelle en mémoire (WebApplicationFactory), mais avec :
// - une base SQLite temporaire (fichier temp unique par instance) à la place de la vraie connexion,
// - le joueur local factice de TestSeed comme LocalPlayerOptions,
// - les hosted services retirés (pas de client TCP vers le jeu en test),
// - un ContentRoot temp (PUT /api/settings y écrit appsettings.Local.json, jamais dans le repo).
public sealed class CustomWebApplicationFactory : WebApplicationFactory<Program>
{
    private readonly string _dbPath = TempFiles.NewFilePath("rlmt-test", ".db");
    private readonly string _contentRoot = TempFiles.NewDirectoryPath("rlmt-test-root");
    private Task? _migrateTask;
    private Task? _seedTask;

    // Content root temp (où PUT /api/settings écrit appsettings.Local.json) — exposé pour les assertions.
    public string ContentRootPath => _contentRoot;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseContentRoot(_contentRoot);

        builder.ConfigureServices(services =>
        {
            // 1. DbContext sur SQLite temporaire (remplace l'enregistrement AddDbContext du Program.cs)
            services.RemoveAll<DbContextOptions<AppDbContext>>();
            services.RemoveAll<AppDbContext>();
            services.AddDbContext<AppDbContext>(o => o.UseSqlite($"Data Source={_dbPath}"));

            // 2. Joueur local factice (enregistré après le Configure<> du Program.cs → gagne)
            services.Configure<LocalPlayerOptions>(o =>
            {
                o.Platform = TestSeed.LocalPlatform;
                o.AccountId = TestSeed.LocalAccountId;
            });

            // 3. Pas d'ingestion TCP en test
            foreach (ServiceDescriptor d in services.Where(d => d.ServiceType == typeof(IHostedService)).ToList())
            {
                services.Remove(d);
            }
        });
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
        {
            TempFiles.TryDeleteFile(_dbPath);
            TempFiles.TryDeleteDirectory(_contentRoot);
        }
    }

    // Migrate mémoïsé (schéma seul, sans données) — pour les tests "base vide".
    public Task EnsureMigratedAsync() => _migrateTask ??= MigrateAsync();

    // Seed mémoïsé : appelé via IAsyncLifetime dans les classes de test, exécuté une seule fois.
    public Task EnsureSeededAsync() => _seedTask ??= SeedAsync();

    private async Task MigrateAsync()
    {
        using IServiceScope scope = Services.CreateScope();
        AppDbContext db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await db.Database.MigrateAsync();
    }

    private async Task SeedAsync()
    {
        await EnsureMigratedAsync();

        using IServiceScope scope = Services.CreateScope();
        AppDbContext db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        SeedData seed = TestSeed.Build();
        db.Players.AddRange(seed.Players);
        db.Matches.AddRange(seed.Matches);
        db.MatchPlayers.AddRange(seed.MatchPlayers);

        await db.SaveChangesAsync();
    }
}

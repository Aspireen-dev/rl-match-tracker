using Api.Data;
using Api.Endpoints;
using Api.Ingestion;

using Microsoft.EntityFrameworkCore;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

// Secrets locaux par utilisateur/machine, hors repo (ex. LocalPlayer:AccountId via
// `dotnet user-secrets set`). CreateBuilder les charge déjà en Development ; ici on les
// charge explicitement dans tous les environnements (l'appli locale tourne aussi en Production).
if (!builder.Environment.IsDevelopment())
{
    builder.Configuration.AddUserSecrets<Program>(optional: true);
}

builder.Services.Configure<GameStatsOptions>(builder.Configuration.GetSection(GameStatsOptions.SectionName));
builder.Services.Configure<LocalPlayerOptions>(builder.Configuration.GetSection(LocalPlayerOptions.SectionName));

// DbContext : un par requête HTTP (scope), provider SQLite, chaîne de connexion depuis appsettings.json
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection")));

// Parseur du flux (singleton : une seule connexion au jeu à la fois, il garde un compteur de ticks)
builder.Services.AddSingleton<StreamEventParser>();
builder.Services.AddSingleton<MatchAggregator>();
builder.Services.AddSingleton<GameConnectionState>();

builder.Services.AddHostedService<MatchPersistenceService>();
builder.Services.AddHostedService<GameStatsIngestionService>();

WebApplication app = builder.Build();

// Envelope JSON conservée (contrat machine = le status HTTP) + état de la connexion au jeu (itération 3).
app.MapGet("/api/health", (GameConnectionState connectionState) =>
    TypedResults.Ok(new { Status = "ok", GameConnected = connectionState.IsConnected }));

app.MapMatchEndpoints();
app.MapStatsEndpoints();

app.Run();

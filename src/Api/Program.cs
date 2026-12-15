using Api.Data;
using Api.Endpoints;
using Api.Ingestion;

using Microsoft.EntityFrameworkCore;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

// Config locale éditable via la page Réglages (PUT /api/settings), gitignorée.
// Unique source "utilisateur" pour LocalPlayer : surcharge appsettings.json, rechargée à chaud.
builder.Configuration.AddJsonFile("appsettings.Local.json", optional: true, reloadOnChange: true);

builder.Services.Configure<GameStatsOptions>(builder.Configuration.GetSection(GameStatsOptions.SectionName));
builder.Services.Configure<LocalPlayerOptions>(builder.Configuration.GetSection(LocalPlayerOptions.SectionName));

// DbContext : un par requête HTTP (scope), provider SQLite, chaîne de connexion depuis appsettings.json
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection")));

// Parseur du flux (singleton : une seule connexion au jeu à la fois, il garde un compteur de ticks)
builder.Services.AddSingleton<StreamEventParser>();
builder.Services.AddSingleton<MatchAggregator>();
builder.Services.AddSingleton<GameConnectionState>();
builder.Services.AddSingleton<LocalPlayerPresenceState>();

builder.Services.AddHostedService<MatchPersistenceService>();
builder.Services.AddHostedService<GameStatsIngestionService>();

WebApplication app = builder.Build();

app.MapGet("/api/health", (GameConnectionState connectionState, LocalPlayerPresenceState presenceState) =>
    TypedResults.Ok(new
    {
        Status = "ok",
        GameConnected = connectionState.IsConnected,
        LocalPlayerIdentified = presenceState.IdentifiedInLastLobby,  // bool? : null = pas encore de match
    })
);

app.MapSettingsEndpoints();
app.MapMatchEndpoints();
app.MapStatsEndpoints();

app.Run();

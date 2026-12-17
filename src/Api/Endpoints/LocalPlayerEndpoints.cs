using Api.Data;
using Api.Ingestion;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Api.Endpoints;

// GET /api/local-player/identified : le joueur local configuré apparaît-il dans au moins
// un match enregistré en base ? null = config incomplète ou aucun match en base.
// Calculé depuis la base → rétroactif (fonctionne même après un redémarrage).
public sealed record IdentifiedDto(bool? Identified);

public static class LocalPlayerEndpoints
{
    public static void MapLocalPlayerEndpoints(this WebApplication app)
    {
        app.MapGet("/api/local-player/identified", GetIdentified);
    }

    private static async Task<IResult> GetIdentified(AppDbContext db, IOptionsMonitor<LocalPlayerOptions> options)
    {
        if (!options.CurrentValue.TryResolveLocalPlayer(out string? platform, out string? accountId))
        {
            return TypedResults.Ok(new IdentifiedDto(null));
        }

        bool anyMatch = await db.Matches.AsNoTracking().AnyAsync();
        if (!anyMatch)
        {
            return TypedResults.Ok(new IdentifiedDto(null));
        }

        bool identified = await db.MatchPlayers.AsNoTracking()
            .AnyAsync(mp => mp.Player!.Platform == platform && mp.Player.PlatformId == accountId);

        return TypedResults.Ok(new IdentifiedDto(identified));
    }
}
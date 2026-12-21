using Api.Data;
using Api.Domain;
using Api.Ingestion;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Api.Endpoints;

// GET /api/matches (paginé, filtres optionnels : PlaylistId, mine=mes matchs du joueur local) + GET /api/matches/{id}.
// Les requêtes projettent directement en DTO (Select) : RawPayload n'est jamais chargé.

public static class MatchEndpoints
{
    private const int DefaultPageSize = 20;
    private const int MaxPageSize = 100;

    // Query params de GET /api/matches, bindés individuellement depuis la query string ([AsParameters]).
    public sealed record MatchQuery(
        bool Mine = true,
        int Page = 1,
        int PageSize = DefaultPageSize,
        int? PlaylistId = null);

    public static void MapMatchEndpoints(this WebApplication app)
    {
        app.MapGet("/api/matches", GetMatches);
        app.MapGet("/api/matches/{id:int}", GetMatch);
    }

    private static async Task<IResult> GetMatches(AppDbContext db, IOptionsMonitor<LocalPlayerOptions> localPlayerOptions, [AsParameters] MatchQuery q)
    {
        int currentPage = Math.Max(1, q.Page);
        int currentPageSize = Math.Clamp(q.PageSize, 1, MaxPageSize);

        IQueryable<Match> query = db.Matches.AsNoTracking();
        if (q.PlaylistId is not null)
        {
            query = query.Where(m => m.PlaylistId == q.PlaylistId);
        }

        // mine=true (défaut) : uniquement les matchs auxquels participe le joueur local configuré.
        // Sans joueur configuré, aucun filtre (on retourne tous les matchs).
        if (q.Mine && localPlayerOptions.CurrentValue.TryResolveLocalPlayer(out string? platform, out string? accountId))
        {
            query = query.Where(m => m.MatchPlayers.Any(mp =>
                mp.Player!.Platform == platform && mp.Player.PlatformId == accountId));
        }

        int totalCount = await query.CountAsync();

        List<MatchListItemDto> items = await query
            .OrderByDescending(m => m.PlayedAt)
            .Skip((currentPage - 1) * currentPageSize)
            .Take(currentPageSize)
            .Select(m => new MatchListItemDto(
                m.Id, m.MatchGuid, m.PlayedAt, m.Arena, m.PlaylistId, m.DurationSeconds,
                m.IsOvertime, m.WinnerTeamNum, m.BlueScore, m.OrangeScore))
            .ToListAsync();

        return TypedResults.Ok(new PagedResult<MatchListItemDto>(items, currentPage, currentPageSize, totalCount));
    }

    private static async Task<IResult> GetMatch(AppDbContext db, int id)
    {
        MatchDetailDto? dto = await db.Matches
            .AsNoTracking()
            .Where(m => m.Id == id)
            .Select(m => new MatchDetailDto(
                m.Id, m.MatchGuid, m.PlayedAt, m.Arena, m.PlaylistId, m.DurationSeconds,
                m.IsOvertime, m.WinnerTeamNum, m.BlueScore, m.OrangeScore,
                m.MatchPlayers
                    .OrderBy(mp => mp.TeamNum)
                    .ThenByDescending(mp => mp.Score)
                    .Select(mp => new MatchPlayerDto(
                        mp.Player!.DisplayName, mp.Player.Platform, mp.Player.PlatformId,
                        mp.TeamNum, mp.Score, mp.Goals, mp.Assists, mp.Saves, mp.Shots, mp.Demos))
                    .ToList()))
            .FirstOrDefaultAsync();

        IResult result = dto is null ? TypedResults.NotFound() : TypedResults.Ok(dto);
        return result;
    }
}

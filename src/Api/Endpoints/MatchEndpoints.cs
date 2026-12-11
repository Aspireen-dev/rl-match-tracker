using Api.Data;
using Api.Domain;

using Microsoft.EntityFrameworkCore;

namespace Api.Endpoints;

// GET /api/matches (paginé, filtre optionnel par PlaylistId) + GET /api/matches/{id}.
// Les requêtes projettent directement en DTO (Select) : RawPayload n'est jamais chargé.

public static class MatchEndpoints
{
    private const int DefaultPageSize = 20;
    private const int MaxPageSize = 100;

    public static void MapMatchEndpoints(this WebApplication app)
    {
        app.MapGet("/api/matches", async (AppDbContext db, int page = 1, int pageSize = DefaultPageSize, int? playlistId = null) =>
        {
            int currentPage = Math.Max(1, page);
            int currentPageSize = Math.Clamp(pageSize, 1, MaxPageSize);

            IQueryable<Match> query = db.Matches.AsNoTracking();
            if (playlistId is not null)
            {
                query = query.Where(m => m.PlaylistId == playlistId);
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
        });

        app.MapGet("/api/matches/{id:int}", async (int id, AppDbContext db) =>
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
        });
    }
}

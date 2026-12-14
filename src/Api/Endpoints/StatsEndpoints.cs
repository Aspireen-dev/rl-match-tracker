using Api.Data;
using Api.Domain;
using Api.Ingestion;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Api.Endpoints;

// GET /api/stats/overview : stats du joueur local (PrimaryId configuré).
// Win = le WinnerTeamNum du match égale le TeamNum du joueur local dans ce match.

public sealed record ModeStatsDto(int? PlaylistId, int MatchCount, int WinCount, int LossCount, double? WinRate);

public sealed record StatsOverviewDto(
    int MatchCount,
    int WinCount,
    int LossCount,
    double? WinRate,
    double AvgGoals,
    double AvgAssists,
    double AvgSaves,
    IReadOnlyList<ModeStatsDto> ByMode);

public sealed record DailyStatsDto(
    string Date,        // "yyyy-MM-dd"
    int MatchCount,
    int WinCount,
    int LossCount,
    double AvgGoals,
    double AvgAssists,
    double AvgSaves);

public static class StatsEndpoints
{
    public static void MapStatsEndpoints(this WebApplication app)
    {
        app.MapGet("/api/stats/overview", GetOverview);
        app.MapGet("/api/stats/daily", GetDaily);
    }

    private static async Task<IResult> GetOverview(AppDbContext db, IOptions<LocalPlayerOptions> localPlayerOptions)
    {
            IQueryable<MatchPlayer> matchPlayers = db.MatchPlayers.AsNoTracking().Include(mp => mp.Match);

            if (TryResolveLocalPlayer(localPlayerOptions.Value, out string? platform, out string? accountId))
            {
                matchPlayers = matchPlayers.Where(mp =>
                    mp.Player!.Platform == platform && mp.Player.PlatformId == accountId);
            }
            else
            {
                matchPlayers = matchPlayers.Where(mp => false); // pas de joueur local configuré
            }

            List<MatchPlayer> myRows = await matchPlayers.ToListAsync();

            int matchCount = myRows.Count;
            int winCount = myRows.Count(mp => mp.Match!.WinnerTeamNum == mp.TeamNum);
            int lossCount = myRows.Count(mp => mp.Match!.WinnerTeamNum is not null && mp.Match.WinnerTeamNum != mp.TeamNum);
            double? winRate = (winCount + lossCount) > 0 ? (double)winCount / (winCount + lossCount) : null;

            double avgGoals = matchCount > 0 ? myRows.Average(mp => mp.Goals) : 0;
            double avgAssists = matchCount > 0 ? myRows.Average(mp => mp.Assists) : 0;
            double avgSaves = matchCount > 0 ? myRows.Average(mp => mp.Saves) : 0;

            // Volume par mode en SQL ; win/loss par mode calculés en mémoire sur myRows
            // (les sous-requêtes corrélées sur collection mémoire ne sont pas traduisibles en SQL).
            List<ModeStatsDto> modeVolumes = await db.Matches
                .AsNoTracking()
                .GroupBy(m => m.PlaylistId)
                .Select(g => new ModeStatsDto(g.Key, g.Count(), 0, 0, null))
                .ToListAsync();

            List<ModeStatsDto> byMode = modeVolumes
                .Select(mode =>
                {
                    List<MatchPlayer> myModeRows = myRows.Where(mp => mp.Match!.PlaylistId == mode.PlaylistId).ToList();
                    int modeWinCount = myModeRows.Count(mp => mp.Match!.WinnerTeamNum == mp.TeamNum);
                    int modeLossCount = myModeRows.Count(mp => mp.Match!.WinnerTeamNum is not null && mp.Match.WinnerTeamNum != mp.TeamNum);
                    int modeMatchCount = modeWinCount + modeLossCount;
                    return mode with
                    {
                        WinCount = modeWinCount,
                        LossCount = modeLossCount,
                        WinRate = modeMatchCount > 0 ? (double)modeWinCount / modeMatchCount : null,
                    };
                })
                .OrderByDescending(m => m.MatchCount)
                .ToList();

            return TypedResults.Ok(new StatsOverviewDto(
                matchCount, winCount, lossCount, winRate,
                avgGoals, avgAssists, avgSaves, byMode));
    }

    private static async Task<IResult> GetDaily(AppDbContext db, IOptions<LocalPlayerOptions> localPlayerOptions, int days = 30)
    {
        if (!TryResolveLocalPlayer(localPlayerOptions.Value, out string? platform, out string? accountId))
            {
                return TypedResults.Ok(new List<DailyStatsDto>()); // pas de joueur local configuré
            }

            DateTime cutoff = DateTime.UtcNow.AddDays(-Math.Clamp(days, 1, 365));

            var rows = await db.MatchPlayers
                .AsNoTracking()
                .Where(mp => mp.Player!.Platform == platform && mp.Player.PlatformId == accountId)
                .Where(mp => mp.Match!.PlayedAt >= cutoff)
                .GroupBy(mp => mp.Match!.PlayedAt.Date)
                .Select(g => new
                {
                    Date = g.Key,
                    MatchCount = g.Count(),
                    WinCount = g.Count(mp => mp.Match!.WinnerTeamNum == mp.TeamNum),
                    LossCount = g.Count(mp => mp.Match!.WinnerTeamNum != null && mp.Match!.WinnerTeamNum != mp.TeamNum),
                    AvgGoals = g.Average(mp => mp.Goals),
                    AvgAssists = g.Average(mp => mp.Assists),
                    AvgSaves = g.Average(mp => mp.Saves),
                })
                .ToListAsync();

            // ToString() n'est pas traduit en SQL, donc on fait le tri et la projection en mémoire après récupération des données.
            List<DailyStatsDto> daily = rows
                .OrderBy(r => r.Date)
                .Select(r => new DailyStatsDto(
                    r.Date.ToString("yyyy-MM-dd"), r.MatchCount, r.WinCount, r.LossCount,
                    r.AvgGoals, r.AvgAssists, r.AvgSaves))
                .ToList();

            return TypedResults.Ok(daily);
    }

    private static bool TryResolveLocalPlayer(LocalPlayerOptions localPlayerOptions, out string? platform, out string? accountId)
    {
        platform = string.IsNullOrWhiteSpace(localPlayerOptions.Platform) ? null : localPlayerOptions.Platform;
        accountId = string.IsNullOrWhiteSpace(localPlayerOptions.AccountId) ? null : localPlayerOptions.AccountId;
        
        return platform is not null
            && accountId is not null;
    }
}

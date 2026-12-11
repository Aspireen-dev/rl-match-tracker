using Api.Data;
using Api.Domain;
using Api.Ingestion;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Api.Endpoints;

// GET /api/stats/overview : agrégats globaux + stats du joueur local (PrimaryId configuré).
// Win = le WinnerTeamNum du match égale le TeamNum du joueur local dans ce match.

public sealed record ModeStatsDto(int? PlaylistId, int Matches, int Wins, int Losses, double? WinRate);

public sealed record StatsOverviewDto(
    int TotalMatches,
    int MyMatches,
    int Wins,
    int Losses,
    double? WinRate,
    double AvgGoals,
    double AvgAssists,
    double AvgSaves,
    IReadOnlyList<ModeStatsDto> ByMode);

public static class StatsEndpoints
{
    public static void MapStatsEndpoints(this WebApplication app)
    {
        app.MapGet("/api/stats/overview", async (AppDbContext db, IOptions<LocalPlayerOptions> localPlayerOptions) =>
        {
            int totalMatches = await db.Matches.AsNoTracking().CountAsync();

            // "Mes matchs" : jointure via le PrimaryId configuré (Platform|AccountId|0), jamais un flag sur Player.
            string? configuredPrimaryId = localPlayerOptions.Value.ConfiguredPrimaryId;
            string? platform = null;
            string? accountId = null;
            if (configuredPrimaryId is not null)
            {
                string[] parts = configuredPrimaryId.Split('|');
                if (parts.Length >= 2)
                {
                    platform = parts[0];
                    accountId = parts[1];
                }
            }

            IQueryable<MatchPlayer> myMatchPlayers = db.MatchPlayers.AsNoTracking().Include(mp => mp.Match);
            if (platform is not null && accountId is not null)
            {
                myMatchPlayers = myMatchPlayers.Where(mp =>
                    mp.Player!.Platform == platform && mp.Player.PlatformId == accountId);
            }
            else
            {
                myMatchPlayers = myMatchPlayers.Where(mp => false); // pas de joueur local configuré
            }

            List<MatchPlayer> myRows = await myMatchPlayers.ToListAsync();

            int myMatches = myRows.Count;
            int wins = myRows.Count(mp => mp.Match!.WinnerTeamNum == mp.TeamNum);
            int losses = myRows.Count(mp => mp.Match!.WinnerTeamNum is not null && mp.Match.WinnerTeamNum != mp.TeamNum);
            double? winRate = (wins + losses) > 0 ? (double)wins / (wins + losses) : null;

            double avgGoals = myMatches > 0 ? myRows.Average(mp => mp.Goals) : 0;
            double avgAssists = myMatches > 0 ? myRows.Average(mp => mp.Assists) : 0;
            double avgSaves = myMatches > 0 ? myRows.Average(mp => mp.Saves) : 0;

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
                    List<MatchPlayer> mine = myRows.Where(mp => mp.Match!.PlaylistId == mode.PlaylistId).ToList();
                    int modeWins = mine.Count(mp => mp.Match!.WinnerTeamNum == mp.TeamNum);
                    int modeLosses = mine.Count(mp => mp.Match!.WinnerTeamNum is not null && mp.Match.WinnerTeamNum != mp.TeamNum);
                    int modeFullyPlayedMatches = modeWins + modeLosses;
                    return mode with
                    {
                        Wins = modeWins,
                        Losses = modeLosses,
                        WinRate = modeFullyPlayedMatches > 0 ? (double)modeWins / modeFullyPlayedMatches : null,
                    };
                })
                .OrderByDescending(m => m.Matches)
                .ToList();

            return TypedResults.Ok(new StatsOverviewDto(
                totalMatches, myMatches, wins, losses, winRate,
                avgGoals, avgAssists, avgSaves, byMode));
        });
    }
}

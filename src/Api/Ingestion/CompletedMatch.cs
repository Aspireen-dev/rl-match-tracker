using Api.Ingestion.Dtos;

namespace Api.Ingestion;

// Contrat interne entre le MatchAggregator (qui détecte la fin d'un match dans le flux)
// et le MatchPersistenceService (qui l'écrit en base) — ni une entité Domain, ni un DTO d'API.
// RawPayload = flux JSON brut du match (JSONL), compressé gzip uniquement au stockage en base.
public sealed record CompletedMatch(
    string MatchGuid, DateTime PlayedAt, string? Arena, int? PlaylistId, int? DurationSeconds,
    bool IsOvertime, int? WinnerTeamNum, int BlueScore, int OrangeScore, List<CompletedMatchPlayer> Players,
    string RawPayload)
{
    // Mapping pur (testable avec une fixture) : dernier UpdateState du match -> CompletedMatch.
    public static CompletedMatch FromSnapshot(string matchGuid, DateTime startedAt, double? firstTimeSeconds, UpdateStateDto lastUpdate, int? winnerTeamNum, string rawPayload)
    {
        GameDto game = lastUpdate.Game;

        int blueScore = game.Teams.FirstOrDefault(t => t.TeamNum == 0)?.Score ?? 0;
        int orangeScore = game.Teams.FirstOrDefault(t => t.TeamNum == 1)?.Score ?? 0;
        int? duration = firstTimeSeconds.HasValue ? (int)(firstTimeSeconds.Value - game.TimeSeconds) : null; // overtime = durée négative, donc ce sera ajouté aux 300 secondes de base pour le match
        
        return new CompletedMatch(matchGuid, startedAt, game.Arena, game.PlaylistId, duration, game.bOvertime, winnerTeamNum, blueScore, orangeScore, MapPlayers(lastUpdate.Players), rawPayload);
    }

    // Split du PrimaryId "Platform|Uid|Splitscreen" ; splitscreen != 0 ignoré (V1, titulaire du compte = 0).
    private static List<CompletedMatchPlayer> MapPlayers(List<PlayerDto> players)
    {
        return players
            .Where(p => p.PrimaryId?.Split('|') is [{ Length: > 0 }, { Length: > 0 }, "0"])
            .Select(p =>
            {
                string[] parts = p.PrimaryId!.Split('|');
                return new CompletedMatchPlayer(parts[0], parts[1], p.Name ?? "", p.TeamNum, p.Score, p.Goals, p.Assists, p.Saves, p.Shots, p.Demos);
            })
            .ToList();
    }
}
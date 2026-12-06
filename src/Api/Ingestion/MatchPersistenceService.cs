using System.IO.Compression;
using System.Text;

using Api.Data;
using Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace Api.Ingestion;

// Consomme le channel du MatchAggregator et écrit chaque match terminé en base.
// Un scope DI (et donc un AppDbContext) neuf PAR MATCH : jamais de DbContext partagé.
public sealed class MatchPersistenceService(
    ILogger<MatchPersistenceService> logger,
    IServiceScopeFactory scopeFactory,
    MatchAggregator aggregator) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken cancellationToken)
    {
        await foreach (CompletedMatch match in aggregator.CompletedMatches.ReadAllAsync(cancellationToken))
        {
            try
            {
                await PersistAsync(match, cancellationToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogWarning(ex, "Échec persistance match {MatchGuid}", match.MatchGuid);  // on continue avec le suivant
            }
        }
    }

    private async Task PersistAsync(CompletedMatch match, CancellationToken ct)
    {
        await using AsyncServiceScope scope = scopeFactory.CreateAsyncScope();
        AppDbContext db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        // MatchGuid déjà en base (replay, doublon) → on ne touche à rien
        if (await db.Matches.AnyAsync(m => m.MatchGuid == match.MatchGuid, ct))
        {
            if (logger.IsEnabled(LogLevel.Debug))
            {
                logger.LogDebug("Match {MatchGuid} déjà en base, ignoré", match.MatchGuid);
            }

            return;
        }

        // Joueurs existants du match, en UN seul SELECT (Contains -> SQL IN), filtrage fin par paire en mémoire
        List<string> platformIds = match.Players.Select(p => p.PlatformId).Distinct().ToList();
        List<Player> candidates = await db.Players
            .Where(p => platformIds.Contains(p.PlatformId))
            .ToListAsync(ct);
        Dictionary<(string, string), Player> playersByKey = candidates.ToDictionary(p => (p.Platform, p.PlatformId));

        Match matchEntity = new Match
        {
            MatchGuid = match.MatchGuid,
            PlayedAt = match.PlayedAt,
            Arena = match.Arena,
            PlaylistId = match.PlaylistId,
            DurationSeconds = match.DurationSeconds,
            IsOvertime = match.IsOvertime,
            WinnerTeamNum = match.WinnerTeamNum,
            BlueScore = match.BlueScore,
            OrangeScore = match.OrangeScore,
            RawPayload = CompressGzip(Encoding.UTF8.GetBytes(match.RawPayload)) // flux brut du match, compressé
        };

        db.Matches.Add(matchEntity);

        foreach (CompletedMatchPlayer cmp in match.Players)
        {
            if (!playersByKey.TryGetValue((cmp.Platform, cmp.PlatformId), out Player? player))
            {
                player = new Player
                {
                    Platform = cmp.Platform,
                    PlatformId = cmp.PlatformId,
                    DisplayName = cmp.DisplayName 
                };

                db.Players.Add(player);
                playersByKey[(cmp.Platform, cmp.PlatformId)] = player;
            }
            else if (player.DisplayName != cmp.DisplayName)
            {
                player.DisplayName = cmp.DisplayName;   // entité trackée : UPDATE auto au SaveChanges, pas besoin de db.Players.Update
            }

            matchEntity.MatchPlayers.Add(new MatchPlayer   // navigation : EF renseigne MatchId/PlayerId tout seul
            {
                Player = player,
                TeamNum = cmp.TeamNum,
                Score = cmp.Score,
                Goals = cmp.Goals,
                Assists = cmp.Assists,
                Saves = cmp.Saves,
                Shots = cmp.Shots,
                Demos = cmp.Demos
            });
        }

        await db.SaveChangesAsync(ct);   // une seule transaction : match + nouveaux joueurs + matchplayers
    }

    // Compression gzip du flux JSON brut (JSONL) -> BLOB. Taux mesuré ~56x sur une vraie capture.
    private static byte[] CompressGzip(byte[] data)
    {
        using MemoryStream output = new();
        using (GZipStream gzip = new(output, CompressionLevel.Optimal))
        {
            gzip.Write(data, 0, data.Length);
        }
        return output.ToArray();
    }
}
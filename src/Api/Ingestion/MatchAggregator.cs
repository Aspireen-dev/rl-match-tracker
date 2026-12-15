using System.Text;
using System.Threading.Channels;
using Api.Ingestion.Dtos;
using Microsoft.Extensions.Options;

namespace Api.Ingestion;

// Singleton : garde l'état du match en cours (guid, date de début, dernier UpdateState vu)
// et pousse un CompletedMatch dans le channel quand le match se termine.
public sealed class MatchAggregator(ILogger<MatchAggregator> logger, IOptionsMonitor<LocalPlayerOptions> localPlayerOptions, LocalPlayerPresenceState localPlayerPresenceState)
{
    private readonly Channel<CompletedMatch> _completedMatches = Channel.CreateUnbounded<CompletedMatch>();

    public ChannelReader<CompletedMatch> CompletedMatches => _completedMatches.Reader;

    // État du match en cours (null = aucun)
    private string? _currentMatchGuid;
    private double? _firstTimeSeconds;
    private DateTime _startedAt;
    private UpdateStateDto? _lastUpdate;

    // Buffer du flux brut (JSONL) du match en cours, pour le RawPayload compressé en base.
    private readonly StringBuilder _rawBuffer = new();

    // PrimaryId attendu, relu à chaque check via IOptionsMonitor : un changement fait via
    // la page Réglages (PUT /api/settings → appsettings.Local.json, reloadOnChange) est pris
    // en compte sans redémarrer. IOptions.Value serait figé au démarrage.
    private string? ConfiguredPrimaryId => localPlayerOptions.CurrentValue.ConfiguredPrimaryId;

    // Vrai une fois le joueur local trouvé dans un lobby (le check ne tourne plus après).
    private bool _localPlayerReported;

    public void Handle(ParsedStreamEvent parsed, string rawJson)
    {
        // On bufferise tout ce qui arrive pendant un match ouvert (y compris le MatchCreated qui l'ouvre).
        if (_currentMatchGuid is not null
            || parsed.Event == StreamEvents.MatchCreated)
        {
            _rawBuffer.Append(rawJson).Append('\n');
        }

        switch (parsed.Event)
        {
            case StreamEvents.MatchCreated when parsed.Payload is MatchEventDto created && created.MatchGuid is not null:
                StartMatch(created.MatchGuid);
                break;

            case StreamEvents.UpdateState when parsed.Payload is UpdateStateDto update && update.MatchGuid == _currentMatchGuid:
                if (_lastUpdate is null)
                {
                    _firstTimeSeconds = update.Game.TimeSeconds;
                }

                TryReportLocalPlayer(update);

                _lastUpdate = update;               // dernier snapshot = stats finales
                break;

            case StreamEvents.MatchEnded when parsed.Payload is MatchEventDto ended && ended.MatchGuid == _currentMatchGuid:
                Finalize(ended.WinnerTeamNum);      // fin propre, avec gagnant
                break;

            case StreamEvents.MatchDestroyed when parsed.Payload is MatchEventDto destroyed && destroyed.MatchGuid == _currentMatchGuid:
                Finalize(null);                     // match interrompu
                break;
        }
    }

    // Le lobby se remplit après le MatchCreated (Players vide au début) : on check à chaque tick
    // jusqu'à trouver le joueur configuré. Coût négligeable (~8 comparaisons de strings), et le flag
    // coupe le check dès la détection.
    private void TryReportLocalPlayer(UpdateStateDto update)
    {
        if (!_localPlayerReported
            && ConfiguredPrimaryId is not null
            && update.Players.Any(p => p.PrimaryId == ConfiguredPrimaryId))
        {
            _localPlayerReported = true;
            localPlayerPresenceState.Set(true);
            logger.LogInformation("Joueur local identifié dans le lobby");
        }
    }

    private void StartMatch(string guid)
    {
        if (_currentMatchGuid is not null
            && _currentMatchGuid != guid)
        {
            Finalize(null);            // match précédent jamais terminé (flux coupé) : on le finalise avec le dernier snapshot
        }

        _currentMatchGuid = guid;
        _firstTimeSeconds = null;
        _startedAt = DateTime.UtcNow;
        _lastUpdate = null;

        logger.LogInformation("Match commencé: {MatchGuid}", guid);
    }

    private void Finalize(int? winnerTeamNum)
    {
        if (_currentMatchGuid is null
            || _lastUpdate is null)
        {
            Reset();    // match jamais commencé ou jamais mis à jour : on ignore
            return;
        }

        ReportLocalPlayerMissingIfNeeded();

        CompletedMatch completedMatch = CompletedMatch.FromSnapshot(_currentMatchGuid, _startedAt, _firstTimeSeconds, _lastUpdate, winnerTeamNum, _rawBuffer.ToString());
        _completedMatches.Writer.TryWrite(completedMatch);
        
        logger.LogInformation("Match {MatchGuid} terminé: {BlueScore}-{OrangeScore}, {PlayerCount} joueurs, winner={WinnerTeamNum}",
            completedMatch.MatchGuid, completedMatch.BlueScore, completedMatch.OrangeScore, completedMatch.Players.Count, completedMatch.WinnerTeamNum);

        Reset();
    }

    // Bilan une fois le match terminé : warning si le joueur configuré n'a jamais été vu.
    private void ReportLocalPlayerMissingIfNeeded()
    {
        if (_localPlayerReported)
        {
            return;
        }

        localPlayerPresenceState.Set(false);

        if (ConfiguredPrimaryId is null)
        {
            logger.LogWarning("LocalPlayer non configuré (AccountId vide) — joueur local non identifiable, régler via la page Réglages");
        }
        else
        {
            logger.LogWarning("Joueur local non trouvé dans le lobby de ce match — vérifier plateforme/ID dans la page Réglages");
        }
    }

    private void Reset()
    {
        _currentMatchGuid = null;
        _lastUpdate = null;
        _firstTimeSeconds = null;
        _startedAt = default;
        _rawBuffer.Clear();
        _localPlayerReported = false;
    }
}
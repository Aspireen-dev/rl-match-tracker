using System.Text;
using System.Threading.Channels;
using Api.Ingestion.Dtos;

namespace Api.Ingestion;

// Singleton : garde l'état du match en cours (guid, date de début, dernier UpdateState vu)
// et pousse un CompletedMatch dans le channel quand le match se termine.
public sealed class MatchAggregator(ILogger<MatchAggregator> logger)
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

        CompletedMatch completedMatch = CompletedMatch.FromSnapshot(_currentMatchGuid, _startedAt, _firstTimeSeconds, _lastUpdate, winnerTeamNum, _rawBuffer.ToString());
        _completedMatches.Writer.TryWrite(completedMatch);
        
        logger.LogInformation("Match {MatchGuid} terminé: {BlueScore}-{OrangeScore}, {PlayerCount} joueurs, winner={WinnerTeamNum}",
            completedMatch.MatchGuid, completedMatch.BlueScore, completedMatch.OrangeScore, completedMatch.Players.Count, completedMatch.WinnerTeamNum);

        Reset();
    }

    private void Reset()
    {
        _currentMatchGuid = null;
        _lastUpdate = null;
        _firstTimeSeconds = null;
        _startedAt = default;
        _rawBuffer.Clear();
    }
}
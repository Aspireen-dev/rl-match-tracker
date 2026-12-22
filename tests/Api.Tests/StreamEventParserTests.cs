using System.Text.Json;

using Api.Ingestion;
using Api.Ingestion.Dtos;

using Microsoft.Extensions.Logging.Abstractions;

namespace Api.Tests;

// Tests du parseur de flux sur la fixture anonymisée (vraie capture casual 2v2, 839 lignes).
// Contrat testé : "ne lève jamais d'exception, le flux continue" + dispatch typé par événement.
public sealed class StreamEventParserTests
{
    private readonly StreamEventParser _parser = new(NullLogger<StreamEventParser>.Instance);

    private static List<StreamEnvelope> LoadFixture()
    {
        string path = Path.Combine(AppContext.BaseDirectory, "Fixtures", "match-casual-2v2.anonymized.jsonl");
        return File.ReadLines(path)
            .Where(line => !string.IsNullOrWhiteSpace(line))
            .Select(line => JsonSerializer.Deserialize<StreamEnvelope>(line)!)
            .ToList();
    }

    [Fact]
    public void ReplayFixture_AllLinesParseWithoutException()
    {
        List<StreamEnvelope> envelopes = LoadFixture();

        Assert.Equal(839, envelopes.Count);
        List<ParsedStreamEvent?> parsed = envelopes.Select(e => _parser.Parse(e)).ToList();

        Assert.All(parsed, p => Assert.NotNull(p));           // aucune enveloppe null
        Assert.All(parsed, p => Assert.False(string.IsNullOrEmpty(p!.Event)));
    }

    [Fact]
    public void ReplayFixture_UpdateStatePayloadIsTyped()
    {
        ParsedStreamEvent update = LoadFixture()
            .Select(e => _parser.Parse(e))
            .First(p => p!.Event == StreamEvents.UpdateState && p.Payload is not null)!;

        UpdateStateDto dto = Assert.IsType<UpdateStateDto>(update.Payload);
        Assert.Equal("00000000000000000000000000000002", dto.MatchGuid);
        Assert.Equal(2, dto.Game.PlaylistId);   // casual 2v2 (voir JOURNAL 2026-11-25)
        Assert.NotNull(dto.Game.Arena);
        Assert.NotNull(dto.Players);
    }

    [Fact]
    public void ReplayFixture_MatchLifecycleEventsArePresent()
    {
        List<ParsedStreamEvent?> parsed = LoadFixture().Select(e => _parser.Parse(e)).ToList();

        ParsedStreamEvent created = Assert.Single(parsed, p => p!.Event == StreamEvents.MatchCreated)!;
        MatchEventDto createdDto = Assert.IsType<MatchEventDto>(created.Payload);
        Assert.False(string.IsNullOrEmpty(createdDto.MatchGuid));

        Assert.Contains(parsed, p => p!.Event == StreamEvents.MatchEnded);
    }

    [Fact]
    public void NullEnvelope_ReturnsNull()
    {
        Assert.Null(_parser.Parse(null));
    }

    [Fact]
    public void EmptyData_PayloadNullButEventKept()
    {
        ParsedStreamEvent? parsed = _parser.Parse(new StreamEnvelope { Event = StreamEvents.UpdateState, Data = "" });

        Assert.NotNull(parsed);
        Assert.Equal(StreamEvents.UpdateState, parsed!.Event);
        Assert.Null(parsed.Payload);
    }

    [Fact]
    public void InvalidJsonData_PayloadNull_NoException()
    {
        ParsedStreamEvent? parsed = _parser.Parse(new StreamEnvelope { Event = StreamEvents.GoalScored, Data = "{pas du json" });

        Assert.NotNull(parsed);
        Assert.Null(parsed.Payload);
    }

    [Fact]
    public void UnknownEvent_PayloadNullButEventKept()
    {
        ParsedStreamEvent? parsed = _parser.Parse(new StreamEnvelope { Event = "BallHit", Data = "{}" });

        Assert.NotNull(parsed);
        Assert.Equal("BallHit", parsed!.Event);
        Assert.Null(parsed.Payload);
    }
}

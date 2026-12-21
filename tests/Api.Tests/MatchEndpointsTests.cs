using System.Net;
using System.Net.Http.Json;

namespace Api.Tests;

// IClassFixture : une factory (donc une base temp) par classe de test, seedée une fois via IAsyncLifetime.
public sealed class MatchEndpointsTests : IClassFixture<CustomWebApplicationFactory>, IAsyncLifetime
{
    private readonly HttpClient _client;
    private readonly CustomWebApplicationFactory _factory;

    public MatchEndpointsTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    public async Task InitializeAsync() => await _factory.EnsureSeededAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task Health_ReturnsOk()
    {
        HttpResponseMessage response = await _client.GetAsync(Routes.Health);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<HealthDto>();
        Assert.Equal("ok", body!.Status);
        Assert.False(body.GameConnected); // pas de jeu connecté en test
    }

    [Fact]
    public async Task Matches_MineDefaultsToTrue_ReturnsOnlyLocalPlayerMatches()
    {
        var page = await _client.GetFromJsonAsync<PagedResultDto>(Routes.Matches);

        Assert.Single(page!.Items);
        Assert.Equal(TestSeed.MatchWithLocalGuid, page.Items[0].MatchGuid);
        Assert.Equal(1, page.TotalCount);
    }

    [Fact]
    public async Task Matches_MineFalse_ReturnsAllMatches()
    {
        var page = await _client.GetFromJsonAsync<PagedResultDto>(Routes.Matches + "?mine=false");

        Assert.Equal(TestSeed.TotalMatchCount, page!.TotalCount);
    }

    [Fact]
    public async Task Matches_PlaylistIdFilter()
    {
        var page = await _client.GetFromJsonAsync<PagedResultDto>(Routes.Matches + $"?mine=false&playlistId={TestSeed.PlaylistRanked3v3}");

        Assert.Single(page!.Items);
        Assert.Equal(TestSeed.MatchWithoutLocalGuid, page.Items[0].MatchGuid);
    }

    [Fact]
    public async Task Match_ById_ReturnsPlayers()
    {
        // Seed déterministe : base neuve → le premier match inséré a l'id 1.
        var detail = await _client.GetFromJsonAsync<MatchDetailDto>(Routes.MatchById.Replace("{id}", "1"));

        Assert.NotNull(detail);
        Assert.Equal(TestSeed.MatchWithLocalPlayerCount, detail!.Players.Count);
    }

    [Fact]
    public async Task Match_UnknownId_Returns404()
    {
        HttpResponseMessage response = await _client.GetAsync(Routes.MatchById.Replace("{id}", "99999"));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    // DTOs de test : contrat JSON camelCase attendu côté front (miroir de types.ts)
    private sealed record HealthDto(string Status, bool GameConnected);
    private sealed record PagedResultDto(List<MatchListItemDto> Items, int Page, int PageSize, int TotalCount, int TotalPages);
    private sealed record MatchListItemDto(int Id, string? MatchGuid, DateTime PlayedAt, string? Arena, int? PlaylistId,
        int? DurationSeconds, bool IsOvertime, int? WinnerTeamNum, int BlueScore, int OrangeScore);
    private sealed record MatchDetailDto(int Id, List<PlayerDto> Players);
    private sealed record PlayerDto(string DisplayName, string Platform, string PlatformId, int TeamNum,
        int Score, int Goals, int Assists, int Saves, int Shots, int Demos);
}

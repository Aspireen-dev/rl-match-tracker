using System.Net.Http.Json;

namespace Api.Tests;

public sealed class StatsEndpointsTests : IClassFixture<CustomWebApplicationFactory>, IAsyncLifetime
{
    private readonly HttpClient _client;
    private readonly CustomWebApplicationFactory _factory;

    public StatsEndpointsTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    public async Task InitializeAsync() => await _factory.EnsureSeededAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task Overview_ReturnsLocalPlayerStats()
    {
        var stats = await _client.GetFromJsonAsync<StatsOverviewDto>(Routes.StatsOverview);

        // Seed : le joueur local n'est que dans m1 (victoire 3-2, 2 buts / 1 passe / 3 arrêts)
        Assert.Equal(1, stats!.MatchCount);
        Assert.Equal(1, stats.WinCount);
        Assert.Equal(0, stats.LossCount);
        Assert.Equal(1.0, stats.WinRate);
        Assert.Equal(2, stats.AvgGoals);
        Assert.Equal(1, stats.AvgAssists);
        Assert.Equal(3, stats.AvgSaves);

        ModeStatsDto mode = Assert.Single(stats.ByMode, m => m.PlaylistId == TestSeed.PlaylistTournament);
        Assert.Equal(1, mode.WinCount);
        Assert.Equal(1.0, mode.WinRate);
    }

    [Fact]
    public async Task Daily_ReturnsOneRowForLocalPlayer()
    {
        var daily = await _client.GetFromJsonAsync<List<DailyStatsDto>>(Routes.StatsDaily + "?days=30");

        DailyStatsDto row = Assert.Single(daily!);
        Assert.Equal("2026-12-09", row.Date);
        Assert.Equal(1, row.MatchCount);
        Assert.Equal(1, row.WinCount);
        Assert.Equal(2, row.AvgGoals);
    }

    private sealed record StatsOverviewDto(int MatchCount, int WinCount, int LossCount, double? WinRate,
        double AvgGoals, double AvgAssists, double AvgSaves, List<ModeStatsDto> ByMode);
    private sealed record ModeStatsDto(int? PlaylistId, int MatchCount, int WinCount, int LossCount, double? WinRate);
    private sealed record DailyStatsDto(string Date, int MatchCount, int WinCount, int LossCount,
        double AvgGoals, double AvgAssists, double AvgSaves);
}

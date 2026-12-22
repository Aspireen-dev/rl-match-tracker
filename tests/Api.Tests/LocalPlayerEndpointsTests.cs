using System.Net.Http.Json;

namespace Api.Tests;

// Base seedée → le joueur local factice est dans m1 → identified = true.
public sealed class LocalPlayerIdentifiedTests : IClassFixture<CustomWebApplicationFactory>, IAsyncLifetime
{
    private readonly HttpClient _client;
    private readonly CustomWebApplicationFactory _factory;

    public LocalPlayerIdentifiedTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    public async Task InitializeAsync() => await _factory.EnsureSeededAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task Identified_True_WhenLocalPlayerInRecordedMatch()
    {
        var result = await _client.GetFromJsonAsync<IdentifiedDto>(Routes.LocalPlayerIdentified);

        Assert.True(result!.Identified);
    }

    private sealed record IdentifiedDto(bool? Identified);
}

// Base migrée mais jamais seedée → aucun match → identified = null.
public sealed class LocalPlayerIdentifiedNoMatchTests : IClassFixture<CustomWebApplicationFactory>, IAsyncLifetime
{
    private readonly HttpClient _client;
    private readonly CustomWebApplicationFactory _factory;

    public LocalPlayerIdentifiedNoMatchTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    public async Task InitializeAsync() => await _factory.EnsureMigratedAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task Identified_Null_WhenNoMatchInDatabase()
    {
        var result = await _client.GetFromJsonAsync<IdentifiedDto>(Routes.LocalPlayerIdentified);

        Assert.Null(result!.Identified);
    }

    private sealed record IdentifiedDto(bool? Identified);
}

using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Api.Tests;

public sealed class SettingsEndpointsTests : IClassFixture<CustomWebApplicationFactory>, IAsyncLifetime
{
    private readonly HttpClient _client;
    private readonly CustomWebApplicationFactory _factory;

    public SettingsEndpointsTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    public Task InitializeAsync() => Task.CompletedTask; // pas besoin de seed pour les settings

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task Get_ReturnsConfiguredLocalPlayer()
    {
        var settings = await _client.GetFromJsonAsync<SettingsDto>(Routes.Settings);

        Assert.Equal(TestSeed.LocalPlatform, settings!.Platform);
        Assert.Equal(TestSeed.LocalAccountId, settings.AccountId);
        Assert.True(settings.Configured);
    }

    [Fact]
    public async Task Put_InvalidPlatform_Returns400()
    {
        var response = await _client.PutAsJsonAsync(Routes.Settings, new { platform = "PlayStation", accountId = "123" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Put_Valid_WritesAppsettingsLocalJson_InTempContentRoot()
    {
        const string newAccountId = "76561190000000099"; // factice, format SteamID64 valide
        var response = await _client.PutAsJsonAsync(Routes.Settings, new { platform = "Steam", accountId = newAccountId });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var saved = await response.Content.ReadFromJsonAsync<SavedDto>();
        Assert.True(saved!.Saved);

        // Le fichier est écrit dans le content root TEMP du test, jamais dans le repo
        string path = Path.Combine(_factory.ContentRootPath, "appsettings.Local.json");
        Assert.True(File.Exists(path));
        using JsonDocument doc = JsonDocument.Parse(await File.ReadAllTextAsync(path));
        Assert.Equal(newAccountId, doc.RootElement.GetProperty("LocalPlayer").GetProperty("AccountId").GetString());
    }

    private sealed record SettingsDto(string Platform, string AccountId, bool Configured);
    private sealed record SavedDto(bool Saved);
}

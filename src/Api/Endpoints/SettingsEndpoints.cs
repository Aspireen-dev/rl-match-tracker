using System.Text.Json;
using System.Text.Json.Nodes;
using Api.Domain;
using Api.Ingestion;
using Microsoft.Extensions.Options;

namespace Api.Endpoints;

public sealed record LocalPlayerSettingsDto(string Platform, string AccountId, bool Configured);
public sealed record UpdateLocalPlayerSettingsDto(string Platform, string AccountId);

public static class SettingsEndpoints
{
    public static void MapSettingsEndpoints(this WebApplication app)
    {
        app.MapGet("/api/settings", GetSettings);
        app.MapPut("/api/settings", UpdateSettings);
    }

    private static IResult GetSettings(IOptionsMonitor<LocalPlayerOptions> options)
    {
        LocalPlayerOptions current = options.CurrentValue;
        return TypedResults.Ok(new LocalPlayerSettingsDto(
            current.Platform, current.AccountId, current.ConfiguredPrimaryId is not null));
    }

    private static async Task<IResult> UpdateSettings(UpdateLocalPlayerSettingsDto body, IWebHostEnvironment env, IConfiguration configuration)
    {
        // Whitelist des plateformes connues du flux (voir tests/stream_ids.py) : évite une
        // config invalide silencieuse (le PrimaryId ne matcherait jamais dans le lobby).
        if (!Platforms.LocalPlayerPlatforms.Contains(body.Platform)
            || string.IsNullOrWhiteSpace(body.AccountId))
        {
            return TypedResults.BadRequest(new { Error = $"Platform doit être l'une de : {string.Join(", ", Platforms.LocalPlayerPlatforms)} ; AccountId requis" });
        }

        string path = Path.Combine(env.ContentRootPath, "appsettings.Local.json");

        try
        {
            JsonObject root = File.Exists(path)
                ? (JsonNode.Parse(await File.ReadAllTextAsync(path)) as JsonObject) ?? new JsonObject()
                : new JsonObject();

            if (root["LocalPlayer"] is not JsonObject section)
            {
                section = new JsonObject();
                root["LocalPlayer"] = section;
            }
            section["Platform"] = body.Platform;
            section["AccountId"] = body.AccountId;

            await File.WriteAllTextAsync(path, root.ToJsonString(new JsonSerializerOptions { WriteIndented = true }));
            
            ((IConfigurationRoot)configuration).Reload();  // recharge synchrone de tous les providers → IOptionsMonitor à jour immédiatement

            return TypedResults.Ok(new { Saved = true });
        }
        catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException)
        {
            return TypedResults.Problem($"Écriture de appsettings.Local.json impossible : {ex.Message}", statusCode: 500);
        }
    }
}
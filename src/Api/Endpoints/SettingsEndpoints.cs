using System.Text.Json;
using System.Text.Json.Nodes;
using Api.Ingestion;
using Microsoft.Extensions.Options;

namespace Api.Endpoints;

public sealed record LocalPlayerSettingsDto(string Platform, string AccountId, bool Configured);
public sealed record UpdateLocalPlayerSettingsDto(string Platform, string AccountId);

public static class SettingsEndpoints
{
    // PC uniquement : le joueur local tourne sur Steam ou Epic. Les autres plateformes du
    // flux (PS4/PS5/Xbox/Switch, cross-play) sont gérées comme adversaires dans tests/stream_ids.py.
    private static readonly string[] AllowedPlatforms = ["Steam", "Epic"];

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

    private static async Task<IResult> UpdateSettings(UpdateLocalPlayerSettingsDto body, IWebHostEnvironment env)
    {
        // Whitelist des plateformes connues du flux (voir tests/stream_ids.py) : évite une
        // config invalide silencieuse (le PrimaryId ne matcherait jamais dans le lobby).
        if (!AllowedPlatforms.Contains(body.Platform)
            || string.IsNullOrWhiteSpace(body.AccountId))
        {
            return TypedResults.BadRequest(new { Error = $"Platform doit être l'une de : {string.Join(", ", AllowedPlatforms)} ; AccountId requis" });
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
            
            return TypedResults.Ok(new { Saved = true });
        }
        catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException)
        {
            return TypedResults.Problem($"Écriture de appsettings.Local.json impossible : {ex.Message}", statusCode: 500);
        }
    }
}
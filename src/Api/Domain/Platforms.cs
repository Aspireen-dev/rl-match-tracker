namespace Api.Domain;

// Plateformes du flux Stats API. Le joueur local tourne sur PC : Steam ou Epic uniquement.
// Les autres (PS4/PS5/Xbox/Switch) ne sont que des adversaires en cross-play — leurs
// formats d'uid sont gérés dans tests/stream_ids.py.

public static class Platforms
{
    public const string Steam = "Steam";
    public const string Epic = "Epic";

    // Plateformes acceptées pour le joueur local (page Réglages / PUT /api/settings).
    public static readonly string[] LocalPlayerPlatforms = [Steam, Epic];
}

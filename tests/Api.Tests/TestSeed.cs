using Api.Domain;

namespace Api.Tests;

// Données du seed = source de vérité unique : utilisées par la factory (insertion)
// ET par les assertions des tests. IDs factices au format SteamID64 valide — jamais de vrais ID.
public static class TestSeed
{
    public const string LocalPlatform = Platforms.Steam;
    public const string LocalAccountId = "76561190000000001";
    public const string OtherAccountId = "76561190000000002";

    public const string MatchWithLocalGuid = "TEST-GUID-1";     // m1 : contient le joueur local, 2 joueurs au total
    public const string MatchWithoutLocalGuid = "TEST-GUID-2";  // m2 : sans le joueur local
    public const int TotalMatchCount = 2;
    public const int MatchWithLocalPlayerCount = 2;
    public const int PlaylistTournament = 34;  // m1
    public const int PlaylistRanked3v3 = 13;   // m2

    public static SeedData Build()
    {
        Player local = new() { Platform = LocalPlatform, PlatformId = LocalAccountId, DisplayName = "LocalHero" };
        Player other = new() { Platform = Platforms.Steam, PlatformId = OtherAccountId, DisplayName = "OtherPlayer" };

        Match m1 = new()
        {
            MatchGuid = MatchWithLocalGuid,
            PlayedAt = new DateTime(2026, 12, 9, 20, 0, 0, DateTimeKind.Utc),
            Arena = "NeoTokyo_Arcade_P",
            PlaylistId = PlaylistTournament,
            DurationSeconds = 300,
            IsOvertime = false,
            WinnerTeamNum = 0,
            BlueScore = 3,
            OrangeScore = 2,
        };
        Match m2 = new()
        {
            MatchGuid = MatchWithoutLocalGuid,
            PlayedAt = new DateTime(2026, 12, 10, 21, 0, 0, DateTimeKind.Utc),
            Arena = "ChampionsField_P",
            PlaylistId = PlaylistRanked3v3,
            DurationSeconds = 297,
            IsOvertime = true,
            WinnerTeamNum = 1,
            BlueScore = 1,
            OrangeScore = 4,
        };

        List<MatchPlayer> matchPlayers =
        [
            new MatchPlayer { Match = m1, Player = local, TeamNum = 0, Score = 500, Goals = 2, Assists = 1, Saves = 3, Shots = 4, Demos = 1 },
            new MatchPlayer { Match = m1, Player = other, TeamNum = 1, Score = 300, Goals = 1, Assists = 0, Saves = 1, Shots = 2, Demos = 0 },
            new MatchPlayer { Match = m2, Player = other, TeamNum = 0, Score = 250, Goals = 0, Assists = 2, Saves = 0, Shots = 1, Demos = 2 },
        ];

        return new SeedData([local, other], [m1, m2], matchPlayers);
    }
}

// Entités du seed, prêtes à être insérées (les navigations Match/Player sont renseignées).
public sealed record SeedData(List<Player> Players, List<Match> Matches, List<MatchPlayer> MatchPlayers);

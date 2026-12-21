namespace Api.Tests;

// Contrat d'URL côté tests : si une route change dans l'API, les tests cassent ici explicitement.
public static class Routes
{
    public const string Health = "/api/health";
    public const string Matches = "/api/matches";
    public const string MatchById = "/api/matches/{id}";
    public const string StatsOverview = "/api/stats/overview";
    public const string StatsDaily = "/api/stats/daily";
    public const string Settings = "/api/settings";
    public const string LocalPlayerIdentified = "/api/local-player/identified";
}

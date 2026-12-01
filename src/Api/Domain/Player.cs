namespace Api.Domain;

public sealed class Player
{
    public int Id { get; set; }
    public string Platform { get; set; } = string.Empty;
    public string PlatformId { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;

    // Navigation : tous les matchs auxquels ce joueur a participé, via MatchPlayer.PlayerId
    public List<MatchPlayer> MatchPlayers { get; set; } = [];
}
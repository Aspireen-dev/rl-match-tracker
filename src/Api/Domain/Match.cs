namespace Api.Domain;

public sealed class Match
{
    public int Id { get; set; }
    public string? MatchGuid { get; set; }
    public DateTime PlayedAt { get; set; }
    public string? Arena { get; set; }
    public int? PlaylistId { get; set; }
    public int? DurationSeconds { get; set; }
    public bool IsOvertime { get; set; }
    public int? WinnerTeamNum { get; set; }
    public int BlueScore { get; set; }
    public int OrangeScore { get; set; }
    public string RawPayload { get; set; } = string.Empty;

    // Navigation : les joueurs de ce match, une ligne MatchPlayer par joueur.
    public List<MatchPlayer> MatchPlayers { get; set; } = [];
}
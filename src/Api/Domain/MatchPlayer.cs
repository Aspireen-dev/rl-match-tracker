namespace Api.Domain;

public sealed class MatchPlayer
{
    public int Id { get; set; }
    public int MatchId { get; set; }
    public Match? Match { get; set; }
    public int PlayerId { get; set; }
    public Player? Player { get; set; }
    public int TeamNum { get; set; }
    public int Score { get; set; }
    public int Goals { get; set; }
    public int Assists { get; set; }
    public int Saves { get; set; }
    public int Shots { get; set; }
    public int Demos { get; set; }
}
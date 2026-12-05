namespace Api.Ingestion;

// Un joueur d'un CompletedMatch : Platform/PlatformId viennent du split du PrimaryId
// "Platform|Uid|Splitscreen" (splitscreen != 0 ignoré en V1) ; les stats sont les compteurs
// cumulatifs du dernier UpdateState du match.
public sealed record CompletedMatchPlayer(
    string Platform,
    string PlatformId,
    string DisplayName,
    int TeamNum,
    int Score,
    int Goals,
    int Assists,
    int Saves,
    int Shots,
    int Demos
);
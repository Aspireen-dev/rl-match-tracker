namespace Api.Endpoints;

// DTOs de réponse de l'API REST : projettent les entités Domain, jamais l'inverse.
// Le RawPayload (gzip, plusieurs Mo) n'est JAMAIS exposé par ces DTOs.

public sealed record PagedResult<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount)
{
    public int TotalPages => (int)Math.Ceiling(TotalCount / (double)PageSize);
}

public sealed record MatchListItemDto(
    int Id,
    string? MatchGuid,
    DateTime PlayedAt,
    string? Arena,
    int? PlaylistId,
    int? DurationSeconds,
    bool IsOvertime,
    int? WinnerTeamNum,
    int BlueScore,
    int OrangeScore);

public sealed record MatchPlayerDto(
    string DisplayName,
    string Platform,
    string PlatformId,
    int TeamNum,
    int Score,
    int Goals,
    int Assists,
    int Saves,
    int Shots,
    int Demos);

public sealed record MatchDetailDto(
    int Id,
    string? MatchGuid,
    DateTime PlayedAt,
    string? Arena,
    int? PlaylistId,
    int? DurationSeconds,
    bool IsOvertime,
    int? WinnerTeamNum,
    int BlueScore,
    int OrangeScore,
    IReadOnlyList<MatchPlayerDto> Players);

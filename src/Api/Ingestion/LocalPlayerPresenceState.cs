namespace Api.Ingestion;

public sealed class LocalPlayerPresenceState
{
    private volatile bool _identified;
    private volatile bool _hasValue;

    public bool? IdentifiedInLastLobby => _hasValue ? _identified : null;   // null = aucun match joué

    public void Set(bool? identified)
    {
        if (identified is null)
        {
            _hasValue = false;
            return;
        }

        _identified = identified.Value;
        _hasValue = true;
    }
}
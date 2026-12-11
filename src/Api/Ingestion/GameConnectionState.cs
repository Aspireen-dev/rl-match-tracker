namespace Api.Ingestion;

// Singleton : état de la connexion au flux du jeu, exposé via GET /api/health.
// Mis à jour par GameStatsIngestionService à chaque connexion/déconnexion.

public sealed class GameConnectionState
{
    private volatile bool _isConnected;

    public bool IsConnected => _isConnected;

    public void SetConnected(bool connected) => _isConnected = connected;
}

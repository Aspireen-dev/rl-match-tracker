namespace Api.Ingestion;

// Settings du joueur local (ARCHITECTURE.md §2.1) : plateforme + ID de compte configurés une fois,
// l'app en déduit le PrimaryId attendu "Platform|AccountId|0" (splitscreen 0 = titulaire du compte).
public sealed class LocalPlayerOptions
{
    public const string SectionName = "LocalPlayer";

    // Vide par défaut : à choisir via la page Réglages (Rocket League est passé sur Epic,
    // Steam n'est plus la plateforme majoritaire). Le warning "non configuré" attrape ce cas.
    public string Platform { get; set; } = "";

    // Vide par défaut : à remplir par le joueur (ex. SteamID64).
    public string AccountId { get; set; } = "";

    // PrimaryId attendu dans le flux, null si non configuré (Platform ou AccountId vide).
    public string? ConfiguredPrimaryId =>
        string.IsNullOrWhiteSpace(Platform) || string.IsNullOrWhiteSpace(AccountId)
            ? null
            : $"{Platform}|{AccountId}|0";

    public bool TryResolveLocalPlayer(out string? platform, out string? accountId)
    {
        platform = string.IsNullOrWhiteSpace(Platform) ? null : Platform;
        accountId = string.IsNullOrWhiteSpace(AccountId) ? null : AccountId;
        
        return platform is not null
            && accountId is not null;
    }
}
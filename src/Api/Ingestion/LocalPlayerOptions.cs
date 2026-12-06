namespace Api.Ingestion;

// Settings du joueur local (ARCHITECTURE.md §2.1) : plateforme + ID de compte configurés une fois,
// l'app en déduit le PrimaryId attendu "Platform|AccountId|0" (splitscreen 0 = titulaire du compte).
public sealed class LocalPlayerOptions
{
    public const string SectionName = "LocalPlayer";

    // "Steam" par défaut (majorité PC) ; le warning "non trouvé dans le lobby" attrape une mauvaise config.
    public string Platform { get; set; } = "Steam";

    // Vide par défaut : à remplir par le joueur (ex. SteamID64).
    public string AccountId { get; set; } = "";

    // PrimaryId attendu dans le flux, null si non configuré (Platform ou AccountId vide).
    public string? ConfiguredPrimaryId =>
        string.IsNullOrWhiteSpace(Platform) || string.IsNullOrWhiteSpace(AccountId)
            ? null
            : $"{Platform}|{AccountId}|0";
}
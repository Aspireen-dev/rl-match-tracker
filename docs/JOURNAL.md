# Journal de progression

*Une entrée par session de travail. Le "quoi" est coché dans ROADMAP.md, le "comment" est documenté par le code : ce journal garde le pourquoi de la progression — notions acquises, pièges résolus, décisions tranchées.*

## 2026-12-17 — Itération 4, session 3 : page Réglages + endpoint identified

- **Objectif** : fermer l'itération 4 — page Réglages (plateforme + ID) avec sauvegarde via PUT /api/settings.
- **Fait** : back — `GET/PUT /api/settings` (whitelist Steam/Epic, merge dans `appsettings.Local.json` gitignoré, `reloadOnChange` + `IConfigurationRoot.Reload()` synchrone après écriture pour éviter la course avec le refetch front) ; `GET /api/local-player/identified` calculé depuis la base (présent dans au moins un match, `null` = aucun match) en remplacement du `LocalPlayerPresenceState` en mémoire supprimé ; stats passées en `IOptionsMonitor` (bug : `IOptions` figeait la config au démarrage). Front — `SettingsPage` (formulaire, validation du format d'ID Steam/Epic, bouton désactivé si inchangé ou invalide), hooks `useSettings` / `useUpdateSettings` (invalide settings + stats + identified) / `useLocalPlayerIdentified`.
- **Appris** : DI = résolution par clé exacte (`IConfigurationRoot` non enregistré → cast via `IConfiguration`) ; `reloadOnChange` est asynchrone (FileSystemWatcher, dizaines à centaines de ms) → `Reload()` synchrone ; `IOptions` vs `IOptionsMonitor` ; TanStack Query = fetch auto au montage, invalidation pour refetch.
- **Prochaines étapes** : itération 4 terminée (jalon V1) → itération 5 (tests).

## 2026-12-14 — Itération 4, session 2 : page Dashboard (cartes + graphique 30 jours)

- **Objectif** : dashboard V1 — cartes clés depuis `/api/stats/overview` + graphique buts/match sur 30 jours.
- **Fait** : back — `GET /api/stats/daily?days=` (agrégats par jour du joueur local, GroupBy SQL + projection mémoire car `ToString(format)` non traduisible en SQL), extraction des handlers (`GetOverview`/`GetDaily`, `MapGet(path, Methode)` = même binding qu'un lambda), contrat renommé en `*Count` uniforme (`matchCount`/`winCount`/`lossCount`, total global retiré — YAGNI, la base ne contient que nos matchs). Front — `recharts` installé, `StatsDaily`/`useStatsDaily`, `DashboardPage` (cartes + BarChart), route `/dashboard`, `.editorconfig` (2 espaces front / 4 back, VS Code le lit après reload). `scripts/dev.ps1` + alias `rlmt` utilisés pour lancer API(prod, 5039) + front.
- **Vérifié** : builds back+front OK ; endpoints testés en Production (overview : 2 matchs, 1V/1D, winRate 0.5, moyennes 0.5/0.5/3.5 ; daily : 1 barre 2026-12-09). En dev (replay.db), `matchCount` = 0 attendu (replays sans le joueur local) — pour des données de dev réalistes, rejouer une capture contenant son PrimaryId.
- **Pièges résolus** : `is not null` interdit dans une expression tree EF (CS8122) → `!= null` ; erreur 500 daily = `ToString` dans la projection SQL → `ToListAsync()` avant le formatage.
- **Décisions** : nommage — tout compteur se termine par `Count` ; préfixe `total*` réservé au global (PagedResult.totalCount) ; `my*` retiré (la base ne contient que nos matchs).
- **Prochaines étapes** : itération 4, dernier item — page Réglages (plateforme + ID).

## 2026-12-12 — Itération 4, session 1 : socle front + pages Matchs/Détail + indicateur jeu connecté

- **Objectif** : TanStack Query + hooks d'API, pages liste/détail des matchs, indicateur « jeu connecté ».
- **Fait** : `api/types.ts` (DTOs TS miroir des DTOs C# ; `MatchDetail extends MatchListItem`), `api/client.ts` (`apiGet<T>`, throw sur !ok), `api/hooks.ts` (`useMatches`/`useMatch`/`useStatsOverview`/`useHealth`, health poll 5 s via refetchInterval) ; providers dans `main.tsx` (QueryClient retry:1 + staleTime 30 s, BrowserRouter) ; `App.tsx` (nav + Routes + indicateur via /api/health) ; `features/matches/MatchListPage.tsx` (filtre mode, pagination, liens) et `MatchDetailPage.tsx` ; `scripts/dev.ps1` + alias PowerShell `rlmt` (API Production sur 5039 = proxy Vite).
- **Pièges résolus** : `data` possiblement undefined → narrowing `if (!data) return null` ; hook appelé hors composant → « dispatcher is null » (hooks uniquement dans le corps d'un composant) ; 502 du proxy Vite → API lancée sur 5000 au lieu de 5039 (`--urls`).
- **Notions à revoir** : useQuery (queryKey/queryFn/cache), useState + re-render, providers (Context), Routes/Route/Link/useParams, JSX + rendu conditionnel + map/key, narrowing TS (`data: T | undefined`).
- **Prochaines étapes** : dashboard (cartes `useStatsOverview` + graphique), page Réglages.

## 2026-12-11 — Itération 3, session 1 : API REST (matches, stats, health)

- **Objectif** : itération 3 — exposer les matchs persistés en REST (Minimal APIs, DTOs, pagination).
- **Fait** : `Endpoints/MatchEndpoints.cs` (`GET /api/matches` paginé `page`/`pageSize` clampés [1,100] + filtre `playlistId`, `GET /api/matches/{id}` avec les joueurs, 404) ; `Endpoints/StatsEndpoints.cs` (`GET /api/stats/overview` : total matchs, « mes matchs » via le PrimaryId configuré, wins/losses/winRate, moyennes buts/passes/arrêts, breakdown par `PlaylistId`) ; `GameConnectionState` (singleton) mis à jour par `GameStatsIngestionService` à chaque connexion/déconnexion → `GET /api/health` renvoie `{status, gameConnected}`. DTOs dans `Endpoints/` (jamais d'entités exposées, `RawPayload` jamais chargé en liste/détail). `Program.cs` mappe les groupes.
- **Vérifié** (API en Production sur la vraie base, 2 matchs tournoi) : liste paginée + filtres (34 → 2 matchs, 13 → 0), pagination page 2/pageSize 1, détail du match 2 avec 6 joueurs, 404 sur id inconnu, overview cohérent (2 matchs, 1V/1D, winRate 0.5, moyennes 0.5/0.5/3.5 vérifiées à la main), health `gameConnected=true`. Le joueur local est bien résolu en Production via les user-secrets.
- **Pièges résolus** : paramètres query non nullables = 400 s'ils manquent (valeurs par défaut ajoutées, `db` avant les optionnels) ; `IResult` explicite pour le 404+200 du détail ; « collection modified » en modifiant `byMode` pendant un foreach (réécrit en LINQ `Select`).
- **Prochaines étapes** : itération 4 (dashboard V1).

## 2026-12-10 — Itération 2, session 6 : ID joueur local en user-secrets + garde-fou pre-commit

- **Objectif** : ne jamais committer l'ID de compte local (`appsettings.json` est tracké ; un `commit -a` aurait pu embarquer le SteamID).
- **Fait** : `UserSecretsId` ajouté à `Api.csproj` (identifiant de magasin, pas un secret) ; `AddUserSecrets<Program>(optional: true)` hors Development dans `Program.cs` (CreateBuilder le charge déjà en dev) ; `AccountId` remis à `""` dans `appsettings.json` ; secret posé via `dotnet user-secrets set "LocalPlayer:AccountId" ...` (hors repo, cross-plateforme) ; garde-fou ajouté à `.githooks/pre-commit` : bloque tout champ `AccountId/Password/ApiKey/Secret/Token` non vide dans un `appsettings*.json` stagé.
- **Vérifié** : rebuild OK ; API lancée en Production + replay d'un extrait de capture contenant le lobby → log « Joueur local identifié dans le lobby » (la config vient bien des user-secrets, appsettings vide) et base toujours à 2 matchs (extrait sans `MatchEnded` → rien d'écrit) ; hook testé dans les deux sens : exit 0 avec `AccountId` vide, exit 1 avec une valeur bidon.
- **Décision** : user-secrets pendant la phase dev (le SDK dotnet est de toute façon requis pour lancer l'API). Pour la version self-contained (V3), la config passera par la page Réglages (itération 4) écrivant dans un fichier local gitignoré.
- **Prochaines étapes** : itération 3 (API REST).

## 2026-12-09 — Itération 2, session 5 : vérification en base après un vrai tournoi 3v3 (item 4)

- **Objectif** : item 4 — lancer l'API en Production contre le vrai jeu et vérifier ce qui atterrit en base.
- **Fait** : 2 matchs de tournoi (PlaylistId 34) écrits dans `rlmatchtracker.db` : `BB609912…` (Paname_Dusk_P, 3-2, 69 s, overtime) et `390DAB6E…` (UF_Night_P, 1-2, 297 s, overtime). 6 joueurs avec stats finales chacun, RawPayload gzip ~3,6 Mo / 2,3 Mo compressé → 18 682 / 11 522 lignes JSONL décompressées, 100 % parsables, premier événement `MatchCreated`, dernier `MatchEnded`. Joueur local (PrimaryId configuré) identifié dans le lobby (log + présent en base avec ses stats). Nouvelles arènes tournoi notées dans PLAYLISTS.md.
- **Piège observé** : un match du tournoi (`75ED3E04…`) n'a émis que `MatchInitialized`, jamais `MatchCreated` → non persisté par le code actuel (l'agrégateur n'ouvre le match que sur `MatchCreated`). Contournement constaté : lancer l'enregistreur **avant** la scène pré-match. Correctif envisagé (ouvrir aussi sur `MatchInitialized`) mais **non appliqué** pour l'instant — point ouvert à reprendre en itération 3.
- **Prochaines étapes** : itération 2 terminée, tous les items cochés → itération 3 (API REST).

## 2026-12-06 — Itération 2, session 4 : PrimaryId configuré + validation dans le lobby (items 6-7)

- **Objectif** : settings plateforme + ID compte → `PrimaryId` configuré, et validation « le joueur local est-il dans le lobby ? » (ARCHITECTURE.md §2.1).
- **Fait** : `LocalPlayerOptions` (section `LocalPlayer`, `Platform` défaut "Steam", `AccountId` vide par défaut, `ConfiguredPrimaryId` = null si l'un des deux est vide), `Configure<>` dans Program.cs, check dans `MatchAggregator` à chaque `UpdateState` du match jusqu'à détection (flag `_localPlayerReported`), warning une fois par match si jamais trouvé au `MatchEnded`. Jamais de `PrimaryId` loggué au-delà de Debug.
- **Vérifié** : replay fixture en dev avec `AccountId` factice de la fixture → « Joueur local identifié dans le lobby ». Piège résolu : au premier tick `Players` est vide (lobby rempli après MatchCreated) → check à chaque tick, pas seulement au premier.
- **Prochaines étapes** : item 4 (vérifier contre le vrai jeu) ; puis itération 3 (API REST).

## 2026-12-06 — Itération 2, session 3 : RawPayload brut compressé par match (item 5)

- **Objectif** : stocker le flux JSON brut de chaque match (garantie de recalcul, ARCHITECTURE.md) sans exploser le disque.
- **Fait** : `Match.RawPayload` string → `byte[]` (migration `RawPayloadAsCompressedBlob`) ; `MatchAggregator.Handle(parsed, rawJson)` bufferise chaque enveloppe reçue pendant le match ouvert (StringBuilder, JSONL) ; `GameStatsIngestionService` passe l'enveloppe re-sérialisée ; `MatchPersistenceService` compresse en gzip (`GZipStream`, Optimal) avant stockage.
- **Vérifié** : replay vraie capture (41 Mo, 13 346 msg) en dev (base `rlmatchtracker.replay.db`) → match FAD7CC7A écrit avec RawPayload = 1,79 Mo compressé, 12 888 lignes JSONL décompressées toutes parsables (les ~458 messages d'avant MatchCreated exclus, comme voulu). Taux ~23x sur le re-sérialisé .NET (56x sur le brut python).
- **Décisions** : PacketSendRate reste à 30/s (10/s suffirait même en V3 pour score/stats, mais pas de changement de config en cours de route) ; pire cas 40 matchs/jour ≈ 29 Mo/jour compressé, réaliste ~1-3 Go/an ; idée en réserve : purge optionnelle des RawPayload anciens. Channel reste unbounded (risque de gonflement négligeable à 1 match/5 min ; bounded à 100 avec Drop si besoin plus tard).
- **Prochaines étapes** : items 6-7 (settings PrimaryId configuré §2.1 + validation dans le lobby) ; item 4 à refaire contre le vrai jeu.

## 2026-12-05 — Itération 2, session 2 : agrégation du flux + persistance des matchs (item 3)

- **Objectif** : détecter début/fin de match dans le flux et écrire le match complet en base (item 3 itération 2).
- **Fait** : `MatchAggregator` (singleton, state machine MatchCreated/UpdateState/MatchEnded/MatchDestroyed, mapping pur `CompletedMatch.FromSnapshot`), `MatchPersistenceService` (consommateur Channel, scope DI par match via `IServiceScopeFactory`, upsert Player par (Platform, PlatformId), un seul `SaveChangesAsync` en transaction), câblage `Program.cs` + appel dans `GameStatsIngestionService`. Primary constructor uniformisé sur tous les services (paramètres capturés, plus de champ miroir).
- **Vérifié** : replay de la fixture anonymisée (839 msg) puis de la vraie capture (41 Mo, 13 346 msg) → match FAD7CC7A écrit en base : Arena NeoTokyo_Arcade_P, PlaylistId 2, durée 300 s (TimeSeconds 300→0, kickoffs/replays exclus), winner=1, scores 2-3, 4 joueurs avec stats finales. Base locale nettoyée ensuite.
- **Décisions** : durée = premier−dernier `Game.TimeSeconds` (overtime = TimeSeconds négatif, géré automatiquement) ; splitscreen != 0 ignoré en V1 (titulaire du compte = splitscreen 0, aucun changement de schéma) ; MatchGuid dupliqué → skip silencieux ; match interrompu sans MatchEnded → finalisé sans winner ; convention bases : Development → `rlmatchtracker.replay.db` (replays, jetable), Production → `rlmatchtracker.db` (vraies données), tests itération 5 = base isolée ; tous les `*.db` gitignorés.
- **Pièges résolus** : LINQ `keys.Any(...)` non traduisible en SQL → `Contains` (IN) + filtrage paire en mémoire ; `SaveChangesAsync` dans une boucle → sorti (une transaction) ; `Match` créé par joueur → créé une fois, `MatchPlayer` rattaché via la navigation ; migration vide `AddSplitscreenToPlayer` supprimée proprement (`database update` vers la précédente + `migrations remove`) ; CA1873 → guard `IsEnabled` sur le `LogDebug` avec argument.
- **Appris** : `Channel<T>` producteur/consommateur (découple lecture TCP et écriture base) ; `IServiceScopeFactory` pour résoudre un service scoped hors requête HTTP ; relationship fixup (les navigations remplissent les FK au `SaveChanges`) ; `b.ToTable("Players", (string)null)` = paramètre schéma, null en SQLite (cosmétique, régénéré au `migrations remove`).
- **Prochaines étapes** : item 5 (RawPayload JSON brut bufferisé par match) ; items 6-7 (settings PrimaryId configuré §2.1 + validation dans le lobby) ; item 4 à refaire contre le vrai jeu.

## 2026-12-01 — Itération 2, session 1 : modèle EF Core + migration initiale

- **Objectif** : entités Domain + DbContext + base SQLite créée (items 1-2 de l'itération 2).
- **Fait** : `Domain/` (Match, Player, MatchPlayer + propriétés de navigation), `Data/AppDbContext` (3 index uniques en Fluent API), `Program.cs` (`AddDbContext` + `UseSqlite`), `appsettings.json` (ConnectionStrings), migration `InitialCreate` générée et appliquée → `rlmatchtracker.db` (gitignoré). Build clean, `dotnet ef migrations list` OK.
- **Décisions** : persistance **online only** — seuls les matchs avec `MatchGuid` sont écrits en base (matchmaking + privés, indistinguables en V1) ; freeplay/training ignorés (vérifié sur captures : test-training/test-menu = 0 `MatchGuid`, matchs online = toujours présent). `WinnerTeamNum` renseigné même en forfeit (vérifié Rumble 4-0) ; `null` = match interrompu sans `MatchEnded`. Score final en deux champs `BlueScore`/`OrangeScore` repérés par `TeamNum` (0=Blue, 1=Orange ; le nom d'équipe peut être custom ; pas d'index SQL sur les scores). Nom de jonction `MatchPlayer` conservé (pattern standard, déjà fixé dans ARCHITECTURE.md §2). `MatchGuid` nullable + index unique dans le schéma (défensif).
- **Appris** : conventions EF Core (`Id` = PK auto-incrémentée, `DbSet<T>` = table), Fluent API dans `OnModelCreating` (Domain ne référence pas EF), index unique = contrainte UNIQUE implémentée par un index dans le SGBD, migrations = code C# versionné (`migrations add` génère, `database update` applique), `AddDbContext` = enregistrement Scoped (une instance par requête HTTP) + choix du provider via `UseSqlite` (seul endroit à changer pour PostgreSQL en V2, avec le package Npgsql).
- **Prochaines étapes** : logique d'agrégation (détecter début/fin de match dans le flux, bufferiser le raw payload, écrire le match complet en base) ; puis settings `PrimaryId` configuré (§2.1).

## 2026-11-28 — Mise à jour documentaire post-audit sécurité

- **Fait** : resynchronisation des `.md` avec l'état réel du dépôt après l'audit :
- `ROADMAP.md` (itération 1) : `captures/*.jsonl` gitignorés mais `captures/*.py` versionnés ; item anonymisation complété avec `stream_ids.py` + scanner + hook ; itération 6 (CI) : le scan privacy des fixtures y est prévu (déjà actif en pre-commit local).
- `ARCHITECTURE.md` : §2.1 pointe vers `tests/stream_ids.py` (`PLATFORM_SPECS`) pour les formats d'uid par plateforme ; nouvelle §2.2 « Personal data & privacy » (règles : rien de personnel ne quitte la machine, logs sans PII au-delà de Debug, parsing défensif du flux local).
- `CONTRIBUTING.md` : « Fixture privacy » précise la détection par patterns par plateforme.
- `README.md` : section « Contribuer (setup local) » avec l'activation du hook (`git config core.hooksPath .githooks`).
- `STACK.md` : entrée « Python — outils de capture et de fixtures ».
- **Décision** : les entrées d'avant le 2026-11-28 restent inchangées (historique des sessions).

## 2026-11-28 — Mini-audit sécurité avant itération 2 : 5 points traités

- **Objectif** : auditer la sécurité du code et des données avant de passer à l'itération 2 (modèle EF Core + persistance), et traiter chaque point trouvé.
- **Constat initial** : aucun secret dans le code ni dans l'historique git ; les captures brutes (vrais noms + IDs Steam/Epic de joueurs tiers) sont bien gitignorées et jamais commitées ; la fixture commitée est propre (vérifié au scanner). Côté surface HTTP : un seul endpoint `GET /api/health`, Kestrel en localhost uniquement, aucune donnée entrante — rien à corriger pour un outil 100 % local.
- **Point 1 — PII dans les logs (corrigé)** : `StreamEventParser` logguait noms de joueurs et `PrimaryId` en `Information`. Règle appliquée : noms/IDs UNIQUEMENT en `LogDebug` (actif en Development seulement) ; `PrimaryId` plus jamais loggué ; le nom d'équipe n'est plus loggué (un nom d'équipe PEUT être le pseudo d'un joueur) ; le preview de JSON invalide tronqué de 200 à 80 caractères. **Vérifié** : replay de la fixture en Production → 0 nom/ID dans les logs, tout en ayant bien consommé le flux.
- **Point 2 — scripts de capture gitignorés (corrigé)** : `captures/` ignorait tout le dossier, y compris les outils (`capture_stream.py`, etc.) cités dans ce journal. `.gitignore` passé à `captures/*` + `!captures/*.py` : les scripts sont commités, les `*.jsonl` bruts non.
- **Point 3 — anonymiseur par liste de champs (corrigé)** : `tests/anonymize_fixture.py` détecte maintenant aussi PAR PATTERN (toute string en `Platform|uid|Splitscreen` ou GUID 32 hex, quel que soit le champ) + noms de champs insensibles à la casse. **Nouveau** : `tests/check_fixtures_privacy.py`, scanner qui bloque toute fixture contenant un vrai nom/UID/GUID, lancé à chaque commit via le hook `.githooks/pre-commit` (`git config core.hooksPath .githooks`). **Vérifié** : scanner OK sur la fixture commitée et sur une ré-anonymisation, FUITE (rc=1) sur les 7 captures brutes.
- **Point 4 — confiance au flux local (garde-fou ajouté)** : n'importe quel process local peut usurper le jeu sur 127.0.0.1:49123. Ajout d'un plafond de payload (1 M caractères) dans `ParseData<T>` : au-delà, warning + ignore, le flux continue. **Vérifié** : replay d'un payload de 1,5 M chars → `Oversized event payload ignored: 1500053 chars (max 1000000)`.
- **Refactor lisibilité** : les regex d'identifiants (PrimaryId `Platform|Uid|Splitscreen`, MatchGuid 32 hex) étaient dupliquées et monolithiques dans les deux scripts Python → extraites dans `tests/stream_ids.py` sous forme de fragments nommés + prédicats (`is_primary_id`, `is_guid`, `is_hex_uid`, `is_fake_primary_id`, `is_fake_guid`). **Vérifié** : équivalence exacte avec les anciennes regex sur un banc de cas réels ; sortie de l'anonymiseur **octet par octet identique** avant/après (cmp) ; scanner toujours OK sur fixture / FUITE sur brut. Pièges évités : un uid Steam (17 chiffres) est aussi un hex valide → `is_hex_uid` exige au moins une lettre a-f ; `"PS4".isalpha()` est False (chiffre dans le nom) → test `isalnum()`.
- **Précision par plateforme** (demande review) : au lieu d'un seuil flou `\d{15,}`, `tests/stream_ids.py` déclare maintenant `PLATFORM_SPECS` — une spec PAR plateforme observée dans les captures (Steam `^7656119\d{10}$` = 17 chiffres préfixe 7656119, Epic 32 hex, PS4 18-19 chiffres, XboxOne 16 chiffres, Unknown `0`) avec pour chacune la regex de l'uid réel ET la fabrique de faux uid qui garde la même forme (Steam → préfixe 76561190000000 impossible pour un vrai ; Epic → compteur en 32 hex ; PS4/Xbox → compteur complété de zéros). Plateforme inconnue (Switch…) → règle générique hex≥16 ou numérique≥15. Le scanner reconnaît les factices par plateforme (zéros de tête ou préfixe Steam). **Vérifié** : vrais IDs de chaque plateforme reconnus, longueurs fausses rejetées (Steam à 12/18 chiffres → False), toutes les captures brutes → FUITE (rc=1), toutes les sorties anonymisées → OK, fixture régénérée (`Unknown|0|0` au lieu de `Unknown|7656119…`, seul diff) et re-scannée OK.
- **Point 5 — `AllowedHosts: "*"`, pas de CORS/auth (inchangé, assumé)** : acceptable tant que tout reste en localhost (documenté dans CONTRIBUTING : « No authentication (local app) »). À revisiter si l'API est un jour exposée au-delà de la machine ou si un endpoint accepte des données.
- **Décision** : itération 2 (persistance EF Core) peut démarrer sur une base assainie. Rappel : les futures BDD locales (`*.db`, `*.sqlite`) sont déjà gitignorées.

## 2026-11-26 — Itération 1, session 5 : script d'anonymisation des fixtures (itération 1 terminée)

- **Objectif** : anonymiser les captures brutes en fixtures commitables (dernier item itération 1).
- **Fait** : `tests/anonymize_fixture.py` — capture JSONL brute → fixture anonymisée dans `tests/Api.Tests/Fixtures/`. Noms → `Player_XX` (mapping cohérent dans tout le fichier), `PrimaryId` → `Platform|uid factice|Splitscreen` (format préservé : numérique Steam-like, hex 32 pour Epic), `MatchGuid` → GUID factice 32 hex. Le reste (scores, stats, Arena, PlaylistId, Loadout) est conservé ; noms d'équipe génériques Blue/Orange gardés.
- **Vérifié** : fixture `match-casual-2v2.anonymized.jsonl` (13 346 msg) — 0 nom/UID réel restant, formats OK, et le parser C# la lit sans erreur (replay + API : 0 warning).
- **Décision** : ce script est le seul chemin capture brute → fixture commitée (chemin réel noté dans CONTRIBUTING.md).
- **🚀 Itération 1 terminée** : prochaine = itération 2 (modèle EF Core + persistance des matchs).

## 2026-11-26 — Itération 1, session 4 : corrélation PlaylistId sur 4 matchs réels

- **Objectif** : vérifier la fiabilité du champ playlist/mode (risque ARCHITECTURE.md).
- **Fait** : 4 nouvelles captures (sonde `capture_stream.py`, jeu allumé) : ranked 3v3 (11 915 msg), Hoops (13 063 msg), ranked 2v2 (12 479 msg), Rumble (5 867 msg, forfeit 4-0 capturé quand même). Extraction via `captures/extract_playlist.py`.
- **Résultat** : `PlaylistId` constant sur tout un match et distinct par mode — casual 2v2=2, ranked 2v2=11, ranked 3v3=13, Hoops=27 (Arena HoopsStadium_P), Rumble=28 (Arena Labs_DoubleGoal_V2_P). Deux extra modes testés → chacun son propre ID. → ranked vs casual DISTINGUABLE par PlaylistId ; le plan B « playlist shape » n'est pas nécessaire. Psyonix ne publie pas la table officielle des IDs : le mapping observé est à compléter au fil des matchs.
- **Décision** : risque playlist/mode d'ARCHITECTURE.md marqué résolu ; on s'appuie sur `Game.PlaylistId` (+ `Game.Arena` pour les extra modes). Table de correspondance compilée dans `docs/PLAYLISTS.md` (nos captures + table communautaire publique ; LTM = IDs rotatifs → fallback Arena / "Playlist #ID"). Le mapping C# (affichage) sera créé à l'itération 3 (YAGNI) ; le PlaylistId brut est toujours stocké.
- **Reste itération 1** : script d'anonymisation des fixtures. Puis itération 2 (persistance).

## 2026-11-25 — Itération 1, session 3 : DTOs typés + parseur, validés par replay de capture

- **Objectif** : désérialiser le flux en DTOs typés (UpdateState + événements), avec tolérance aux champs inconnus.
- **Fait** : 13 DTOs dans `src/Api/Ingestion/Dtos/` raccordés à la doc officielle (champs CONDITIONAL/SPECTATOR → nullable ; `Assister` ajouté sur GoalScored) et aux captures réelles. `StreamEventParser` (frontière du schéma externe) : enveloppe `StreamEnvelope` puis double désérialisation de `Data` (string JSON échappée — divergence doc/wire notée dans ARCHITECTURE), dispatch par constantes `StreamEvents`, résultat `ParsedStreamEvent` (record). Tolérance centralisée dans `ParseData<T>` : guard null/vide + catch JsonException → warning tronqué + null, le flux continue. Service réduit au transport (connexion, boucle, backoff) ; parser enregistré en singleton (DI). Filtre log `Api.Ingestion: Debug` en Development.
- **Vérifié sans le jeu** : `captures/replay_capture.py` rejoue `match-casual-2v2.jsonl` sur TCP 49123 (faux jeu) → 13 346 messages parsés, 0 warning, 0 JSON invalide ; logs lisibles (UpdateState #300 avec PlaylistId=2, Arena, score ; buts avec buteur).
- **Refactor** : parsing extrait du service vers `StreamEventParser` (testable avec les fixtures à l'itération 5) ; re-vérifié par replay, logs identiques.
- **Appris** : record positionnel (égalité par valeur, utile pour les tests) ; `where T : class` autorise le `return null` des méthodes génériques ; System.Text.Json ignore les champs JSON inconnus par défaut ; un warning CS8604 n'est pas du bruit (ArgumentNullException hors du catch → guard clause) ; `dotnet run --no-launch-profile` = environnement Production (appsettings.Development.json non chargé).
- **Prochaines étapes** : corréler `PlaylistId` sur casual 3v3 + extra mode (risque ARCHITECTURE.md) ; script d'anonymisation des fixtures ; puis itération 2 (persistance).

## 2026-11-23 — Itération 1, session 2 : captures réelles du flux Stats API

- **Objectif** : capturer des échantillons JSON réels du flux et les stocker comme base des futurs tests (captures brutes dans `captures/`, gitignoré).
- **Fait** : sonde one-off Python (`captures/capture_stream.py`) qui découpe le flux concaténé (objets JSON sans séparateur) via `raw_decode` en JSONL, et `captures/inspect_stream.py` pour l'inventaire. 3 captures : menu (572 msg/30 s), entraînement solo (353 msg), match casual 2v2 complet (13 346 msg, 41 Mo, MatchGuid FAD7CC7A…, score 3-2 confirmé, 0 ligne illisible).
- **Piège** : flux arrêté (port 49123 ouvert, 0 paquet émis) alors que le ini contenait Port/PacketSendRate. Doc officielle : `PacketSendRate` (défaut 0 = off) active l'API et le ini n'est lu qu'au lancement du jeu → redémarrage obligatoire après modif. `bEnabled=1` ajouté en même temps que le redémarrage (clé UE3 legacy, non documentée par Psyonix) : les deux variables ont changé simultanément, test A/B prévu en prochaine session pour savoir lequel des deux a rétabli le flux.
- **Découverte clé (format)** : enveloppe `{"Event","Data"}`, `Data` = JSON échappé (double désérialisation). `UpdateState.Data = {MatchGuid, Players[], Game}` avec `Game.PlaylistId`, `Game.Arena`, `Game.Teams[].Score` ; `Player.PrimaryId` au format `Platform|Uid|Splitscreen`. Chaque but émet 2 `GoalScored` (un réel, un vide GoalTime=0 pendant le replay) → compter les buts via `StatfeedEvent EventName='Goal'` ou `Teams[].Score`.
- **Décisions** : captures brutes dans `captures/` (CONTRIBUTING) ; aucun filtrage à la capture (brut intégral, rejouable) — la sélection des champs se fera dans les DTOs.
- **Prochaines étapes** : DTOs typés (UpdateState + événements, tolérance champs inconnus) écrits contre ces captures ; corréler `PlaylistId` sur casual 3v3 + extra mode (risque ARCHITECTURE.md) ; script d'anonymisation des fixtures.

## 2026-11-21 — Itération 1, session 1 : client TCP du flux Stats API

- **Objectif** : BackgroundService connecté au socket du jeu (localhost:49123), logs des messages reçus, reconnexion automatique avec backoff.
- **Fait** : `GameStatsOptions` (IOptions bindé depuis appsettings), `GameStatsIngestionService` (BackgroundService + TcpClient + parsing streaming), enregistré dans `Program.cs` (`AddHostedService` + `Configure<>`). Vérifié en match réel : connexion stable, messages reçus et logués (~30/s), backoff 2s→30s quand le jeu est éteint.
- **Appris** : le jeu est le SERVEUR TCP, nous le client ; DI d'ASP.NET Core (injection par constructeur, `ILogger<T>` catégorisé, `IOptions<T>.Value`) ; le logger console vient du bootstrap et se filtre via `Logging:LogLevel` ; `using var`, catch filtrés (`when`), backoff exponentiel.
- **Découverte clé (format du flux)** : objets `{"Event":"...","Data":"<json échappé>"}` concaténés SANS séparateur (~3 Ko × 30/s). `ReadLineAsync` bloquait (pas de newline) ; `DeserializeAsyncEnumerable` en mode array par défaut plantait → bonne API : `DeserializeAsyncEnumerable<T>(stream, topLevelValues: true)` (.NET 9+). `Data` = JSON sérialisé dans une string → double désérialisation à prévoir pour les DTOs.
- **Pièges résolus** : cause racine du « rien ne logue » = le flux est une succession d'objets JSON concaténés SANS séparateur (sonde TCP PowerShell : 0 newline sur des dizaines de Ko) → `ReadLineAsync` bloquait, puis `DeserializeAsyncEnumerable` en mode array par défaut levait une JsonException (il attend `[`, pas `{`) → spam de reconnexions. Fix : `topLevelValues: true` (.NET 9+). Note rétrospective : le process fantôme lancé par l'IDE n'était pas la cause (le jeu broadcast à plusieurs clients) — il dispersait juste les logs ; d'où la règle : lancer l'API depuis un terminal externe, une seule instance.
- **Décisions** : parsing via `topLevelValues: true` (ARCHITECTURE.md) ; types explicites plutôt que `var` (CONTRIBUTING.md).
- **Prochaines étapes** : DTOs typés (UpdateState + événements, tolérance aux champs inconnus) ; capturer des fixtures réelles ; vérifier la fiabilité du champ playlist/mode (risque ARCHITECTURE.md) ; script d'anonymisation des fixtures.

## 2026-11-19 — Fin de l'itération 0 : chaîne de dev complète

- **Objectif** : la page React affiche le statut de l'API via le proxy Vite, bout en bout (`GET /api/health` visible dans la page).
- **Fait** : proxy `/api` → back dans `vite.config.ts` ; `App.tsx` : fetch au montage du composant, contrôle `response.ok` avant désérialisation, contrat typé `HealthStatus`, état d'erreur rendu dans l'UI ; ménage du contenu de démo du template (assets, styles morts, favicon conservé) ; items de l'itération 0 cochés.
- **Appris** : une origine = schéma + hôte + port ; Same-Origin Policy (le JS d'une page ne peut lire que les réponses de sa propre origine) et pourquoi le proxy de dev l'esquive (la page ne parle qu'à Vite, qui relaie — CORS n'entre jamais en jeu) ; `fetch` tient sa promesse même sur 404/500 : `response.ok` détecte les erreurs HTTP, `catch` n'attrape que le réseau et les `throw` ; un `throw` dans un `then` descend la chaîne jusqu'au `catch` unique (`ok` est une valeur dérivée : statut entre 200 et 299).
- **Pièges résolus** : `ECONNREFUSED` côté Vite = proxy fonctionnel mais back éteint (lire une erreur à sa couche) ; 404 du favicon = bruit automatique du navigateur, pas une panne.
- **Décisions** : garde `if (!response.ok)` + code HTTP dans le message d'erreur ; type nommé `HealthStatus` à la frontière front ; en Conventional Commits, le reformatage est `refactor` (pas `chore`).
- **À revoir** : mécanique complète origine/SOP/CORS (intuition acquise, formulation à consolider) ; imports JS/TS et `defineConfig`.

## 2026-11-18 — Squelette du monorepo et premier endpoint

- **Objectif** : itération 0 — `src/Api` (ASP.NET Core minimal) + `src/Web` (Vite + React + TS strict), `GET /api/health` fonctionnel et testé.
- **Fait** : solution .NET 10 (`RLMatchTracker.slnx`, format XML devenu défaut du SDK — la commande `dotnet new sln` n'a pas changé de nom) ; endpoint health testé (200 + `{"status":"ok"}`) ; scaffold front ; synchronisation documentaire (ARCHITECTURE, ROADMAP, STACK, `.gitignore` vérifié).
- **Appris** : `.csproj` SDK-style (sdk `Web`, Nullable, ImplicitUsings) ; Minimal API : `MapGet` relie une route à une fonction, `TypedResults` explicite le statut et sérialise l'objet anonyme en JSON (contrat camelCase du web) ; config en cascade (`appsettings.Development.json`) ; `launchSettings.json` = ports et profils du dev local ; `npm install` = restore du monde JS (`package.json` demande, lock verrouille).
- **Pièges résolus** : scripts npm bloqués par la politique d'exécution PowerShell → `Set-ExecutionPolicy -Scope CurrentUser RemoteSigned` ; `npm audit fix --force` rétrograderait Vite — à refuser.
- **Décisions** : health check en enveloppe JSON `{"status":"ok"}` (prête pour l'extension de l'itération 3) ; format `.slnx` assumé ; audit npm repoussé à l'itération 6.

## 2026-11-17 — Revue documentaire complète avant développement

- **Objectif** : relecture critique de la documentation (README, PRODUCT, ARCHITECTURE, CONTRIBUTING, ROADMAP), rituel de session, et fermeture de tous les points ouverts avant le code.
- **Fait** : revue complète du dossier, débattue point par point et intégrée : README finalisé ; règles d'accompagnement retravaillées (paliers d'aide sans chrono, review par transformations, critère de maîtrise, apprendre à chercher) ; identité du joueur local tranchée ; V2 redécoupée en itérations 5-9 ; PostgreSQL argumenté honnêtement ; date BakkesMod/EAC corrigée et sourcée ; tests et anonymisation des fixtures cadrés.
- **Appris** : vérifier les calendriers de support des outils avant de les figer en doc (.NET 8/9 en fin de support le 10 nov. 2026 → passage à .NET 10 LTS ; Node 26 est la LTS courante). L'API Stats n'émet aucun marqueur de « joueur local » : identification par PrimaryId configuré (Platform|Uid|Splitscreen) + validation au premier match. Un changement de schéma externe (Psyonix) doit s'arrêter à la frontière Ingestion ; seul un changement de champ métier traverse les couches.
- **Notions vues** : LTS vs STS, PrimaryId, provider-agnostic EF Core, fixtures anonymisées, statistiques par « playlist shape » (à vérifier en itération 1) ; feature folders et test « qu'est-ce qui change ensemble ? » ; DTO par frontière (flux vs API), dépendance unidirectionnelle vers le Domain, parseur comme traducteur isolant le cœur du schéma externe ; requêtes LINQ dans les handlers, `Data` fournit le vocabulaire ; handler Minimal API, `IQueryable` et exécution différée (le filtre s'exécute dans la base, pas en mémoire), `AsNoTracking`, `CancellationToken`, projection entité → DTO ; cache applicatif par clé de TanStack Query (staleness, invalidation) ; classes utilitaires Tailwind dans le JSX.
- **Décisions prises** : journal de session public (une entrée par session, diagnostic technique, notions vues consultables) ; l'auteur garde la main au clavier en toutes circonstances, la review produit des instructions de transformation ; JSON brut stocké par match dès l'itération 2 ; tests introduits à l'itération 5 puis obligatoires à chaque incrément ; ordre V2 : tests → CI → PostgreSQL → sessions → dashboard.
- **À revoir / prochaines étapes** : itération 0 (outils prêts : .NET 10, Node 26, VS Code) ; vérifier en itération 1 la fiabilité du champ playlist/mode sur fixtures réelles.

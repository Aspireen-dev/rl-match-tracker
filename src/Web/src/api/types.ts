// Contrat de l'API REST — miroir des DTOs C# (JSON camelCase).

// Enveloppe de pagination — réponse de GET /api/matches
export interface PagedResult<T> {
  items: T[]
  page: number
  pageSize: number
  totalCount: number
  totalPages: number
}

// Une ligne de la liste des matchs — GET /api/matches (RawPayload jamais exposé)
export interface MatchListItem {
  id: number
  matchGuid: string | null
  playedAt: string
  arena: string | null
  playlistId: number | null
  durationSeconds: number | null
  isOvertime: boolean
  winnerTeamNum: number | null
  blueScore: number
  orangeScore: number
}

// Détail d'un match avec ses joueurs — GET /api/matches/{id}
export interface MatchDetail extends MatchListItem {
  players: MatchPlayerItem[]
}

// Stats d'un joueur dans un match (MatchPlayer)
export interface MatchPlayerItem {
  displayName: string
  platform: string
  platformId: string
  teamNum: number
  score: number
  goals: number
  assists: number
  saves: number
  shots: number
  demos: number
}

// Agrégats pour un mode (élément de StatsOverview.byMode)
export interface ModeStats {
  playlistId: number | null
  matchCount: number
  winCount: number
  lossCount: number
  winRate: number | null
}

// Réponse de GET /api/stats/overview — cartes du dashboard
export interface StatsOverview {
  matchCount: number
  winCount: number
  lossCount: number
  winRate: number | null
  avgGoals: number
  avgAssists: number
  avgSaves: number
  byMode: ModeStats[]
}

// Une ligne de GET /api/stats/daily — série du graphique 30 jours
export interface StatsDaily {
  date: string        // "yyyy-MM-dd"
  matchCount: number
  winCount: number
  lossCount: number
  avgGoals: number
  avgAssists: number
  avgSaves: number
}

// Réponse de GET /api/health — indicateur « jeu connecté »
export interface Health {
  status: string
  gameConnected: boolean
}

// Réponse du GET /api/settings — pré-remplit le formulaire de la page Réglages
export interface LocalPlayerSettings {
  platform: string      // "" si non configuré
  accountId: string     // "" si non configuré
  configured: boolean   // true si platform + accountId renseignés (PrimaryId calculable)
}

// Body du PUT /api/settings — envoyé par la mutation quand on sauvegarde.
// Les deux champs sont REQUIS (le back renvoie 400 sinon) → pas de ?
export interface UpdateLocalPlayerSettings {
  platform: string
  accountId: string
}

// Réponse de GET /api/local-player/identified — null = aucun match en base
export interface Identified {
  identified: boolean | null
}
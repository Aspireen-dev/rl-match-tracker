export interface PagedResult<T> {
  items: T[]
  page: number
  pageSize: number
  totalCount: number
  totalPages: number
}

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

export interface MatchDetail extends MatchListItem {
  players: MatchPlayerItem[]
}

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

export interface ModeStats {
  playlistId: number | null
  matches: number
  wins: number
  losses: number
  winRate: number | null
}

export interface StatsOverview {
  totalMatches: number
  myMatches: number
  wins: number
  losses: number
  winRate: number | null
  avgGoals: number
  avgAssists: number
  avgSaves: number
  byMode: ModeStats[]
}

export interface Health {
  status: string
  gameConnected: boolean
}
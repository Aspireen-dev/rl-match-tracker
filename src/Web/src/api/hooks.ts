import { useQuery } from "@tanstack/react-query"
import { apiGet } from "./client"

import type { PagedResult, MatchListItem, MatchDetail, StatsOverview, Health } from "./types"

export function useMatches(page: number, pageSize: number, playlistId: number | null) {
  return useQuery({
    queryKey: ['matches', page, pageSize, playlistId],
    queryFn: () => apiGet<PagedResult<MatchListItem>>(`/api/matches?page=${page}&pageSize=${pageSize}${playlistId !== null ? `&playlistId=${playlistId}` : ''}`)
  })
}

export function useMatch(id: number) {
    return useQuery({
      queryKey: ['match', id],
      queryFn: () => apiGet<MatchDetail>(`/api/matches/${id}`)
    })
}

export function useStatsOverview() {
  return useQuery({
    queryKey: ['statsOverview'],
    queryFn: () => apiGet<StatsOverview>(`/api/stats/overview`)
  })
}

export function useHealth() {
  return useQuery({
    queryKey: ['health'],
    queryFn: () => apiGet<Health>(`/api/health`),
    refetchInterval: 5_000
  })
}
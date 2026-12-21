import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query"
import { apiGet, apiPut  } from "./client"

import type { PagedResult, MatchListItem, MatchDetail, StatsOverview, StatsDaily, Health, UpdateLocalPlayerSettings, LocalPlayerSettings, Identified } from "./types"

// GET /api/matches — liste paginée + filtres mode / mes matchs (page Matchs)
export function useMatches(page: number, pageSize: number, playlistId: number | null, mine: boolean) {
  return useQuery({
    queryKey: ['matches', page, pageSize, playlistId, mine],
    queryFn: () => apiGet<PagedResult<MatchListItem>>(`/api/matches?page=${page}&pageSize=${pageSize}&mine=${mine}${playlistId !== null ? `&playlistId=${playlistId}` : ''}`)
  })
}

// GET /api/matches/{id} — détail d'un match (page Détail)
export function useMatch(id: number) {
    return useQuery({
      queryKey: ['match', id],
      queryFn: () => apiGet<MatchDetail>(`/api/matches/${id}`)
    })
}

// GET /api/stats/overview — cartes du dashboard
export function useStatsOverview() {
  return useQuery({
    queryKey: ['statsOverview'],
    queryFn: () => apiGet<StatsOverview>(`/api/stats/overview`)
  })
}

// GET /api/stats/daily?days= — série du graphique 30 jours
export function useStatsDaily(days: number) {
  return useQuery({
    queryKey: ['statsDaily', days],
    queryFn: () => apiGet<StatsDaily[]>(`/api/stats/daily?days=${days}`),
  })
}

// GET /api/health — poll toutes les 5 s : indicateurs jeu connecté + joueur identifié (nav)
export function useHealth() {
  return useQuery({
    queryKey: ['health'],
    queryFn: () => apiGet<Health>(`/api/health`),
    refetchInterval: 5_000
  })
}

// GET /api/settings — pré-remplit le formulaire de la page Réglages
export function useSettings() {
  return useQuery({
    queryKey: ['settings'],
    queryFn: () => apiGet<LocalPlayerSettings>('/api/settings')
  })
}

// PUT /api/settings — sauvegarde ; invalide settings + stats + matchs + identified pour tout recharger
export function useUpdateSettings() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: (body: UpdateLocalPlayerSettings) => apiPut<UpdateLocalPlayerSettings, { saved: boolean }>('/api/settings', body),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['settings'] })               // re-lit la config → formulaire à jour
      queryClient.invalidateQueries({ queryKey: ['statsOverview'] })          // recalcule "mes stats" (rétroactif)
      queryClient.invalidateQueries({ queryKey: ['statsDaily'] })             // idem pour le graphique 30 j
      queryClient.invalidateQueries({ queryKey: ['localPlayerIdentified'] })  // re-vérifie les matchs enregistrés avec la nouvelle config
      queryClient.invalidateQueries({ queryKey: ['matches'] })               // le filtre "mes matchs" dépend du joueur configuré
    }
  })
}

// GET /api/local-player/identified — le joueur configuré est-il dans le dernier match ? (page Réglages)
export function useLocalPlayerIdentified() {
  return useQuery({
    queryKey: ['localPlayerIdentified'],
    queryFn: () => apiGet<Identified>('/api/local-player/identified')
  })
}

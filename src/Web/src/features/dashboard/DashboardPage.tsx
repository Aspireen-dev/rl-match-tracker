import { Bar, BarChart, ResponsiveContainer, Tooltip, XAxis, YAxis } from 'recharts'
import { useStatsDaily } from '../../api/hooks'
import { useStatsOverview } from '../../api/hooks'

export default function DashboardPage() {
  const stats = useStatsOverview()
  const daily = useStatsDaily(30)

  if (stats.isLoading || daily.isLoading) return <p>Chargement…</p>
  if (stats.isError || daily.isError) return <p>Erreur : {(stats.error ?? daily.error)?.message}</p>
  if (!stats.data || !daily.data) return null

  return (
    <div>
      <h1>Dashboard</h1>
      <section>
        <div>Matchs joués : {stats.data.matchCount}</div>
        <div>Win rate : {stats.data.winRate !== null ? `${(stats.data.winRate * 100).toFixed(1)} %` : '—'}</div>
        <div>Buts/match : {stats.data.avgGoals.toFixed(1)}</div>
        <div>Passes/match : {stats.data.avgAssists.toFixed(1)}</div>
        <div>Arrêts/match : {stats.data.avgSaves.toFixed(1)}</div>
      </section>
      <h2>Buts par match — 30 derniers jours</h2>
      <ResponsiveContainer width="100%" height={300}>
        <BarChart data={daily.data}>
          <XAxis dataKey="date" />
          <YAxis />
          <Tooltip />
          <Bar dataKey="avgGoals" name="Buts/match" />
        </BarChart>
      </ResponsiveContainer>
    </div>
  )
}
import { Link, useParams } from 'react-router-dom'
import { useMatch } from '../../api/hooks'

export default function MatchDetailPage() {
  const { id } = useParams()
  const { data, isLoading, isError, error } = useMatch(Number(id))

  if (isLoading) return <p>Chargement…</p>
  if (isError) return <p>Erreur : {error.message}</p>
  if (!data) return null

  return (
    <div>
      <h1>Match du {new Date(data.playedAt).toLocaleString('fr-FR')}</h1>
      <p>
        <Link to="/matches">← Retour</Link> — Arène {data.arena} — Mode {data.playlistId} —
        Score {data.blueScore} - {data.orangeScore}{data.isOvertime ? ' (OT)' : ''} — {data.durationSeconds}s
      </p>
      <table>
        <thead>
          <tr>
            <th>Joueur</th>
            <th>Équipe</th>
            <th>Score</th>
            <th>Buts</th>
            <th>Passes</th>
            <th>Arrêts</th>
            <th>Tirs</th>
            <th>Démo</th>
          </tr>
        </thead>
        <tbody>
          {data.players.map((p) => (
            <tr key={p.platformId}>
              <td>{p.displayName}</td>
              <td>{p.teamNum === 0 ? 'Bleu' : 'Orange'}</td>
              <td>{p.score}</td>
              <td>{p.goals}</td>
              <td>{p.assists}</td>
              <td>{p.saves}</td>
              <td>{p.shots}</td>
              <td>{p.demos}</td>
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  )
}
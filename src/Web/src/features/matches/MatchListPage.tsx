import { useState } from 'react'
import { Link } from 'react-router-dom'
import { useMatches } from '../../api/hooks'

export default function MatchListPage() {
  const [page, setPage] = useState(1)
  const [playlistId, setPlaylistId] = useState<number | null>(null)
  const [mine, setMine] = useState(true)
  const pageSize = 20
  const { data, isLoading, isError, error } = useMatches(page, pageSize, playlistId, mine)

  if (isLoading) return <p>Chargement…</p>
  if (isError) return <p>Erreur : {error.message}</p>
  if (!data) return null

  return (
    <div>
      <h1>Matchs</h1>
      <select value={playlistId ?? ''} onChange={(e) => { setPlaylistId(e.target.value === '' ? null : Number(e.target.value)); setPage(1) }}>
        <option value="">Tous les modes</option>
        <option value="34">Tournois</option>
        <option value="13">Ranked 3v3</option>
        <option value="11">Ranked 2v2</option>
        <option value="2">Casual 2v2</option>
      </select>
      <label>
        <input type="checkbox" checked={mine} onChange={(e) => { setMine(e.target.checked); setPage(1) }} />
        Mes matchs uniquement
      </label>
      <table>
        <thead>
          <tr>
            <th>Date</th>
            <th>Mode</th>
            <th>Arène</th>
            <th>Score</th>
            <th>Durée</th>
          </tr>
        </thead>
        <tbody>
          {data.items.map((m) => (
            <tr key={m.id}>
              <td><Link to={`/matches/${m.id}`}>{new Date(m.playedAt).toLocaleString('fr-FR')}</Link></td>
              <td>{m.playlistId ?? '?'}</td>
              <td>{m.arena}</td>
              <td>{m.blueScore} - {m.orangeScore}{m.isOvertime ? ' (OT)' : ''}</td>
              <td>{m.durationSeconds}s</td>
            </tr>
          ))}
        </tbody>
      </table>
      <button disabled={page <= 1} onClick={() => setPage(page - 1)}>Précédent</button>
      <span> Page {data.page} / {data.totalPages} ({data.totalCount} matchs) </span>
      <button disabled={page >= data.totalPages} onClick={() => setPage(page + 1)}>Suivant</button>
    </div>
  )
}
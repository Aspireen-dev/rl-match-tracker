import { Link, Route, Routes } from 'react-router-dom'
import MatchListPage from './features/matches/MatchListPage.tsx'
import MatchDetailPage from './features/matches/MatchDetailPage.tsx'
import { useHealth } from './api/hooks.ts'
import DashboardPage from './features/dashboard/DashboardPage.tsx'

export default function App() {
  const { data: health } = useHealth()

  return (
    <div>
      <nav>
        <Link to="/matches">Matchs</Link> | <Link to="/dashboard">Dashboard</Link> | <Link to="/settings">Réglages</Link>
        <span>{health?.gameConnected ? 'Jeu connecté' : 'Jeu déconnecté'}</span>
      </nav>
      <main>
        <Routes>
          <Route path="/matches" element={<MatchListPage />} />
          <Route path="/matches/:id" element={<MatchDetailPage />} />
          <Route path="/dashboard" element={<DashboardPage />} />
          <Route path="*" element={<MatchListPage />} />
        </Routes>
      </main>
    </div>
  )
}
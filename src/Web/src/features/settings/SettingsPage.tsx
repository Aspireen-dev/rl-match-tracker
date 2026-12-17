import { useEffect, useState } from 'react'
import { useSettings, useUpdateSettings, useLocalPlayerIdentified } from '../../api/hooks'

// Validation de format de l'ID selon la plateforme (formats du flux, voir tests/stream_ids.py)
function isValidAccountId(platform: string, accountId: string): boolean {
  if (platform === 'Steam') {
    return /^7656119\d{10}$/.test(accountId)   // SteamID64 : 17 chiffres, préfixe 7656119
  }
  if (platform === 'Epic') {
    return /^[0-9a-f]{32}$/i.test(accountId)     // Epic Account ID : 32 caractères hex
  }
  return false
}

export default function SettingsPage() {
  const settings = useSettings()
  const update = useUpdateSettings()
  const localPlayerIdentified = useLocalPlayerIdentified()

  const [platform, setPlatform] = useState('')
  const [accountId, setAccountId] = useState('')
  const [lastSavedSettings, setLastSavedSettings] = useState<{ platform: string; accountId: string } | null>(null)

  // pré-remplit le formulaire quand le GET revient
  useEffect(() => {
    if (settings.data) {
      setPlatform(settings.data.platform)
      setAccountId(settings.data.accountId)
    }
  }, [settings.data])

  if (settings.isLoading) return <p>Chargement…</p>
  if (settings.isError) return <p>Erreur : {settings.error.message}</p>

  const currentSettings = lastSavedSettings ?? settings.data
  const hasSettingsChanged = !!currentSettings && (platform !== currentSettings.platform || accountId !== currentSettings.accountId)
  const accountIdValid = isValidAccountId(platform, accountId)
  const id = localPlayerIdentified.data?.identified

  return (
    <div>
      <h1>Réglages</h1>
      <label>
        Plateforme
        <select value={platform} onChange={(e) => setPlatform(e.target.value)}>
          <option value="">Choisir…</option>
          <option value="Steam">Steam</option>
          <option value="Epic">Epic</option>
        </select>
      </label>
      <label>
        ID du compte
        <input value={accountId} onChange={(e) => setAccountId(e.target.value)} placeholder="SteamID64 / Epic Account ID" />
        {platform !== '' && accountId !== '' && !accountIdValid && (
          <p>Format invalide pour {platform || 'cette plateforme'}.</p>
        )}
      </label>
      <button
        disabled={update.isPending || !hasSettingsChanged || !platform || !accountId || !accountIdValid}
        onClick={() => {
          const settings = { platform, accountId }
          setLastSavedSettings(settings)
          update.mutate(settings)
        }}
      >
        {update.isPending ? 'Enregistrement…' : 'Enregistrer'}
      </button>
      {update.isError && <p>Erreur : {update.error.message}</p>}
      {update.isSuccess && <p>Enregistré.</p>}
      <p>
        Joueur identifié dans les matchs enregistrés :
        {localPlayerIdentified.isPending && ' chargement…'}
        {localPlayerIdentified.isError && ` erreur : ${localPlayerIdentified.error.message}`}
        {localPlayerIdentified.isSuccess && (id === null ? ' aucun match joué' : id ? ' oui' : ' non — vérifier plateforme/ID')}
      </p>
    </div>
  )
}
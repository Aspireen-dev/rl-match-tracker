# Web front — React + TypeScript + Vite

## Lancer en dev

Depuis la racine du repo : `rlmt` (alias PowerShell → `scripts/dev.ps1`), qui démarre l'API sur le port 5039 et Vite ici. Le proxy Vite relaie `/api` → `http://localhost:5039` (`vite.config.ts`).

## Structure

- `src/api/` — contrat REST (`types.ts`, miroir camelCase des DTOs C#), client HTTP (`client.ts`) et hooks TanStack Query (`hooks.ts`, un hook par endpoint, invalidations dans les mutations)
- `src/features/` — une page par dossier (`matches/`, `dashboard/`, `settings/`)
- `src/App.tsx` — nav + routes + indicateur « jeu connecté » (poll `/api/health` 5 s)

## Conventions

- 2 espaces d'indentation (`.editorconfig` à la racine)
- Server state uniquement via TanStack Query ; `useState` réservé à l'état de formulaire

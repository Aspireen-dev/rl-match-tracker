# Lance l'environnement de dev local : API (Production, port 5039 = proxy Vite) dans une
# fenetre PowerShell separee, puis le front Vite dans le terminal courant.
# Usage :  powershell -File scripts/dev.ps1     (depuis la racine du repo)

$root = Split-Path -Parent $PSScriptRoot

$env:ASPNETCORE_ENVIRONMENT = "Production"   # vraies donnees (rlmatchtracker.db)
Start-Process powershell -WorkingDirectory "$root\src\Api" `
  -ArgumentList "dotnet run --no-launch-profile --urls http://localhost:5039"

Set-Location "$root\src\Web"
npm run dev

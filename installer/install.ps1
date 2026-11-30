# Installe (ou met à jour) Pistache pour l'utilisateur courant. Aucun droit administrateur requis.
#  - copie Pistache.exe dans %LOCALAPPDATA%\Programs\Pistache
#  - raccourcis : menu Démarrer + lancement au démarrage de Windows
#  - branche les hooks Claude Code dans %USERPROFILE%\.claude\settings.json (sauvegarde .bak avant)
param([switch]$NoHooks, [switch]$NoStartup, [switch]$NoShortcuts, [switch]$NoLaunch, [string]$InstallDir, [string]$SettingsPath)
$ErrorActionPreference = 'Stop'

$here = $PSScriptRoot
$src = Join-Path $here 'Pistache.exe'
if (-not (Test-Path $src)) { $src = Join-Path $here '..\dist\Pistache.exe' }
if (-not (Test-Path $src)) { throw "Pistache.exe introuvable à côté de l'installateur." }

$dest = if ($InstallDir) { $InstallDir } else { Join-Path $env:LOCALAPPDATA 'Programs\Pistache' }
$exe = Join-Path $dest 'Pistache.exe'
New-Item -ItemType Directory -Force $dest | Out-Null

Write-Host "Arrêt de Pistache si elle tourne..."
if (-not $NoLaunch) { Get-Process Pistache -ErrorAction SilentlyContinue | Stop-Process -Force }
Start-Sleep -Milliseconds 400

Copy-Item $src $exe -Force
Copy-Item (Join-Path $here 'uninstall.ps1') (Join-Path $dest 'uninstall.ps1') -Force
Write-Host "Copié dans $dest"

# --- raccourcis
$ws = New-Object -ComObject WScript.Shell
function New-Shortcut($path) {
    $l = $ws.CreateShortcut($path)
    $l.TargetPath = $exe; $l.WorkingDirectory = $dest
    $l.Description = 'Pistache, la grenouille de Claude'; $l.IconLocation = "$exe,0"
    $l.Save()
}
if (-not $NoShortcuts) {
New-Shortcut (Join-Path ([Environment]::GetFolderPath('Programs')) 'Pistache.lnk')
if (-not $NoStartup) { Set-ItemProperty 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run' -Name 'Pistache' -Value ('"' + $exe + '"') }
}
Write-Host "Raccourcis créés (menu Démarrer$(if(-not $NoStartup){' + démarrage de Windows'}))"

# --- hooks Claude Code
if (-not $NoHooks) {
    $settingsDir = Join-Path $env:USERPROFILE '.claude'
    $settingsPath = if ($SettingsPath) { $SettingsPath } else { Join-Path $settingsDir 'settings.json' }
    New-Item -ItemType Directory -Force $settingsDir | Out-Null
    if (Test-Path $settingsPath) {
        Copy-Item $settingsPath "$settingsPath.pistache.bak" -Force
        $raw = [IO.File]::ReadAllText($settingsPath)
        $json = if ($raw.Trim()) { $raw | ConvertFrom-Json } else { New-Object PSObject }
    } else { $json = New-Object PSObject }

    if (-not ($json.PSObject.Properties.Name -contains 'hooks')) { $json | Add-Member -NotePropertyName hooks -NotePropertyValue (New-Object PSObject) }
    $cmd = '"' + ($exe -replace '\\', '/') + '" --hook'
    foreach ($ev in 'SessionStart', 'UserPromptSubmit', 'PreToolUse', 'PostToolUseFailure', 'Notification', 'Stop', 'StopFailure', 'SessionEnd') {
        $hook = [pscustomobject]@{ type = 'command'; command = $cmd; timeout = 5 }
        $entry = if ($ev -eq 'PreToolUse') { [pscustomobject]@{ matcher = '*'; hooks = @($hook) } } else { [pscustomobject]@{ hooks = @($hook) } }
        $list = @()
        if ($json.hooks.PSObject.Properties.Name -contains $ev) {
            # garde les hooks existants, retire seulement une ancienne entrée Pistache
            $list = @($json.hooks.$ev | Where-Object { -not (($_.hooks | ForEach-Object { $_.command }) -match 'Pistache\.exe') })
            $json.hooks.PSObject.Properties.Remove($ev)
        }
        $list += $entry
        $json.hooks | Add-Member -NotePropertyName $ev -NotePropertyValue $list
    }
    $text = $json | ConvertTo-Json -Depth 32
    [IO.File]::WriteAllText($settingsPath, $text, (New-Object Text.UTF8Encoding $false))
    Write-Host "Hooks Claude Code ajoutés (sauvegarde : settings.json.pistache.bak)"
}

if (-not $NoLaunch) { Start-Process $exe }
Write-Host "Pistache est installée et lancée."

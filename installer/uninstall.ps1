# Désinstalle Pistache : arrête l'appli, retire ses hooks de Claude Code, ses raccourcis et ses fichiers.
$ErrorActionPreference = 'Stop'
Get-Process Pistache -ErrorAction SilentlyContinue | Stop-Process -Force
Start-Sleep -Milliseconds 300

$settingsPath = Join-Path $env:USERPROFILE '.claude\settings.json'
if (Test-Path $settingsPath) {
    Copy-Item $settingsPath "$settingsPath.pistache-uninstall.bak" -Force
    $json = [IO.File]::ReadAllText($settingsPath) | ConvertFrom-Json
    if ($json.PSObject.Properties.Name -contains 'hooks') {
        foreach ($p in @($json.hooks.PSObject.Properties)) {
            $kept = @($p.Value | Where-Object { -not (($_.hooks | ForEach-Object { $_.command }) -match 'Pistache\.exe') })
            $json.hooks.PSObject.Properties.Remove($p.Name)
            if ($kept.Count -gt 0) { $json.hooks | Add-Member -NotePropertyName $p.Name -NotePropertyValue $kept }
        }
        if (@($json.hooks.PSObject.Properties).Count -eq 0) { $json.PSObject.Properties.Remove('hooks') }
    }
    [IO.File]::WriteAllText($settingsPath, ($json | ConvertTo-Json -Depth 32), (New-Object Text.UTF8Encoding $false))
}
foreach ($l in (Join-Path ([Environment]::GetFolderPath('Programs')) 'Pistache.lnk'), (Join-Path ([Environment]::GetFolderPath('Startup')) 'Pistache.lnk')) {
    if (Test-Path $l) { Remove-Item $l -Force }
}
Remove-ItemProperty 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run' -Name 'Pistache' -ErrorAction SilentlyContinue
$dest = Join-Path $env:LOCALAPPDATA 'Programs\Pistache'
if (Test-Path $dest) { Remove-Item $dest -Recurse -Force }
Write-Host "Pistache est désinstallée. (Ses réglages restent dans %LOCALAPPDATA%\Pistache)"

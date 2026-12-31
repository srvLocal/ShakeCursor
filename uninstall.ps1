param(
    [switch]$RemoveSettings
)

$ErrorActionPreference = 'Stop'

$InstallDir = Join-Path $env:LOCALAPPDATA 'ShakeCursor'
$StartMenuShortcut = Join-Path $env:APPDATA 'Microsoft\Windows\Start Menu\Programs\ShakeCursor.lnk'
$SettingsDir = Join-Path $env:APPDATA 'ShakeCursor'
$RunKey = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run'

Get-Process -Name 'ShakeCursor' -ErrorAction SilentlyContinue | Stop-Process -Force
Start-Sleep -Milliseconds 300

if (Test-Path $StartMenuShortcut) {
    Remove-Item -Path $StartMenuShortcut -Force
    Write-Host 'Removed Start Menu shortcut.' -ForegroundColor Green
}

try {
    $existing = Get-ItemProperty -Path $RunKey -Name 'ShakeCursor' -ErrorAction SilentlyContinue
    if ($null -ne $existing) {
        Remove-ItemProperty -Path $RunKey -Name 'ShakeCursor' -Force
        Write-Host 'Removed autostart registry entry.' -ForegroundColor Green
    }
}
catch {
    # Ignore if missing
}

if (Test-Path $InstallDir) {
    Remove-Item -Path $InstallDir -Recurse -Force
    Write-Host "Removed $InstallDir" -ForegroundColor Green
}

if ($RemoveSettings -and (Test-Path $SettingsDir)) {
    Remove-Item -Path $SettingsDir -Recurse -Force
    Write-Host "Removed settings directory $SettingsDir" -ForegroundColor Green
}

Write-Host 'ShakeCursor uninstalled cleanly.' -ForegroundColor Green

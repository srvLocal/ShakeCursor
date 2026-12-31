param(
    [switch]$NoStart
)

$ErrorActionPreference = 'Stop'

$RootDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$SourceExe = Join-Path $RootDir 'dist\ShakeCursor.exe'

if (-not (Test-Path $SourceExe)) {
    Write-Host 'dist\ShakeCursor.exe not found — building first...' -ForegroundColor Cyan
    & (Join-Path $RootDir 'build.ps1')
}

$InstallDir = Join-Path $env:LOCALAPPDATA 'ShakeCursor'
$TargetExe = Join-Path $InstallDir 'ShakeCursor.exe'
$StartMenuDir = Join-Path $env:APPDATA 'Microsoft\Windows\Start Menu\Programs'
$ShortcutPath = Join-Path $StartMenuDir 'ShakeCursor.lnk'

# Stop running copy before overwriting
Get-Process -Name 'ShakeCursor' -ErrorAction SilentlyContinue | Stop-Process -Force
Start-Sleep -Milliseconds 300

New-Item -ItemType Directory -Force -Path $InstallDir | Out-Null
Copy-Item -Path $SourceExe -Destination $TargetExe -Force

# Create Start Menu shortcut
$WScript = New-Object -ComObject WScript.Shell
$Shortcut = $WScript.CreateShortcut($ShortcutPath)
$Shortcut.TargetPath = $TargetExe
$Shortcut.WorkingDirectory = $InstallDir
$Shortcut.Description = 'ShakeCursor — macOS-style shake-to-locate cursor utility'
$Shortcut.IconLocation = "$TargetExe,0"
$Shortcut.Save()

Write-Host "Installed ShakeCursor to $TargetExe" -ForegroundColor Green
Write-Host "Start Menu shortcut created at $ShortcutPath" -ForegroundColor Green

if (-not $NoStart) {
    Start-Process -FilePath $TargetExe
    Write-Host 'Started ShakeCursor.' -ForegroundColor Green
}

# Per-user install (no admin): copies the app, adds Start Menu + Desktop shortcuts,
# and registers in Settings > Apps so it can be uninstalled from there.
$ErrorActionPreference = 'Stop'
$src = $PSScriptRoot
$dest = Join-Path $env:LOCALAPPDATA 'Programs\CrabScrub'
$exe = Join-Path $dest 'CrabScrub.exe'

if (-not (Test-Path (Join-Path $src 'CrabScrub.exe'))) { & cmd /c (Join-Path $src 'build.cmd') }

Get-Process CrabScrub -ErrorAction SilentlyContinue | Stop-Process -Force
New-Item -ItemType Directory -Force $dest | Out-Null
Copy-Item (Join-Path $src 'CrabScrub.exe'), (Join-Path $src 'uninstall.ps1') $dest -Force

$shell = New-Object -ComObject WScript.Shell
foreach ($lnk in @(
    (Join-Path ([Environment]::GetFolderPath('Programs')) 'CrabScrub.lnk'),
    (Join-Path ([Environment]::GetFolderPath('Desktop')) 'CrabScrub.lnk'))) {
    $s = $shell.CreateShortcut($lnk); $s.TargetPath = $exe; $s.WorkingDirectory = $dest; $s.Save()
}

$key = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\CrabScrub'
New-Item -Force $key | Out-Null
Set-ItemProperty $key DisplayName 'CrabScrub'
Set-ItemProperty $key DisplayIcon $exe
Set-ItemProperty $key Publisher 'CrabScrub'
Set-ItemProperty $key InstallLocation $dest
Set-ItemProperty $key UninstallString ('powershell.exe -NoProfile -ExecutionPolicy Bypass -File "{0}"' -f (Join-Path $dest 'uninstall.ps1'))
Set-ItemProperty $key NoModify 1 -Type DWord
Set-ItemProperty $key NoRepair 1 -Type DWord

Write-Host "Installed to $dest"

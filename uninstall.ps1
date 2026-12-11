# Removes everything install.ps1 created.
$dest = Join-Path $env:LOCALAPPDATA 'Programs\CrabScrub'
Get-Process CrabScrub -ErrorAction SilentlyContinue | Stop-Process -Force
Remove-Item (Join-Path ([Environment]::GetFolderPath('Programs')) 'CrabScrub.lnk'), (Join-Path ([Environment]::GetFolderPath('Desktop')) 'CrabScrub.lnk') -ErrorAction SilentlyContinue
Remove-Item 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\CrabScrub' -Recurse -ErrorAction SilentlyContinue
# the script lives inside $dest, so delete the folder after this process exits
Start-Process cmd.exe -ArgumentList '/c', ('timeout /t 2 >nul & rmdir /s /q "{0}"' -f $dest) -WindowStyle Hidden
Write-Host 'CrabScrub uninstalled.'

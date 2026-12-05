@echo off
cd /d "%~dp0"
set "CAR_COMPASS_ROOT=%~dp0"
powershell -NoProfile -Command "$taskRoot=$env:CAR_COMPASS_ROOT; $taskPaths=@((Join-Path $taskRoot 'CarCompass.exe'),(Join-Path $taskRoot 'bin/Release/net10.0/CarCompass.exe')); Get-CimInstance Win32_Process -Filter 'Name=''CarCompass.exe''' | Where-Object { $taskPaths -contains $_.ExecutablePath } | ForEach-Object { Stop-Process -Id $_.ProcessId; Write-Output 'Car Compass stopped.' }"

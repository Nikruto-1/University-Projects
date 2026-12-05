@echo off
cd /d "%~dp0"
powershell -NoProfile -Command "try{$taskHealth=Invoke-RestMethod 'http://127.0.0.1:5102/api/health' -TimeoutSec 2;if($taskHealth.app -eq 'car-compass'){Start-Process 'http://127.0.0.1:5102/';exit 0}}catch{};exit 1"
if not errorlevel 1 exit /b 0
echo Car Compass - http://127.0.0.1:5102/
echo Keep this window open. Press Ctrl+C to stop the server.
if not exist CarCompass.exe (
  dotnet build -c Release
  if errorlevel 1 goto failed
)
start "" /b powershell -NoProfile -WindowStyle Hidden -Command "for($taskAttempt=0;$taskAttempt -lt 40;$taskAttempt++){try{$taskHealth=Invoke-RestMethod 'http://127.0.0.1:5102/api/health' -TimeoutSec 1;if($taskHealth.app -eq 'car-compass'){Start-Process 'http://127.0.0.1:5102/';exit}}catch{};Start-Sleep -Milliseconds 500}"
if exist CarCompass.exe (
  CarCompass.exe --urls http://127.0.0.1:5102
) else (
  dotnet run -c Release --no-build -- --urls http://127.0.0.1:5102
)
if errorlevel 1 goto failed
exit /b 0
:failed
echo Could not start. Check whether port 5102 is occupied. Source version needs .NET SDK 10.
pause
exit /b 1

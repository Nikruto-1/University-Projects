@echo off
chcp 65001 >nul
cd /d "%~dp0"
where dotnet >nul 2>&1
if errorlevel 1 (
  echo Потрібен .NET SDK 8: https://dotnet.microsoft.com/download/dotnet/8.0
  pause
  exit /b 1
)
echo Запускаємо SwarmTimetable на http://localhost:5055
start "SwarmTimetable Server" cmd /k "dotnet run --project src\SwarmTimetable\SwarmTimetable.csproj --urls http://localhost:5055"
timeout /t 5 /nobreak >nul
start "" "http://localhost:5055"
echo Для зупинки закрийте вікно сервера.

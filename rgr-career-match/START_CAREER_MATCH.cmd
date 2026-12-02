@echo off
cd /d "%~dp0"
echo Career Match: http://127.0.0.1:5086/
echo Close this window to stop the local server.
if exist CareerMatch.exe (
  CareerMatch.exe --urls http://127.0.0.1:5086
) else (
  dotnet run -c Release -- --urls http://127.0.0.1:5086
)
pause

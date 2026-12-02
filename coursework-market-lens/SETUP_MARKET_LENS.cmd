@echo off
cd /d "%~dp0"
if not exist .venv\Scripts\python.exe (
  py -3.12 -m venv .venv
  if errorlevel 1 exit /b 1
)
.venv\Scripts\python.exe -m pip install -r requirements.txt
if errorlevel 1 exit /b 1
if not exist models\manifest.json goto prepare
if not exist data\features-v246.parquet goto prepare
if not exist data\lake-v246\year=2025\prices.parquet goto prepare
goto ready
:prepare
.venv\Scripts\python.exe pipeline.py
if errorlevel 1 exit /b 1
:ready
echo Setup completed. Run START_MARKET_LENS.cmd
pause

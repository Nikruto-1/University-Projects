@echo off
cd /d "%~dp0"
if not exist .venv\Scripts\python.exe (
  echo Create the Python environment first. See README.md.
  pause
  exit /b 1
)
if not exist models\manifest.json goto prepare
if not exist data\features-v246.parquet goto prepare
if not exist data\lake-v246\year=2025\prices.parquet goto prepare
goto launch
:prepare
.venv\Scripts\python.exe pipeline.py
if errorlevel 1 exit /b 1
:launch
echo Market Lens: http://127.0.0.1:5092/
.venv\Scripts\python.exe -m uvicorn app:app --host 127.0.0.1 --port 5092
pause

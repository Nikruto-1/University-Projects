#!/usr/bin/env bash
set -e
cd "$(dirname "$0")"
if ! command -v dotnet >/dev/null; then
  echo 'Потрібен .NET SDK 8: https://dotnet.microsoft.com/download/dotnet/8.0'
  exit 1
fi
dotnet run --project src/SwarmTimetable/SwarmTimetable.csproj --urls 'http://localhost:5055'

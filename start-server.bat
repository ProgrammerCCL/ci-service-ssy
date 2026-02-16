@echo off
call "C:\Program Files\Docker\Docker\Docker Desktop.exe"

timeout /t 15

docker compose up -d

cd ci-rest

dotnet run
@echo off
echo Starting SGA Portable...
echo Please wait while the server starts...

start "" "http://localhost:5000"

cd SGA
dotnet run
pause

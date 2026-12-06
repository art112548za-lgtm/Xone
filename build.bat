@echo off
setlocal
cd /d "%~dp0"
where dotnet >nul 2>nul
if errorlevel 1 (
  echo .NET 8 SDK not found. Install it from https://dotnet.microsoft.com/download/dotnet/8.0
  pause & exit /b 1
)
echo Building XONE UNCROWNED KINGS (self-contained, win-x64, single file)...
dotnet publish XoneUncrownedKings.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o publish
if errorlevel 1 (
  echo BUILD FAILED
  pause & exit /b 1
)
copy /y "publish\XoneUncrownedKings.exe" "XONE UNCROWNED KINGS.exe" >nul
echo.
echo SUCCESS: "%~dp0XONE UNCROWNED KINGS.exe"
pause

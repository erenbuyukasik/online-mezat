@echo off
title Online Mezat
cd /d "%~dp0"
set ADRES=http://localhost:5080

curl -s -o nul %ADRES%
if not errorlevel 1 (
    echo Site zaten calisiyor, tarayici aciliyor.
    start "" %ADRES%
    exit /b
)

sc query postgresql-x64-18 | findstr RUNNING >nul
if errorlevel 1 (
    echo PostgreSQL calismiyor. Hizmetler ekranindan postgresql-x64-18 hizmetini baslatin.
    pause
    exit /b 1
)

echo Site baslatiliyor, tarayici birazdan acilacak.
echo Sunum bitene kadar bu pencereyi kapatmayin.
echo.
start "" /b cmd /c "curl -s -o nul --retry 90 --retry-delay 1 --retry-connrefused %ADRES% && start "" %ADRES%"
dotnet run --project MezatWeb
echo.
echo Site kapandi.
pause

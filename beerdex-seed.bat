@echo off
chcp 65001 >nul
cd /d "%~dp0flutter"
if not exist "service-account.json" (
  echo Zet eerst je serviceaccount-sleutel als flutter\service-account.json
  echo Firebase-console ^> Projectinstellingen ^> Serviceaccounts ^> Generate new private key
  pause
  exit /b 1
)
set GOOGLE_APPLICATION_CREDENTIALS=%cd%\service-account.json
call npm --prefix scripts/seed-beers install
node scripts/seed-beers/seed.mjs beerdex-67df0
echo.
echo Klaar. Verwijder service-account.json als je hem niet meer nodig hebt.
pause

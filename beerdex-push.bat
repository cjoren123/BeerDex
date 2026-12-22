@echo off
rem Zet dit project op github.com/cjoren123/BeerDex (branch main), bovenop de commits die er al staan.
rem De remote "origin" (itfactory-tm/MobDev262704) blijft ongewijzigd.
chcp 65001 >nul
cd /d "%~dp0"
set LOG="%~dp0push-log.txt"
echo ==== remote > %LOG%
git remote get-url beerdex >nul 2>&1 || git remote add beerdex https://github.com/cjoren123/BeerDex.git
git fetch beerdex main >> %LOG% 2>&1 || goto fout
git rev-parse --verify -q HEAD >nul 2>&1 || git update-ref refs/heads/main beerdex/main
git reset -q >> %LOG% 2>&1
echo ==== add >> %LOG%
git add -A >> %LOG% 2>&1
git diff --cached --name-only | findstr /i "service-account" >nul && (echo GESTOPT: service-account staat in de commit >> %LOG% & goto fout)
git status --short >> %LOG% 2>&1
echo ==== commit >> %LOG%
if "%~1"=="" (set MSG=BeerDex bijgewerkt) else (set MSG=%~1)
git diff --cached --quiet || git commit -q -m "%MSG%" >> %LOG% 2>&1
git pull -q --rebase beerdex main >> %LOG% 2>&1 || goto fout
git log --oneline -3 >> %LOG% 2>&1
echo ==== push >> %LOG%
git push beerdex main >> %LOG% 2>&1 || goto fout
echo ==== KLAAR >> %LOG%
exit /b
:fout
echo ==== MISLUKT >> %LOG%
exit /b

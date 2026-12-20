@echo off
chcp 65001 >nul
set LOG="%~dp0test-log.txt"
echo ==== fotos > %LOG%
call "%~dp0beerdex-photos.bat" >> %LOG% 2>&1
cd /d "%~dp0flutter"
call flutter pub get >> %LOG% 2>&1
echo ==== flutter analyze >> %LOG%
call flutter analyze >> %LOG% 2>&1
echo ==== flutter test >> %LOG%
call flutter test test/widget_test.dart >> %LOG% 2>&1
echo ==== screenshots >> %LOG%
set BEERDEX_SCREENSHOTS=1
call flutter test --update-goldens test/screenshots >> %LOG% 2>&1
echo ==== KLAAR >> %LOG%
exit

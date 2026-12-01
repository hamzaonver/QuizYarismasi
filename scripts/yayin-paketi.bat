@echo off
rem Hafta 14 - Yayin paketi: siteyi baska bir bilgisayara/sunucuya kurulabilecek sekilde hazirlar.
rem Sonuc: yayin\QuizArena klasoru (icinde BASLAT.bat)
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0yayin-paketi.ps1"
echo.
pause

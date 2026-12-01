@echo off
rem Hafta 14 - Temiz kurulum testi: README adimlarini bos bir klasorde dener.
rem Projeyi gecici bir klasore kopyalar, sifirdan derler, test eder, calistirir, sonra siler.
rem Sonuc: scripts\temiz-kurulum-sonuc.txt
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0temiz-kurulum-testi.ps1"
echo.
pause

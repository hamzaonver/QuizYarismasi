@echo off
rem Hafta 13 - Birim ve entegrasyon testleri (xUnit). Cift tikla yeterli.
rem Ilk calistirmada test paketleri internetten indirilir (NuGet).
rem Sonuc: scripts\birim-testleri-sonuc.txt
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0birim-testleri.ps1"
echo.
pause

# Hafta 14: Dağıtım (yayın) paketi hazırlar.
#
# Ne yapar?
#  1) Projeyi "Release" modunda derleyip yayınlar (dotnet publish) -> yayin\QuizArena
#  2) Klasöre BASLAT.bat koyar: siteyi "Production" ortamında başlatır.
#
# Bu klasör başka bir Windows bilgisayara kopyalanıp çalıştırılabilir
# (o bilgisayarda .NET 8 ASP.NET Core Runtime kurulu olmalı). Ayrıntı: docs\dagitim.md
#
# Gizli bilgiler (öğretmen davet kodu, yapay zekâ anahtarı) pakete KONMAZ;
# BASLAT.bat bunları ortam değişkeninden okur ya da başlarken sorar.

$root  = Split-Path $PSScriptRoot -Parent
$cikis = Join-Path $root "yayin\QuizArena"
[Console]::OutputEncoding = [System.Text.Encoding]::UTF8

Write-Host "1) Yayınlanıyor (Release)... Bu 1-2 dakika sürebilir." -ForegroundColor Cyan
if (Test-Path $cikis) { Remove-Item $cikis -Recurse -Force }
& dotnet publish (Join-Path $root "src\QuizArena.Web\QuizArena.Web.csproj") -c Release -o $cikis --nologo
if ($LASTEXITCODE -ne 0) { Write-Host "Yayınlama başarısız." -ForegroundColor Red; exit 1 }

# Geliştirme ayarları ve veritabanı pakete girmesin
Remove-Item (Join-Path $cikis "appsettings.Development.json") -ErrorAction SilentlyContinue
Remove-Item (Join-Path $cikis "*.db*") -ErrorAction SilentlyContinue

Write-Host "2) BASLAT.bat yazılıyor..." -ForegroundColor Cyan
$baslat = @"
@echo off
rem QuizArena - Production baslatici (yayin-paketi.ps1 tarafindan uretildi)
cd /d "%~dp0"
set ASPNETCORE_ENVIRONMENT=Production
if "%ASPNETCORE_URLS%"=="" set ASPNETCORE_URLS=http://0.0.0.0:5000
if "%ConnectionStrings__Default%"=="" set ConnectionStrings__Default=Data Source=%~dp0veri\quizarena.db
if not exist "%~dp0veri" mkdir "%~dp0veri"
if "%Auth__TeacherInviteCode%"=="" set /p Auth__TeacherInviteCode=Ogretmen davet kodu belirle (ogretmenler kayit olurken girecek): 
echo.
echo QuizArena baslatiliyor: %ASPNETCORE_URLS%
echo Ayni agdaki telefonlar icin: http://BU-BILGISAYARIN-IP-ADRESI:5000  (ipconfig ile ogrenilir)
echo Kapatmak icin bu pencerede Ctrl+C.
echo.
QuizArena.Web.exe
pause
"@
Set-Content -Path (Join-Path $cikis "BASLAT.bat") -Value $baslat -Encoding ASCII

$boyut = [math]::Round(((Get-ChildItem $cikis -Recurse | Measure-Object Length -Sum).Sum / 1MB), 1)
Write-Host ""
Write-Host "Hazır: $cikis  ($boyut MB)" -ForegroundColor Green
Write-Host "Çalıştırmak için klasördeki BASLAT.bat dosyasına çift tıkla."

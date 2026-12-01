# Hafta 14: Temiz kurulum testi
#
# "README ile proje kurulabiliyor mu?" sorusunu otomatik cevaplar.
# Projeyi (bin, obj, veritabanı OLMADAN) boş, geçici bir klasöre kopyalar ve README'deki
# adımları orada uygular: restore -> build -> test -> çalıştır -> sayfayı aç.
# Bitince geçici klasörü siler. Asıl proje klasörüne ve veritabanına dokunmaz.

$root  = Split-Path $PSScriptRoot -Parent
$log   = Join-Path $PSScriptRoot "temiz-kurulum-sonuc.txt"
$temp  = if ($env:TEMP) { $env:TEMP } else { [IO.Path]::GetTempPath() }
$hedef = Join-Path $temp ("quizarena-temiz-" + [guid]::NewGuid().ToString("N").Substring(0, 8))
$url   = "http://localhost:5197"
[Console]::OutputEncoding = [System.Text.Encoding]::UTF8
Set-Content -Path $log -Value "QuizArena temiz kurulum testi - $(Get-Date)" -Encoding UTF8
$script:hata = 0

function Yaz($m) { Write-Host $m; Add-Content -Path $log -Value $m -Encoding UTF8 }
function Adim($ok, $m) { if ($ok) { Yaz "[OK]   $m" } else { Yaz "[HATA] $m"; $script:hata++ } }

$site = $null
try {
    # 1) Kopyala (GitHub'dan indirilmiş gibi: derleme çıktıları ve veritabanı yok)
    Yaz "Geçici klasör: $hedef"
    $haric = @("bin", "obj", ".vs", "TestResults", "yayin", ".git")
    New-Item -ItemType Directory -Path $hedef | Out-Null
    Get-ChildItem $root -Force | Where-Object { $haric -notcontains $_.Name } | ForEach-Object {
        Copy-Item $_.FullName -Destination $hedef -Recurse -Force
    }
    Get-ChildItem $hedef -Recurse -Force -Directory | Where-Object { $haric -contains $_.Name } | Remove-Item -Recurse -Force -ErrorAction SilentlyContinue
    Get-ChildItem $hedef -Recurse -Force -File -Include "*.db", "*.db-shm", "*.db-wal", "*-sonuc.txt", "*-log.txt*" | Remove-Item -Force -ErrorAction SilentlyContinue
    Adim (-not (Get-ChildItem $hedef -Recurse -Filter "*.db")) "Kopya temiz: derleme çıktısı ve veritabanı yok"

    # 2) README: dotnet restore + dotnet build
    Yaz "dotnet restore ve build çalışıyor..."
    $null = & dotnet restore (Join-Path $hedef "QuizArena.sln") --nologo 2>&1
    Adim ($LASTEXITCODE -eq 0) "dotnet restore (paketler indirildi)"
    $cikti = & dotnet build (Join-Path $hedef "QuizArena.sln") --no-restore --nologo -v q 2>&1
    Adim ($LASTEXITCODE -eq 0) "dotnet build (bütün projeler derlendi)"
    if ($LASTEXITCODE -ne 0) { $cikti | Select-Object -Last 15 | ForEach-Object { Yaz "       $_" } }

    # 3) README: dotnet test
    Yaz "dotnet test çalışıyor..."
    $null = & dotnet test (Join-Path $hedef "tests\QuizArena.Tests\QuizArena.Tests.csproj") --no-build --nologo 2>&1
    Adim ($LASTEXITCODE -eq 0) "dotnet test (bütün testler geçti)"

    # 4) README: dotnet run -> site açılıyor mu, veritabanı kendiliğinden oluşuyor mu?
    $env:ASPNETCORE_ENVIRONMENT = "Development"
    $env:ConnectionStrings__Default = "Data Source=" + (Join-Path $hedef "temiz.db")
    $site = Start-Process dotnet -ArgumentList "run --no-build --no-launch-profile --project `"$(Join-Path $hedef 'src\QuizArena.Web')`" --urls $url" -PassThru -WindowStyle Hidden
    $acildi = $false
    for ($i = 0; $i -lt 60 -and -not $acildi; $i++) {
        Start-Sleep -Seconds 1
        try { $r = Invoke-WebRequest "$url/saglik" -UseBasicParsing -TimeoutSec 3; $acildi = ($r.Content -match "Healthy") } catch { }
    }
    Adim $acildi "Site açıldı ve sağlık kontrolü 'Healthy' (/saglik)"
    if ($acildi) {
        $ana = Invoke-WebRequest "$url/" -UseBasicParsing
        Adim ($ana.StatusCode -eq 200 -and $ana.Content -match "QuizArena") "Ana sayfa açılıyor"
        Adim (Test-Path (Join-Path $hedef "temiz.db")) "Veritabanı ilk çalıştırmada kendiliğinden oluştu (migration'lar uygulandı)"
        $giris = Invoke-WebRequest "$url/Account/Login" -UseBasicParsing
        Adim ($giris.Content -match "ogretmen@quizarena.test") "Demo hesaplar giriş sayfasında yazıyor (geliştirme ortamı)"
    }
}
catch {
    Yaz "[HATA] Beklenmeyen hata: $($_.Exception.Message)"
    $script:hata++
}
finally {
    if ($site -and -not $site.HasExited) { & taskkill /PID $site.Id /T /F 2>&1 | Out-Null }
    $env:ConnectionStrings__Default = $null
    Start-Sleep -Seconds 2
    Remove-Item $hedef -Recurse -Force -ErrorAction SilentlyContinue
    Yaz "Geçici klasör silindi."
}

Yaz ""
if ($script:hata -eq 0) {
    Yaz "SONUÇ: TEMİZ KURULUM BAŞARILI (README adımlarıyla proje sıfırdan kuruldu ve çalıştı)"
} else {
    Yaz "SONUÇ: $($script:hata) adım başarısız (ayrıntılar yukarıda)"
}

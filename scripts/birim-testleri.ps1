# Hafta 13: Birim ve entegrasyon testleri (xUnit)
#
# tests\QuizArena.Tests projesindeki bütün testleri çalıştırır (dotnet test).
#  - Birim testleri (Unit klasörü): puan hesabı, lider tablosu, AI çıktı doğrulama,
#    soru kuralları, güç kartları, sonuç raporu, CSV. Veritabanı yok, çok hızlı.
#  - Entegrasyon testleri (Integration klasörü): servis + repository + bellekte SQLite.
#    Gerçek migration'lar uygulanıyor; gerçek veritabanına (quizarena.db) DOKUNULMAZ.
#
# Çalıştırmak için: scripts\birim-testleri.bat dosyasına çift tıkla.

$root = Split-Path $PSScriptRoot -Parent
$log  = Join-Path $PSScriptRoot "birim-testleri-sonuc.txt"
$proje = Join-Path $root "tests\QuizArena.Tests\QuizArena.Tests.csproj"

function Yaz-Kapsam($m) { Write-Host $m; Add-Content -Path $log -Value $m -Encoding UTF8 }

Set-Content -Path $log -Value "QuizArena birim ve entegrasyon testleri - $(Get-Date)" -Encoding UTF8
# dotnet test çıktısı UTF-8; Windows konsolu varsayılan olarak başka kod sayfası kullandığı için
# Türkçe harfler bozuk görünüyordu ("BaÅŸarÄ±lÄ±"). Çıktıyı UTF-8 olarak okumasını söylüyorum.
[Console]::OutputEncoding = [System.Text.Encoding]::UTF8

Write-Host "Testler çalışıyor (ilk seferde paketler indirildiği için 1-2 dakika sürebilir)..."

# --logger: her testin adını ve sonucunu yazdır
# --collect: kapsam (coverage) ölçümü; sonuç tests\TestResults altına yazılır
$sonuclar = Join-Path $root "tests\TestResults"
if (Test-Path $sonuclar) { Remove-Item $sonuclar -Recurse -Force -ErrorAction SilentlyContinue }
$cikti = & dotnet test $proje --nologo --logger "console;verbosity=normal" --collect "XPlat Code Coverage" --results-directory $sonuclar 2>&1
$kod = $LASTEXITCODE

# Sadece işe yarayan satırları kaydet: geçen/kalan testler ve özet
foreach ($satir in $cikti) {
    $s = "$satir"
    if ($s -match "^\s*(Passed|Failed|Skipped|Başarılı|Başarısız|Atlandı)\s" -or $s -match "Total tests|Toplam test|Passed!|Failed!|error|hata" -or $s -match "^\s+(Assert|Expected|Actual|at )") {
        Write-Host $s
        Add-Content -Path $log -Value $s -Encoding UTF8
    }
}

if ($kod -eq 0) {
    $sonuc = "SONUÇ: BÜTÜN TESTLER GEÇTİ"
    Write-Host ""; Write-Host $sonuc -ForegroundColor Green
} else {
    $sonuc = "SONUÇ: BAŞARISIZ TEST VAR (ayrıntılar yukarıda)"
    Write-Host ""; Write-Host $sonuc -ForegroundColor Red
}
# Test kapsamı: hangi projenin satırlarının yüzde kaçı testler sırasında çalıştı?
try {
    $xml = Get-ChildItem $sonuclar -Recurse -Filter "coverage.cobertura.xml" | Select-Object -First 1
    if ($xml) {
        [xml]$cov = Get-Content $xml.FullName -Encoding UTF8
        Add-Content -Path $log -Value "" -Encoding UTF8
        Yaz-Kapsam "Test kapsamı (satır):"
        foreach ($paket in $cov.coverage.packages.package) {
            $yuzde = [math]::Round([double]::Parse($paket.'line-rate', [Globalization.CultureInfo]::InvariantCulture) * 100, 1)
            Yaz-Kapsam ("  {0,-22} %{1}" -f $paket.name, $yuzde)
        }
    }
} catch { Yaz-Kapsam "Test kapsamı okunamadı: $($_.Exception.Message)" }

Add-Content -Path $log -Value "" -Encoding UTF8
Add-Content -Path $log -Value $sonuc -Encoding UTF8
Write-Host "Sonuç dosyası: $log"

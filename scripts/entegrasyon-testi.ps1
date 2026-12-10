# Uçtan uca entegrasyon testi (Hafta 8'de yazıldı, her hafta yeni kontroller ekleniyor)
#
# Kullanıcı + veritabanı + çekirdek modüllerin birlikte çalıştığını otomatik dener.
# GERÇEK veritabanına (quizarena.db) DOKUNMAZ: test için geçici, boş bir veritabanı açar,
# sonunda onu siler. Bu yüzden istediğin kadar çalıştırabilirsin.
#
# Akış:  Hafta 4 veritabanı -> Hafta 5 kayıt/giriş/rol -> Hafta 6 quiz oluşturma
#        -> Hafta 7 canlı oturum -> Hafta 8 hata düzeltmeleri ve regresyon kontrolleri
#        -> Hafta 9 gerçek zamanlı bağlantı ve cevap verme -> Hafta 10 yapay zekâ ile soru üretimi
#        -> Hafta 11 süre bonuslu puan, lider tablosu ve güç kartları -> Hafta 12 sonuç raporu
#        -> Hafta 14 sağlık kontrolü, güvenlik başlıkları, erişilebilirlik -> Hafta 15 final sürüm
#        -> v1.1 Kahoot'tan esinlenen etkinlikler (Doğru/Yanlış, Anket, 🔥 cevap serisi)
#        -> v1.2 çeşitlilik (bilgi kartı, yazılı cevap, resimli soru, takım modu, rozetler, takma ad önerici)
#        (Hafta 13: birim testleri ayrı: scripts\birim-testleri.bat)
#
# Çalıştırmak için: scripts\entegrasyon-testi.bat dosyasına çift tıkla.

$root   = Split-Path $PSScriptRoot -Parent
$log    = Join-Path $PSScriptRoot "entegrasyon-testi-sonuc.txt"
$url    = "http://localhost:5198"
$testDb = Join-Path $env:TEMP ("quizarena-entegrasyon-" + [guid]::NewGuid().ToString("N") + ".db")
Set-Content -Path $log -Value "QuizArena entegrasyon testi - $(Get-Date)" -Encoding UTF8
$script:hata = 0
$script:basarili = 0

function Yaz($mesaj) { Write-Host $mesaj; Add-Content -Path $log -Value $mesaj -Encoding UTF8 }
function Baslik($mesaj) { Yaz ""; Yaz "--- $mesaj ---" }
function Kontrol($sart, $mesaj) {
    if ($sart) { Yaz "[OK]   $mesaj"; $script:basarili++ } else { Yaz "[HATA] $mesaj"; $script:hata++ }
}
# Formdaki CSRF anahtarını sayfadan okur
function Anahtar($html) {
    if ($html -match 'name="__RequestVerificationToken" type="hidden" value="([^"]+)"') { return $matches[1] }
    return ""
}
# Yönlendirmelerden sonra en son açılan sayfanın adresi
# (Windows PowerShell 5.1'de ResponseUri, PowerShell 7'de RequestMessage.RequestUri)
function Son-Adres($r) {
    $u = $r.BaseResponse.ResponseUri
    if (-not $u) { $u = $r.BaseResponse.RequestMessage.RequestUri }
    if ($u) { return $u.AbsolutePath }
    return ""
}
# Sunucunun cevabını sadeleştirir: sayfa metni (Türkçe karakterler &#x...; olarak gelir, çözülür),
# en son açılan adres ve durum kodu
function Cevap($r) {
    return [pscustomobject]@{
        Content    = [System.Net.WebUtility]::HtmlDecode($r.Content)
        Url        = Son-Adres $r
        StatusCode = [int]$r.StatusCode
    }
}
# Sayfa açar. 404 gibi hatalarda durmaz, durum kodunu döndürür.
function Sayfa($adres, $oturum) {
    try { return Cevap (Invoke-WebRequest "$url$adres" -WebSession $oturum -UseBasicParsing) }
    catch {
        $kod = 0
        if ($_.Exception.Response) { $kod = [int]$_.Exception.Response.StatusCode }
        return [pscustomobject]@{ StatusCode = $kod; Content = ""; Url = "" }
    }
}
function Gonder($adres, $form, $oturum) {
    return Cevap (Invoke-WebRequest "$url$adres" -Method Post -Body $form -WebSession $oturum -UseBasicParsing)
}
function YeniOturum { return New-Object Microsoft.PowerShell.Commands.WebRequestSession }
function Giris($eposta, $parola) {
    $oturum = YeniOturum
    $s = Sayfa "/Account/Login" $oturum
    $null = Gonder "/Account/Login" @{ Email = $eposta; Password = $parola; __RequestVerificationToken = (Anahtar $s.Content) } $oturum
    return $oturum
}
function Kayit($oturum, $ad, $eposta, $parola, $rol, $davet) {
    $s = Sayfa "/Account/Register" $oturum
    $form = @{ FullName = $ad; Email = $eposta; Password = $parola; ConfirmPassword = $parola; Role = $rol
               TeacherInviteCode = $davet; __RequestVerificationToken = (Anahtar $s.Content) }
    return Gonder "/Account/Register" $form $oturum
}
function Adres($cevap) { return $cevap.Url }
# v1.2: Dosyalı form gönderir (resim yükleme). Windows PowerShell 5.1'de -Form olmadığı için HttpClient kullanıyorum;
# oturum çerezleri (giriş + CSRF) WebSession'dan alınıyor.
function GonderDosyali($adres, $alanlar, $dosyaAlani, $dosyaYolu, $oturum) {
    Add-Type -AssemblyName System.Net.Http
    $handler = New-Object System.Net.Http.HttpClientHandler
    $handler.CookieContainer = $oturum.Cookies
    $client = New-Object System.Net.Http.HttpClient($handler)
    $icerik = New-Object System.Net.Http.MultipartFormDataContent
    foreach ($k in $alanlar.Keys) { $icerik.Add((New-Object System.Net.Http.StringContent([string]$alanlar[$k])), $k) }
    $dosya = New-Object System.Net.Http.ByteArrayContent(,[System.IO.File]::ReadAllBytes($dosyaYolu))
    $icerik.Add($dosya, $dosyaAlani, [System.IO.Path]::GetFileName($dosyaYolu))
    $yanit = $client.PostAsync("$url$adres", $icerik).Result
    $metin = $yanit.Content.ReadAsStringAsync().Result
    $client.Dispose()
    return [pscustomobject]@{ Content = [System.Net.WebUtility]::HtmlDecode($metin); Url = $yanit.RequestMessage.RequestUri.AbsolutePath; StatusCode = [int]$yanit.StatusCode }
}

# ---------------------------------------------------------------
Baslik "1) Derleme"
$cikti = & dotnet build "$root\QuizArena.sln" -nologo -v q 2>&1
$cikti | Select-Object -Last 4 | ForEach-Object { Yaz "       $_" }
Kontrol ($LASTEXITCODE -eq 0) "Proje hatasız derlendi"
if ($LASTEXITCODE -ne 0) {
    Yaz "Derleme olmadı. Visual Studio'da proje çalışıyorsa durdur (Shift+F5) ve testi tekrar çalıştır."
    exit 1
}

# ---------------------------------------------------------------
Baslik "2) Site geçici veritabanıyla açılıyor"
$env:ASPNETCORE_ENVIRONMENT = "Development"
$env:ConnectionStrings__Default = "Data Source=$testDb"
# Hafta 10: Test sırasında gerçek yapay zekâ çağrılmasın (ücretli). Anahtar varsa geçici olarak gizle.
$aiAnahtari = $env:QUIZARENA_AI_API_KEY
$env:QUIZARENA_AI_API_KEY = $null
$siteLog = Join-Path $PSScriptRoot "entegrasyon-site-log.txt"
$web = Join-Path $root "src\QuizArena.Web"
$site = Start-Process dotnet -ArgumentList "run --no-build --no-launch-profile --urls $url" -WorkingDirectory $web `
    -PassThru -WindowStyle Hidden -RedirectStandardOutput $siteLog -RedirectStandardError "$siteLog.err"
$acik = $false; $sonHata = ""
for ($i = 0; $i -lt 90 -and -not $acik; $i++) {
    Start-Sleep -Seconds 1
    try { $null = Invoke-WebRequest "$url/" -UseBasicParsing -TimeoutSec 5; $acik = $true }
    catch { $sonHata = $_.Exception.Message }
    if ($site.HasExited) { break }
}
Kontrol $acik "Site açıldı ($url)"
if (-not $acik) {
    Yaz "       Son hata: $sonHata"
    if (Test-Path "$siteLog.err") { Get-Content "$siteLog.err" -Tail 10 | ForEach-Object { Yaz "       hata> $_" } }
    Yaz "       'Uygulama Denetimi ilkesi' yazıyorsa: Windows Güvenliği > Uygulama ve tarayıcı denetimi > Akıllı Uygulama Denetimi > Kapalı"
}

try {
    if ($acik) {
        # -------------------------------------------------------
        Baslik "3) Hafta 4 - Veritabanı"
        Kontrol (Test-Path $testDb) "Boş veritabanı migration ile oluşturuldu"
        $ogretmen = Giris "ogretmen@quizarena.test" "Ogretmen123!"
        $quizler = Sayfa "/Quiz" $ogretmen
        Kontrol ($quizler.Content -match "Bilgisayar Donan") "Sentetik (örnek) veri yüklendi, demo öğretmenin quizleri görünüyor"

        # -------------------------------------------------------
        Baslik "4) Hafta 5 - Kullanıcı yönetimi"
        $ogrenciA = YeniOturum
        $k = Kayit $ogrenciA "Test Ogrenci" "test.ogrenci@quizarena.test" "Test1234" "Student" ""
        Kontrol ((Adres $k) -eq "/Student") "Yeni öğrenci kayıt oldu ve öğrenci paneline yönlendirildi"

        $tekrar = Kayit (YeniOturum) "Test Ogrenci" "test.ogrenci@quizarena.test" "Test1234" "Student" ""
        Kontrol ($tekrar.Content -match "zaten bir hesap var") "Aynı e-postayla ikinci kayıt engellendi"

        $zayif = Kayit (YeniOturum) "Zayif Parola" "zayif@quizarena.test" "abc" "Student" ""
        Kontrol ((Adres $zayif) -eq "/Account/Register") "Zayıf parolayla kayıt engellendi"

        $davetsiz = Kayit (YeniOturum) "Sahte Ogretmen" "sahte@quizarena.test" "Test1234" "Teacher" "YANLIS-KOD"
        Kontrol ($davetsiz.Content -match "davet kodu ge") "Yanlış davet koduyla öğretmen olunamıyor"

        $ogretmenT = YeniOturum
        $k2 = Kayit $ogretmenT "Test Ogretmen" "test.ogretmen@quizarena.test" "Test1234" "Teacher" "OGRETMEN-2026"
        Kontrol ((Adres $k2) -eq "/Quiz") "Doğru davet koduyla öğretmen kayıt oldu"

        $yanlisGiris = YeniOturum
        $s = Sayfa "/Account/Login" $yanlisGiris
        $g = Gonder "/Account/Login" @{ Email = "test.ogrenci@quizarena.test"; Password = "Yanlis999"; __RequestVerificationToken = (Anahtar $s.Content) } $yanlisGiris
        Kontrol ($g.Content -match "parola hatal") "Yanlış parolayla giriş yapılamıyor"

        $rolKontrol = Sayfa "/Quiz" $ogrenciA
        Kontrol ((Adres $rolKontrol) -like "/Account/AccessDenied*") "Öğrenci öğretmen sayfasına (Quizlerim) giremiyor"

        $anonim = Sayfa "/Session" (YeniOturum)
        Kontrol ((Adres $anonim) -like "/Account/Login*") "Giriş yapmayan kullanıcı giriş sayfasına yönlendiriliyor"

        # -------------------------------------------------------
        Baslik "5) Hafta 6 - Quiz oluşturma"
        $f = Sayfa "/Quiz/Create" $ogretmenT
        $yeni = Gonder "/Quiz/Create" @{ Title = "Entegrasyon Testi Quizi"; Description = "Otomatik test"; DefaultTimeLimitSeconds = 20
                                         __RequestVerificationToken = (Anahtar $f.Content) } $ogretmenT
        $quizId = (Adres $yeni).Split("/")[-1]
        Kontrol ((Adres $yeni) -like "/Quiz/Details/*") "Öğretmen yeni quiz oluşturdu (Id: $quizId)"

        $bosYayin = Gonder "/Quiz/Publish/$quizId`?publish=true" @{ __RequestVerificationToken = (Anahtar $yeni.Content) } $ogretmenT
        Kontrol ($bosYayin.Content -match "en az bir soru") "Sorusu olmayan quiz yayınlanamıyor"

        $tekSik = Sayfa "/Quiz/AddQuestion?quizId=$quizId" $ogretmenT
        $hatali = Gonder "/Quiz/AddQuestion?quizId=$quizId" @{ Text = "Tek şıklı soru"; TimeLimitSeconds = 20; Points = 1000
                    "Options[0]" = "Sadece bir şık"; CorrectIndex = 0; __RequestVerificationToken = (Anahtar $tekSik.Content) } $ogretmenT
        Kontrol ((Adres $hatali) -like "/Quiz/AddQuestion*") "Tek şıklı soru kabul edilmedi (en az 2 şık kuralı)"

        foreach ($no in 1..2) {
            $sf = Sayfa "/Quiz/AddQuestion?quizId=$quizId" $ogretmenT
            $null = Gonder "/Quiz/AddQuestion?quizId=$quizId" @{ Text = "Test sorusu $no"; TimeLimitSeconds = 20; Points = 1000
                        "Options[0]" = "A şıkkı"; "Options[1]" = "B şıkkı"; "Options[2]" = "C şıkkı"; "Options[3]" = "D şıkkı"
                        CorrectIndex = 1; __RequestVerificationToken = (Anahtar $sf.Content) } $ogretmenT
        }
        $detay = Sayfa "/Quiz/Details/$quizId" $ogretmenT
        Kontrol (($detay.Content -match "Test sorusu 1") -and ($detay.Content -match "Test sorusu 2")) "2 soru eklendi"

        $yayin = Gonder "/Quiz/Publish/$quizId`?publish=true" @{ __RequestVerificationToken = (Anahtar $detay.Content) } $ogretmenT
        Kontrol ($yayin.Content -match "Quiz yay.nland") "Quiz yayınlandı"

        $baskasi = Sayfa "/Quiz/Details/$quizId" $ogretmen
        Kontrol ((Adres $baskasi) -like "/Account/AccessDenied*" -or $baskasi.StatusCode -eq 404) "Başka öğretmen bu quizi göremiyor (sahiplik kontrolü)"

        # -------------------------------------------------------
        Baslik "6) Hafta 7 - Canlı oturum ve katılım"
        $host1 = Gonder "/Session/Create?quizId=$quizId" @{ __RequestVerificationToken = (Anahtar $yayin.Content) } $ogretmenT
        $sessionId = (Adres $host1).Split("/")[-1]
        $kod = ""
        if ($host1.Content -match 'id="join-code">([A-Z0-9]{6})<') { $kod = $matches[1] }
        Kontrol ($kod -ne "") "Oturum açıldı, katılım kodu üretildi: $kod"

        $bos = Gonder "/Session/Start/$sessionId" @{ __RequestVerificationToken = (Anahtar $host1.Content) } $ogretmenT
        Kontrol ($bos.Content -match "En az bir") "Katılımcı yokken oturum başlamıyor"

        $panel = Sayfa "/Student" $ogrenciA
        $yanlis = Gonder "/Student/Join" @{ "Join.JoinCode" = "ZZZZZZ"; "Join.Nickname" = "Ali"; __RequestVerificationToken = (Anahtar $panel.Content) } $ogrenciA
        Kontrol ($yanlis.Content -match "bulunamad") "Yanlış kodla katılınamıyor"

        $panel = Sayfa "/Student" $ogrenciA
        $oyun = Gonder "/Student/Join" @{ "Join.JoinCode" = $kod.ToLower(); "Join.Nickname" = "Ali"; __RequestVerificationToken = (Anahtar $panel.Content) } $ogrenciA
        Kontrol ($oyun.Content -match "Bekleme salonundas") "Kayıt olan öğrenci küçük harfli kodla katıldı, bekleme salonunda"

        $ogrenciB = Giris "ogrenci1@quizarena.test" "Ogrenci123!"
        $panelB = Sayfa "/Student" $ogrenciB
        $ayniAd = Gonder "/Student/Join" @{ "Join.JoinCode" = $kod; "Join.Nickname" = "ali"; __RequestVerificationToken = (Anahtar $panelB.Content) } $ogrenciB
        Kontrol ($ayniAd.Content -match "kullan.l.yor") "Aynı takma ad ikinci kez kullanılamıyor"
        $panelB = Sayfa "/Student" $ogrenciB
        $null = Gonder "/Student/Join" @{ "Join.JoinCode" = $kod; "Join.Nickname" = "Ayse"; __RequestVerificationToken = (Anahtar $panelB.Content) } $ogrenciB

        $state = (Sayfa "/Session/State/$sessionId" $ogretmenT).Content | ConvertFrom-Json
        Kontrol (($state.participants -contains "Ali") -and ($state.participants -contains "Ayse")) "Öğretmen ekranı iki katılımcıyı da görüyor"

        $yasak = Sayfa "/Session/Host/$sessionId" $ogrenciA
        Kontrol ($yasak.Content -notmatch 'id="join-code"') "Öğrenci öğretmen ekranına giremiyor"

        $digerOgretmen = Sayfa "/Session/Host/$sessionId" $ogretmen
        Kontrol ($digerOgretmen.Content -notmatch 'id="join-code"') "Başka öğretmen bu oturumu yönetemiyor"

        $h = Sayfa "/Session/Host/$sessionId" $ogretmenT
        $basla = Gonder "/Session/Start/$sessionId" @{ __RequestVerificationToken = (Anahtar $h.Content) } $ogretmenT
        Kontrol ($basla.Content -match "Soru 1 / 2") "Oturum başladı, 1. soru gösteriliyor"

        $soru = Sayfa "/Student/Play/$sessionId" $ogrenciA
        Kontrol ($soru.Content -match "Test sorusu 1") "Öğrenci ekranında 1. soru görünüyor"
        Kontrol ($soru.Content -notmatch "correct") "Öğrenci sayfasında doğru cevap bilgisi yok"

        $ogrenciC = Giris "ogrenci2@quizarena.test" "Ogrenci123!"
        $panelC = Sayfa "/Student" $ogrenciC
        $gec = Gonder "/Student/Join" @{ "Join.JoinCode" = $kod; "Join.Nickname" = "Mehmet"; __RequestVerificationToken = (Anahtar $panelC.Content) } $ogrenciC
        Kontrol ($gec.Content -match "ba.lad") "Başlamış oturuma sonradan katılınamıyor"

        $sonraki = Gonder "/Session/Next/$sessionId" @{ __RequestVerificationToken = (Anahtar $basla.Content) } $ogretmenT
        $durum = (Sayfa "/Student/PlayState/$sessionId" $ogrenciA).Content | ConvertFrom-Json
        Kontrol ($durum.currentQuestionIndex -eq 1) "Sonraki soruya geçildi, öğrencinin durumu da güncellendi"

        $bitir = Gonder "/Session/Next/$sessionId" @{ __RequestVerificationToken = (Anahtar $sonraki.Content) } $ogretmenT
        $durum = (Sayfa "/Student/PlayState/$sessionId" $ogrenciA).Content | ConvertFrom-Json
        Kontrol ($durum.status -eq "Finished") "Son sorudan sonra oturum bitti, öğrenci de 'bitti' durumunu görüyor"

        # -------------------------------------------------------
        Baslik "7) Hafta 8 - Hata düzeltmeleri ve regresyon"
        # Yeni bir oturum açıp, açık oturum varken quizi yayından kaldırmayı dene
        $d = Sayfa "/Quiz/Details/$quizId" $ogretmenT
        $host2 = Gonder "/Session/Create?quizId=$quizId" @{ __RequestVerificationToken = (Anahtar $d.Content) } $ogretmenT
        $session2 = (Adres $host2).Split("/")[-1]
        $d = Sayfa "/Quiz/Details/$quizId" $ogretmenT
        $kaldir = Gonder "/Quiz/Publish/$quizId`?publish=false" @{ __RequestVerificationToken = (Anahtar $d.Content) } $ogretmenT
        Kontrol ($kaldir.Content -match "a.ık bir oturumu var") "Düzeltme: açık oturumu olan quiz yayından kaldırılamıyor"

        $h2 = Sayfa "/Session/Host/$session2" $ogretmenT
        $null = Gonder "/Session/Cancel/$session2" @{ __RequestVerificationToken = (Anahtar $h2.Content) } $ogretmenT

        $ekle = Sayfa "/Quiz/AddQuestion?quizId=$quizId" $ogretmenT
        Kontrol ($ekle.Content -match "soruları değiştirilemez") "Regresyon (Hafta 6): oturumu olan quizin soruları kilitli"

        $d = Sayfa "/Quiz/Details/$quizId" $ogretmenT
        $sil = Gonder "/Quiz/Delete/$quizId" @{ __RequestVerificationToken = (Anahtar $d.Content) } $ogretmenT
        Kontrol ($sil.Content -match "silinemez") "Regresyon (Hafta 4/6): oturumu olan quiz silinemiyor, sonuçlar korunuyor"

        $liste = Sayfa "/Session" $ogretmenT
        Kontrol ($liste.Content -match "Bitti") "Oturumlarım listesinde biten oturum görünüyor"

        $gecmis = Sayfa "/Student" $ogrenciA
        Kontrol ($gecmis.Content -match "Entegrasyon Testi Quizi") "Öğrencinin 'Katıldığım oturumlar' listesinde oturum görünüyor"

        $ana = Sayfa "/" (YeniOturum)
        Kontrol ($ana.Content -match "v1\.2\.0") "Sayfanın altında güncel sürüm numarası görünüyor (v1.2.0)"

        # -------------------------------------------------------
        Baslik "8) Hafta 9 - Gerçek zamanlı bağlantı ve cevap verme"
        # Yeni quiz: 1. soru 20 sn, 2. soru 5 sn (süre dolunca cevap kabul edilmiyor mu diye bakacağız)
        $f = Sayfa "/Quiz/Create" $ogretmenT
        $q9 = Gonder "/Quiz/Create" @{ Title = "Hafta 9 Canli Quiz"; Description = "Otomatik test"; DefaultTimeLimitSeconds = 20
                                       __RequestVerificationToken = (Anahtar $f.Content) } $ogretmenT
        $quiz9 = (Adres $q9).Split("/")[-1]
        foreach ($sure in 20, 5) {
            $sf = Sayfa "/Quiz/AddQuestion?quizId=$quiz9" $ogretmenT
            $null = Gonder "/Quiz/AddQuestion?quizId=$quiz9" @{ Text = "Canli soru $sure sn"; TimeLimitSeconds = $sure; Points = 1000
                        "Options[0]" = "Bir"; "Options[1]" = "Iki"; "Options[2]" = "Uc"; "Options[3]" = "Dort"
                        CorrectIndex = 1; __RequestVerificationToken = (Anahtar $sf.Content) } $ogretmenT
        }
        $d = Sayfa "/Quiz/Details/$quiz9" $ogretmenT
        $y = Gonder "/Quiz/Publish/$quiz9`?publish=true" @{ __RequestVerificationToken = (Anahtar $d.Content) } $ogretmenT
        $h9 = Gonder "/Session/Create?quizId=$quiz9" @{ __RequestVerificationToken = (Anahtar $y.Content) } $ogretmenT
        $s9 = (Adres $h9).Split("/")[-1]
        $kod9 = ""
        if ($h9.Content -match 'id="join-code">([A-Z0-9]{6})<') { $kod9 = $matches[1] }
        Kontrol ($h9.Content -match "signalr.min.js" -and $h9.Content -match 'id="live-status"') "Öğretmen ekranı WebSocket (SignalR) istemcisini yüklüyor"

        # WebSocket el sıkışması (negotiate): girişsiz reddedilmeli, girişli kabul edilmeli
        $anonim = try { Cevap (Invoke-WebRequest "$url/hubs/quiz/negotiate?negotiateVersion=1" -Method Post -UseBasicParsing) } catch { [pscustomobject]@{ Content = "" } }
        Kontrol ($anonim.Content -notmatch "connectionToken") "Giriş yapmamış biri canlı bağlantı kuramıyor ([Authorize])"
        $neg = Cevap (Invoke-WebRequest "$url/hubs/quiz/negotiate?negotiateVersion=1" -Method Post -WebSession $ogretmenT -UseBasicParsing)
        Kontrol ($neg.Content -match "connectionToken" -and $neg.Content -match "WebSockets") "Giriş yapan öğretmen canlı bağlantı kurabiliyor (WebSockets destekleniyor)"

        foreach ($o in @(@{ S = $ogrenciA; Ad = "Ali" }, @{ S = $ogrenciB; Ad = "Ayse" })) {
            $pn = Sayfa "/Student" $o.S
            $null = Gonder "/Student/Join" @{ "Join.JoinCode" = $kod9; "Join.Nickname" = $o.Ad; __RequestVerificationToken = (Anahtar $pn.Content) } $o.S
        }
        $h = Sayfa "/Session/Host/$s9" $ogretmenT
        $basla9 = Gonder "/Session/Start/$s9" @{ __RequestVerificationToken = (Anahtar $h.Content) } $ogretmenT
        Kontrol ($basla9.Content -match 'id="countdown"' -and $basla9.Content -match "cevapladı") "Oturum başladı: geri sayım ve 'kaç kişi cevapladı' sayacı var"

        $oyunA = Sayfa "/Student/Play/$s9" $ogrenciA
        Kontrol ($oyunA.Content -match 'name="optionIndex"' -and $oyunA.Content -notmatch "correct") "Öğrenci şık butonlarını görüyor, sayfada doğru cevap bilgisi yok"
        $cevapA = Gonder "/Student/Answer/$s9" @{ optionIndex = 1; __RequestVerificationToken = (Anahtar $oyunA.Content) } $ogrenciA
        Kontrol ($cevapA.Content -match "Cevabın kaydedildi") "Öğrenci cevap verdi, cevap kaydedildi"
        $tekrar = Gonder "/Student/Answer/$s9" @{ optionIndex = 2; __RequestVerificationToken = (Anahtar $cevapA.Content) } $ogrenciA
        Kontrol ($tekrar.Content -match "zaten cevapladın") "Aynı soruya ikinci kez cevap verilemiyor"
        $oyunB = Sayfa "/Student/Play/$s9" $ogrenciB
        $gecersiz = Gonder "/Student/Answer/$s9" @{ optionIndex = 9; __RequestVerificationToken = (Anahtar $oyunB.Content) } $ogrenciB
        Kontrol ($gecersiz.Content -match "Geçersiz şık") "Olmayan bir şık gönderilince reddediliyor"
        $h = Sayfa "/Session/Host/$s9" $ogretmenT
        Kontrol ($h.Content -notmatch "Doğru cevap:") "Herkes cevaplamadan öğretmen ekranında doğru cevap gösterilmiyor (ekran sınıfa yansıtılıyor)"
        $null = Gonder "/Student/Answer/$s9" @{ optionIndex = 0; __RequestVerificationToken = (Anahtar $gecersiz.Content) } $ogrenciB
        $state9 = (Sayfa "/Session/State/$s9" $ogretmenT).Content | ConvertFrom-Json
        Kontrol ($state9.answeredCount -eq 2) "Yedek durum adresi (polling) cevap sayısını veriyor: 2"
        $h = Sayfa "/Session/Host/$s9" $ogretmenT
        Kontrol ($h.Content -match "Doğru cevap: B") "Herkes cevaplayınca soru kapandı, doğru cevap (B) gösterildi"

        $null = Gonder "/Session/Next/$s9" @{ __RequestVerificationToken = (Anahtar $h.Content) } $ogretmenT
        $oyunA = Sayfa "/Student/Play/$s9" $ogrenciA
        Kontrol ($oyunA.Content -match "1\. soruyu bildin") "Doğru yapan öğrenci önceki sorunun sonucunu görüyor"
        $oyunB = Sayfa "/Student/Play/$s9" $ogrenciB
        Kontrol ($oyunB.Content -match "sorun değil" -and $oyunB.Content -match "Doğru cevap: Iki") "Yanlış yapan öğrenci cesaretlendirici mesaj ve doğru cevabı görüyor"

        Yaz "       (5 saniyelik sorunun süresinin dolması bekleniyor...)"
        Start-Sleep -Seconds 8
        $gec = Gonder "/Student/Answer/$s9" @{ optionIndex = 1; __RequestVerificationToken = (Anahtar $oyunA.Content) } $ogrenciA
        Kontrol ($gec.Content -match "Süre doldu") "Süre bittikten sonra gelen cevap kabul edilmiyor (süre sunucuda ölçülüyor)"

        # Hız sınırı: 10 saniyede 10'dan fazla cevap isteği 429 hatası almalı
        $kodlar = @()
        foreach ($i in 1..12) {
            try {
                $r = Invoke-WebRequest "$url/Student/Answer/$s9" -Method Post -Body @{ optionIndex = 0; __RequestVerificationToken = (Anahtar $oyunB.Content) } `
                        -WebSession $ogrenciB -UseBasicParsing -ErrorAction Stop
                $kodlar += [int]$r.StatusCode
            } catch {
                if ($_.Exception.Response) { $kodlar += [int]$_.Exception.Response.StatusCode } else { $kodlar += 0 }
            }
        }
        Kontrol ($kodlar -contains 429) "Hız sınırı (rate limit) çalışıyor: çok hızlı istek gönderen 429 alıyor"
        Start-Sleep -Seconds 10   # sayaç sıfırlansın

        # -------------------------------------------------------
        Baslik "9) Hafta 10 - Yapay zekâ ile otomatik soru üretimi (demo modu)"
        $f = Sayfa "/Quiz/Create" $ogretmenT
        $q10 = Gonder "/Quiz/Create" @{ Title = "Hafta 10 AI Quizi"; Description = "Otomatik test"; DefaultTimeLimitSeconds = 20
                                        __RequestVerificationToken = (Anahtar $f.Content) } $ogretmenT
        $quiz10 = (Adres $q10).Split("/")[-1]
        Kontrol ($q10.Content -match "AI ile soru") "Quiz sayfasında 'AI ile soru üret' butonu var"
        $ai = Sayfa "/Ai/Generate?quizId=$quiz10" $ogretmenT
        Kontrol ($ai.Content -match "Demo modu") "Test sırasında API anahtarı kullanılmıyor, demo modu açıkça yazıyor (şeffaflık)"
        $bosKonu = Gonder "/Ai/Generate" @{ QuizId = $quiz10; Topic = "a"; GradeLevel = 3; Difficulty = "Kolay"; Count = 50
                                             __RequestVerificationToken = (Anahtar $ai.Content) } $ogretmenT
        Kontrol ($bosKonu.Content -match "3-100 karakter" -and $bosKonu.Content -match "1-10 soru") "Geçersiz konu ve soru sayısı reddedildi"
        $uret = Gonder "/Ai/Generate" @{ QuizId = $quiz10; Topic = "Çarpım tablosu"; GradeLevel = 3; Difficulty = "Kolay"; Count = 4
                                          __RequestVerificationToken = (Anahtar $ai.Content) } $ogretmenT
        Kontrol ($uret.Content -match "6 soru geldi" -and $uret.Content -match "4 tanesi kontrollerden geçti") "Yapay zekâdan 6 soru geldi, 4'ü kontrollerden geçti"
        Kontrol ($uret.Content -match "birden fazla doğru şık" -and $uret.Content -match "boş şık var") "Hatalı AI çıktısı (çift doğru şık, boş şık) nedeniyle elendi"
        $detay10 = Sayfa "/Quiz/Details/$quiz10" $ogretmenT
        Kontrol ($detay10.Content -notmatch "kaçtır") "Üretilen sorular öğretmen onaylamadan quize eklenmedi"

        # Önizlemedeki ilk 2 soruyu seç ve ekle (sayfadaki gizli alanlardan formu kur)
        $form = @{ QuizId = $quiz10; TimeLimitSeconds = 20; __RequestVerificationToken = (Anahtar $uret.Content) }
        foreach ($m in [regex]::Matches($uret.Content, 'name="(Questions\[\d+\]\.(?:Text|CorrectIndex|Options\[\d+\]))" value="([^"]*)"')) {
            $form[$m.Groups[1].Value] = $m.Groups[2].Value
        }
        $form["Questions[0].Selected"] = "true"
        $form["Questions[1].Selected"] = "true"
        $ekle10 = Gonder "/Ai/AddSelected" $form $ogretmenT
        Kontrol ($ekle10.Content -match "2 soru quize eklendi" -and ([regex]::Matches($ekle10.Content, "kaçtır")).Count -eq 2) "Öğretmenin seçtiği 2 soru quize eklendi (diğerleri eklenmedi)"

        $baskaAi = Sayfa "/Ai/Generate?quizId=$quiz10" $ogretmen
        Kontrol ($baskaAi.Content -notmatch "Soruları üret") "Başka öğretmen bu quiz için soru üretemiyor (sahiplik kontrolü)"

        # -------------------------------------------------------
        Baslik "10) Hafta 11 - Süre bonuslu puan, lider tablosu ve güç kartları"
        # Hafta 9 bölümündeki oturum bitti; yeni oturum: 3 soru (4 şıklı, 4 şıklı, 2 şıklı)
        $f = Sayfa "/Quiz/Create" $ogretmenT
        $q11 = Gonder "/Quiz/Create" @{ Title = "Hafta 11 Puan Quizi"; Description = "Otomatik test"; DefaultTimeLimitSeconds = 20
                                        __RequestVerificationToken = (Anahtar $f.Content) } $ogretmenT
        $quiz11 = (Adres $q11).Split("/")[-1]
        foreach ($sikSayisi in 4, 4, 2) {
            $sf = Sayfa "/Quiz/AddQuestion?quizId=$quiz11" $ogretmenT
            $form = @{ Text = "Puan sorusu ($sikSayisi şık) $(Get-Random)"; TimeLimitSeconds = 20; Points = 1000; CorrectIndex = 1
                       __RequestVerificationToken = (Anahtar $sf.Content) }
            foreach ($i in 0..($sikSayisi - 1)) { $form["Options[$i]"] = "Sik $i" }
            $null = Gonder "/Quiz/AddQuestion?quizId=$quiz11" $form $ogretmenT
        }
        $d = Sayfa "/Quiz/Details/$quiz11" $ogretmenT
        $y = Gonder "/Quiz/Publish/$quiz11`?publish=true" @{ __RequestVerificationToken = (Anahtar $d.Content) } $ogretmenT
        $h11 = Gonder "/Session/Create?quizId=$quiz11" @{ __RequestVerificationToken = (Anahtar $y.Content) } $ogretmenT
        $s11 = (Adres $h11).Split("/")[-1]
        $kod11 = ""
        if ($h11.Content -match 'id="join-code">([A-Z0-9]{6})<') { $kod11 = $matches[1] }
        foreach ($o in @(@{ S = $ogrenciA; Ad = "Ali" }, @{ S = $ogrenciB; Ad = "Ayse" })) {
            $pn = Sayfa "/Student" $o.S
            $null = Gonder "/Student/Join" @{ "Join.JoinCode" = $kod11; "Join.Nickname" = $o.Ad; __RequestVerificationToken = (Anahtar $pn.Content) } $o.S
        }
        $h = Sayfa "/Session/Host/$s11" $ogretmenT
        $basla11 = Gonder "/Session/Start/$s11" @{ __RequestVerificationToken = (Anahtar $h.Content) } $ogretmenT
        Kontrol ($basla11.Content -match "Lider tablosu") "Öğretmen ekranında lider tablosu var"

        # Soru 1: Ali 2x kartı kullanıp hemen doğru cevaplar, Ayse 3 sn bekleyip doğru cevaplar
        $oyunA = Sayfa "/Student/Play/$s11" $ogrenciA
        Kontrol ($oyunA.Content -match 'id="power-cards"' -and $oyunA.Content -match "2x Puan" -and $oyunA.Content -match "50:50") "Öğrenci 3 güç kartını görüyor"
        $kart = Gonder "/Student/UsePowerCard/$s11" @{ cardType = 1; __RequestVerificationToken = (Anahtar $oyunA.Content) } $ogrenciA
        Kontrol ($kart.Content -match "2x Puan aktif") "2x Puan kartı kullanıldı"
        $ikinciKart = Gonder "/Student/UsePowerCard/$s11" @{ cardType = 3; __RequestVerificationToken = (Anahtar $kart.Content) } $ogrenciA
        Kontrol ($ikinciKart.Content -match "Bu soruda zaten bir kart") "Aynı soruda ikinci kart kullanılamıyor"
        $uydurma = Gonder "/Student/UsePowerCard/$s11" @{ cardType = 7; __RequestVerificationToken = (Anahtar $kart.Content) } $ogrenciA
        Kontrol ($uydurma.Content -match "Böyle bir güç kartı yok") "Olmayan kart türü reddedildi"
        $cevapA = Gonder "/Student/Answer/$s11" @{ optionIndex = 1; __RequestVerificationToken = (Anahtar $kart.Content) } $ogrenciA
        Kontrol ($cevapA.Content -match 'id="my-score">0<') "Soru açıkken öğrencinin puanı gizli (doğru cevap anlaşılmasın)"
        $sonraKart = Gonder "/Student/UsePowerCard/$s11" @{ cardType = 2; __RequestVerificationToken = (Anahtar $cevapA.Content) } $ogrenciA
        Kontrol ($sonraKart.Content -match "Cevap verdikten sonra") "Cevap verdikten sonra kart kullanılamıyor"
        Start-Sleep -Seconds 3
        $oyunB = Sayfa "/Student/Play/$s11" $ogrenciB
        $null = Gonder "/Student/Answer/$s11" @{ optionIndex = 1; __RequestVerificationToken = (Anahtar $oyunB.Content) } $ogrenciB

        $h = Sayfa "/Session/Host/$s11" $ogretmenT
        $puanlar = @{}
        foreach ($m in [regex]::Matches($h.Content, 'lb-name">([^<]+)</span>\s*<span class="lb-score">(\d+)')) { $puanlar[$m.Groups[1].Value] = [int]$m.Groups[2].Value }
        Yaz "       Puanlar: Ali = $($puanlar['Ali']), Ayse = $($puanlar['Ayse'])"
        Kontrol ($puanlar['Ali'] -ge 1900 -and $puanlar['Ali'] -le 2000) "Süre bonusu + 2x: hemen cevaplayan Ali yaklaşık 2000 puan aldı"
        Kontrol ($puanlar['Ayse'] -ge 800 -and $puanlar['Ayse'] -le 950) "Süre bonusu: 3 sn bekleyen Ayse daha az puan aldı (yaklaşık 875)"
        Kontrol ($h.Content -match 'lb-name">Ali</span>' -and $h.Content.IndexOf('lb-name">Ali') -lt $h.Content.IndexOf('lb-name">Ayse')) "Lider tablosunda Ali birinci"
        $lb = (Sayfa "/Student/Leaderboard/$s11" $ogrenciB).Content | ConvertFrom-Json
        Kontrol ($lb.myRank -eq 2 -and $lb.top[0].nickname -eq "Ali") "Öğrencinin lider tablosu (JSON): Ayse 2. sırada"

        # Soru 2: Ayse 50:50 kullanır
        $null = Gonder "/Session/Next/$s11" @{ __RequestVerificationToken = (Anahtar $h.Content) } $ogretmenT
        $oyunA = Sayfa "/Student/Play/$s11" $ogrenciA
        Kontrol ($oyunA.Content -match "hız bonusu" -and $oyunA.Content -match "2x kartıyla") "Öğrenci puanının dökümünü görüyor (doğru cevap + hız bonusu, 2x)"
        $oyunB = Sayfa "/Student/Play/$s11" $ogrenciB
        $elli = Gonder "/Student/UsePowerCard/$s11" @{ cardType = 2; __RequestVerificationToken = (Anahtar $oyunB.Content) } $ogrenciB
        $elenen = @([regex]::Matches($elli.Content, 'value="(\d)"[^>]*?class="[^"]*eliminated') | ForEach-Object { $_.Groups[1].Value })
        Kontrol ($elenen.Count -eq 2 -and $elenen -notcontains "1") "50:50: iki yanlış şık elendi, doğru şık duruyor"
        $elenmis = Gonder "/Student/Answer/$s11" @{ optionIndex = $elenen[0]; __RequestVerificationToken = (Anahtar $elli.Content) } $ogrenciB
        Kontrol ($elenmis.Content -match "50:50 kartıyla elendi") "Elenen şık seçilemiyor"
        $ekSure = Gonder "/Student/UsePowerCard/$s11" @{ cardType = 3; __RequestVerificationToken = (Anahtar $oyunA.Content) } $ogrenciA
        $kalan = 0
        if ($ekSure.Content -match 'id="countdown">(\d+)<') { $kalan = [int]$matches[1] }
        Kontrol ($kalan -gt 20) "+10 sn kartı: öğrencinin kalan süresi 20'den fazla ($kalan sn)"

        # Soru 3 (2 şıklı): 50:50 olmaz; aynı kart ikinci kez olmaz
        $h = Sayfa "/Session/Host/$s11" $ogretmenT
        $null = Gonder "/Session/Next/$s11" @{ __RequestVerificationToken = (Anahtar $h.Content) } $ogretmenT
        $oyunA = Sayfa "/Student/Play/$s11" $ogrenciA
        $iki = Gonder "/Student/UsePowerCard/$s11" @{ cardType = 2; __RequestVerificationToken = (Anahtar $oyunA.Content) } $ogrenciA
        Kontrol ($iki.Content -match "en az 3 şıklı") "2 şıklı soruda 50:50 kullanılamıyor"
        $tekrar2x = Gonder "/Student/UsePowerCard/$s11" @{ cardType = 1; __RequestVerificationToken = (Anahtar $iki.Content) } $ogrenciA
        Kontrol ($tekrar2x.Content -match "zaten kullandın") "Aynı kart bir oturumda ikinci kez kullanılamıyor"

        $h = Sayfa "/Session/Host/$s11" $ogretmenT
        $null = Gonder "/Session/Finish/$s11" @{ __RequestVerificationToken = (Anahtar $h.Content) } $ogretmenT
        $son = Sayfa "/Session/Host/$s11" $ogretmenT
        Kontrol ($son.Content -match "podium" -and $son.Content -match "Herkese tebrikler") "Oturum bitince kürsü (ilk 3) gösteriliyor"
        $sonA = Sayfa "/Student/Play/$s11" $ogrenciA
        Kontrol ($sonA.Content -match "1\.</strong> oldun") "Öğrenci oturum sonunda kaçıncı olduğunu görüyor"

        # -------------------------------------------------------
        Baslik "11) Hafta 12 - Sonuç analizi ve rapor"
        # Hafta 11 bölümündeki oturum: 3 soru, 2 öğrenci; 1. soruyu ikisi de bildi, 2. ve 3. soru boş kaldı
        Kontrol ($son.Content -match "Sonuç raporunu aç") "Bitmiş oturum ekranında 'Sonuç raporu' bağlantısı var"
        $rapor = Sayfa "/Session/Report/$s11" $ogretmenT
        Kontrol ($rapor.Content -match "Sonuç raporu" -and $rapor.Content -match 'id="question-table"' -and $rapor.Content -match 'id="student-table"') "Rapor sayfası açılıyor (özet, grafikler, soru ve öğrenci tabloları)"
        Kontrol ($rapor.Content -match 'id="class-success">%33<') "Sınıf başarısı doğru hesaplandı: 6 cevaptan 2 doğru = %33 (boşlar dahil)"
        Kontrol ($rapor.Content -match 'id="hardest-question">2<') "En zor soru doğru bulundu (2. soru, doğru oranı %0)"
        Kontrol ($rapor.Content -match "boş kaldı") "Eksik veri (boş cevaplar) raporda belirtiliyor"
        $csv = Invoke-WebRequest "$url/Session/ExportStudents/$s11" -WebSession $ogretmenT -UseBasicParsing
        $csvBayt = $csv.RawContentStream.ToArray()
        $csvMetin = [System.Text.Encoding]::UTF8.GetString($csvBayt)
        Kontrol ($csvBayt[0] -eq 0xEF -and $csvBayt[1] -eq 0xBB -and $csvMetin -match "Sıra;Takma ad;Puan" -and $csvMetin -match "Ali") "Öğrenci sonuçları CSV olarak indiriliyor (Excel için UTF-8 BOM, ; ayraçlı)"
        $csv2 = Invoke-WebRequest "$url/Session/ExportQuestions/$s11" -WebSession $ogretmenT -UseBasicParsing
        $csv2Metin = [System.Text.Encoding]::UTF8.GetString($csv2.RawContentStream.ToArray())
        Kontrol ($csv2Metin -match "Zorluk" -and $csv2Metin -match "Zor") "Soru analizi CSV olarak indiriliyor"
        $ogrRapor = Sayfa "/Session/Report/$s11" $ogrenciA
        Kontrol ($ogrRapor.Content -notmatch 'id="student-table"') "Öğrenci raporu açamıyor (sadece oturumun öğretmeni)"
        $sonA = Sayfa "/Student/Play/$s11" $ogrenciA
        Kontrol ($sonA.Content -match "3 sorudan" -and $sonA.Content -match "tanesini bildin") "Öğrenci oturum sonunda kendi özetini görüyor"
        $demoRapor = Sayfa "/Session/Report/1" $ogretmen
        Kontrol ($demoRapor.Content -match "Kısa yorum") "Örnek (DEMO01) oturumun raporu açılıyor"

        # -------------------------------------------------------
        Baslik "12) Hafta 14 - Dağıtım hazırlığı ve erişilebilirlik"
        $saglik = Invoke-WebRequest "$url/saglik" -UseBasicParsing
        Kontrol ($saglik.StatusCode -eq 200 -and $saglik.Content -match "Healthy") "Sağlık kontrolü (/saglik) 'Healthy' dönüyor"
        Kontrol ($saglik.Headers["X-Content-Type-Options"] -eq "nosniff" -and $saglik.Headers["X-Frame-Options"] -eq "DENY") "Güvenlik başlıkları ekleniyor (nosniff, X-Frame-Options)"
        $anaSayfa = Cevap (Invoke-WebRequest "$url/" -UseBasicParsing)
        Kontrol ($anaSayfa.Content -match 'class="skip-link"' -and $anaSayfa.Content -match 'id="icerik"') "'İçeriğe geç' bağlantısı var (klavye kullanıcıları için)"
        Kontrol ($anaSayfa.Content -notmatch "fonts.googleapis.com" -and $anaSayfa.Content -match "lib/nunito/nunito.css") "Yazı tipi kendi sunucumuzdan geliyor (internetsiz çalışır, üçüncü tarafa istek yok)"
        $font = Invoke-WebRequest "$url/lib/nunito/nunito-latin-ext-700-normal.woff2" -UseBasicParsing
        Kontrol ($font.StatusCode -eq 200) "Türkçe harfli yazı tipi dosyası sunuluyor"

        # -------------------------------------------------------
        Baslik "13) Hafta 15 - Final: bütün ekranlar birlikte"
        # Her rolün bütün ana sayfaları açılıyor mu, hepsinde final sürüm yazıyor mu?
        $sayfalar = @(
            @{ Ad = "Ziyaretçi"; Oturum = (YeniOturum); Adresler = @("/", "/Account/Login", "/Account/Register") },
            @{ Ad = "Öğretmen";  Oturum = $ogretmen;    Adresler = @("/Quiz", "/Quiz/Create", "/Session", "/Session/Report/1") },
            @{ Ad = "Öğrenci";   Oturum = $ogrenciA;    Adresler = @("/", "/Student") }
        )
        foreach ($grup in $sayfalar) {
            $sorunlu = @()
            foreach ($a in $grup.Adresler) {
                $c = Sayfa $a $grup.Oturum
                if ($c.StatusCode -ne 200 -or $c.Content -notmatch "v1\.2\.0") { $sorunlu += "$a ($($c.StatusCode))" }
            }
            Kontrol ($sorunlu.Count -eq 0) "$($grup.Ad): $($grup.Adresler.Count) ana sayfanın hepsi açılıyor ve v1.2.0 gösteriyor $($sorunlu -join ', ')"
        }
        $yok = Sayfa "/boyle-bir-sayfa-yok" (YeniOturum)
        Kontrol ($yok.StatusCode -eq 404) "Olmayan adres düzgün 404 sayfasına gidiyor"

        # -------------------------------------------------------
        Baslik "14) v1.1 - Kahoot'tan esinlenen etkinlikler (Doğru/Yanlış, Anket, cevap serisi)"
        $demoQuizler = Sayfa "/Quiz" $ogretmen
        Kontrol ($demoQuizler.Content -match "Karışık Etkinlikler") "Örnek veride yeni soru türlerini gösteren 'Karışık Etkinlikler' quizi var"

        $f = Sayfa "/Quiz/Create" $ogretmenT
        $q14 = Gonder "/Quiz/Create" @{ Title = "v1.1 Etkinlik Quizi"; Description = "Otomatik test"; DefaultTimeLimitSeconds = 20
                                        __RequestVerificationToken = (Anahtar $f.Content) } $ogretmenT
        $quiz14 = (Adres $q14).Split("/")[-1]
        Kontrol ($q14.Content -match 'id="add-true-false"' -and $q14.Content -match 'id="add-poll"') "Quiz sayfasında '+ Doğru / Yanlış' ve '+ Anket' butonları var"

        $tfForm = Sayfa "/Quiz/AddQuestion?quizId=$quiz14&type=1" $ogretmenT
        Kontrol ($tfForm.Content -match 'value="Doğru"' -and $tfForm.Content -match 'value="Yanlış"' -and $tfForm.Content -match 'type-choice active') "Doğru/Yanlış formu şıkları hazır getiriyor"

        # Formdaki şık metinleri değiştirilmiş olsa bile sunucu "Doğru" / "Yanlış" yapıyor
        $tf = Gonder "/Quiz/AddQuestion?quizId=$quiz14" @{ Type = 1; Text = "Güneş bir yıldızdır."; TimeLimitSeconds = 20; Points = 1000
                    "Options[0]" = "HILE"; "Options[1]" = "Baska"; "Options[2]" = "Fazla sik"; CorrectIndex = 0
                    __RequestVerificationToken = (Anahtar $tfForm.Content) } $ogretmenT
        Kontrol ($tf.Content -match "Doğru / Yanlış" -and $tf.Content -notmatch "HILE" -and $tf.Content -notmatch "Fazla sik") "Doğru/Yanlış sorusu eklendi; şıklar sunucuda 'Doğru' ve 'Yanlış' yapıldı"

        $f = Sayfa "/Quiz/AddQuestion?quizId=$quiz14&type=1" $ogretmenT
        $tfBos = Gonder "/Quiz/AddQuestion?quizId=$quiz14" @{ Type = 1; Text = "Seçimsiz cümle"; TimeLimitSeconds = 20; Points = 1000
                    "Options[0]" = "Doğru"; "Options[1]" = "Yanlış"; __RequestVerificationToken = (Anahtar $f.Content) } $ogretmenT
        Kontrol ($tfBos.Content -match "doğru mu yanlış mı olduğunu seçmelisiniz") "Doğru/Yanlış sorusunda cevap seçilmezse kaydedilmiyor"

        $f = Sayfa "/Quiz/AddQuestion?quizId=$quiz14&type=2" $ogretmenT
        Kontrol ($f.Content -match 'id="poll-points-hint"' -and $f.Content -match 'id="option-rows" class="no-correct"') "Anket formu: puan 0, doğru cevap işareti yok"
        # Formdan "doğru" ve puan gelse bile anket puansız ve doğrusuz kaydediliyor
        $anket = Gonder "/Quiz/AddQuestion?quizId=$quiz14" @{ Type = 2; Text = "En sevdiğin hayvan hangisi?"; TimeLimitSeconds = 20; Points = 1000
                    "Options[0]" = "Kedi"; "Options[1]" = "Köpek"; "Options[2]" = "Kuş"; CorrectIndex = 1
                    __RequestVerificationToken = (Anahtar $f.Content) } $ogretmenT
        Kontrol ($anket.Content -match "📊 Anket" -and $anket.Content -match "puansız") "Anket sorusu eklendi (puansız, doğru cevap yok)"

        $f = Sayfa "/Quiz/AddQuestion?quizId=$quiz14" $ogretmenT
        $uydurma = Gonder "/Quiz/AddQuestion?quizId=$quiz14" @{ Type = 7; Text = "Uydurma tür"; TimeLimitSeconds = 20; Points = 1000
                    "Options[0]" = "A"; "Options[1]" = "B"; CorrectIndex = 0; __RequestVerificationToken = (Anahtar $f.Content) } $ogretmenT
        Kontrol ($uydurma.Content -match "Geçersiz soru türü") "Uydurma soru türü (7) reddediliyor"

        $f = Sayfa "/Quiz/AddQuestion?quizId=$quiz14" $ogretmenT
        $null = Gonder "/Quiz/AddQuestion?quizId=$quiz14" @{ Text = "2 + 2 kaçtır?"; TimeLimitSeconds = 20; Points = 1000
                    "Options[0]" = "3"; "Options[1]" = "4"; CorrectIndex = 1; __RequestVerificationToken = (Anahtar $f.Content) } $ogretmenT

        # Oturum: 1) Doğru/Yanlış  2) Anket  3) Çoktan seçmeli
        $d = Sayfa "/Quiz/Details/$quiz14" $ogretmenT
        $y = Gonder "/Quiz/Publish/$quiz14`?publish=true" @{ __RequestVerificationToken = (Anahtar $d.Content) } $ogretmenT
        $h14 = Gonder "/Session/Create?quizId=$quiz14" @{ __RequestVerificationToken = (Anahtar $y.Content) } $ogretmenT
        $s14 = (Adres $h14).Split("/")[-1]
        $kod14 = ""
        if ($h14.Content -match 'id="join-code">([A-Z0-9]{6})<') { $kod14 = $matches[1] }
        foreach ($o in @(@{ S = $ogrenciA; Ad = "Ali" }, @{ S = $ogrenciB; Ad = "Ayse" })) {
            $pn = Sayfa "/Student" $o.S
            $null = Gonder "/Student/Join" @{ "Join.JoinCode" = $kod14; "Join.Nickname" = $o.Ad; __RequestVerificationToken = (Anahtar $pn.Content) } $o.S
        }
        # Hız sınırı (10 sn'de 10 cevap isteği) önceki bölümlerin isteklerini de sayıyor;
        # hızlı bilgisayarda 429 almamak için sayacın sıfırlanmasını bekle.
        Start-Sleep -Seconds 11
        $h = Sayfa "/Session/Host/$s14" $ogretmenT
        $null = Gonder "/Session/Start/$s14" @{ __RequestVerificationToken = (Anahtar $h.Content) } $ogretmenT

        $oyunA = Sayfa "/Student/Play/$s14" $ogrenciA
        Kontrol ($oyunA.Content -match 'id="question-type"' -and $oyunA.Content -match "Doğru mu, yanlış mı" -and $oyunA.Content -notmatch "IsCorrect") "Öğrenci Doğru/Yanlış sorusunu görüyor (doğru cevap bilgisi yok)"
        $null = Gonder "/Student/Answer/$s14" @{ optionIndex = 0; __RequestVerificationToken = (Anahtar $oyunA.Content) } $ogrenciA
        $oyunB = Sayfa "/Student/Play/$s14" $ogrenciB
        $null = Gonder "/Student/Answer/$s14" @{ optionIndex = 1; __RequestVerificationToken = (Anahtar $oyunB.Content) } $ogrenciB

        $h = Sayfa "/Session/Host/$s14" $ogretmenT
        $null = Gonder "/Session/Next/$s14" @{ __RequestVerificationToken = (Anahtar $h.Content) } $ogretmenT
        $oyunA = Sayfa "/Student/Play/$s14" $ogrenciA
        Kontrol ($oyunA.Content -match "Anket: doğru cevap yok" -and $oyunA.Content -notmatch 'id="power-cards"') "Ankette öğrenciye 'doğru cevap yok' yazıyor, güç kartı gösterilmiyor"
        $puanOnce = -1
        if ($oyunA.Content -match 'id="my-score">(\d+)<') { $puanOnce = [int]$matches[1] }
        $kart = Gonder "/Student/UsePowerCard/$s14" @{ cardType = 1; __RequestVerificationToken = (Anahtar $oyunA.Content) } $ogrenciA
        Kontrol ($kart.Content -match "Anket sorularında puan olmadığı için") "Ankette güç kartı (2x) sunucuda da reddediliyor"
        $null = Gonder "/Student/Answer/$s14" @{ optionIndex = 1; __RequestVerificationToken = (Anahtar $kart.Content) } $ogrenciA
        $oyunB = Sayfa "/Student/Play/$s14" $ogrenciB
        $null = Gonder "/Student/Answer/$s14" @{ optionIndex = 1; __RequestVerificationToken = (Anahtar $oyunB.Content) } $ogrenciB
        $hAnket = Sayfa "/Session/Host/$s14" $ogretmenT
        Kontrol ($hAnket.Content -match 'id="poll-closed"' -and $hAnket.Content -notmatch "Doğru cevap: ") "Öğretmen ekranında anket kapanınca 'doğru cevap' değil dağılım gösteriliyor"

        $null = Gonder "/Session/Next/$s14" @{ __RequestVerificationToken = (Anahtar $hAnket.Content) } $ogretmenT
        $oyunA = Sayfa "/Student/Play/$s14" $ogrenciA
        Kontrol ($oyunA.Content -match "bir anketti" -and $oyunA.Content -match "Senin seçimin: Köpek") "Anket sonrası öğrenciye puansız teşekkür mesajı ve kendi seçimi gösteriliyor"
        $puanSonra = -2
        if ($oyunA.Content -match 'id="my-score">(\d+)<') { $puanSonra = [int]$matches[1] }
        Kontrol ($puanOnce -gt 0 -and $puanOnce -eq $puanSonra) "Anket öğrencinin puanını değiştirmedi ($puanOnce -> $puanSonra)"
        $null = Gonder "/Student/Answer/$s14" @{ optionIndex = 1; __RequestVerificationToken = (Anahtar $oyunA.Content) } $ogrenciA
        $oyunB = Sayfa "/Student/Play/$s14" $ogrenciB
        $null = Gonder "/Student/Answer/$s14" @{ optionIndex = 1; __RequestVerificationToken = (Anahtar $oyunB.Content) } $ogrenciB
        $lb = Invoke-RestMethod "$url/Student/Leaderboard/$s14" -WebSession $ogrenciA
        $aliSatir = $lb.top | Where-Object { $_.nickname -eq "Ali" }
        Kontrol ($aliSatir.streak -eq 2) "Lider tablosunda Ali'nin serisi 🔥2 (anket seriyi bozmadı)"

        $h = Sayfa "/Session/Host/$s14" $ogretmenT
        $null = Gonder "/Session/Next/$s14" @{ __RequestVerificationToken = (Anahtar $h.Content) } $ogretmenT
        $sonA = Sayfa "/Student/Play/$s14" $ogrenciA
        Kontrol ($sonA.Content -match "2 soru üst üste doğru" -and $sonA.Content -match 'id="best-streak"') "Öğrenci 🔥 cevap serisini ve en uzun serisini görüyor"
        Kontrol ($sonA.Content -match "2 sorudan" -and $sonA.Content -match "tanesini bildin") "Özette anket sayılmıyor (2 puanlı sorudan)"
        $sonB = Sayfa "/Student/Play/$s14" $ogrenciB
        Kontrol ($sonB.Content -notmatch 'id="best-streak"') "Serisi olmayan öğrenciye seri mesajı gösterilmiyor (kimse kötü hissetmesin)"
        $rapor14 = Sayfa "/Session/Report/$s14" $ogretmenT
        Kontrol ($rapor14.Content -match 'id="poll-results"' -and $rapor14.Content -match "Köpek" -and $rapor14.Content -match "2 kişi \(%100\)") "Raporda anket sonuçları ayrı bölümde (Köpek: 2 kişi, %100)"
        Kontrol ($rapor14.Content -match 'id="class-success">%75<') "Sınıf başarısına anket katılmıyor: 4 cevaptan 3 doğru = %75"

        # -------------------------------------------------------
        Baslik "15) v1.2 - Çeşitlilik: bilgi kartı, yazılı cevap, resimli soru, takım modu, rozetler"
        $oneri = Invoke-RestMethod "$url/Student/SuggestNickname" -WebSession $ogrenciA
        Kontrol ($oneri.nickname.Length -ge 2 -and $oneri.nickname.Length -le 20 -and $oneri.nickname -match " ") "Takma ad önerici çocuk dostu bir ad veriyor ($($oneri.nickname))"
        $demoQuizler = Sayfa "/Quiz" $ogretmen
        $ornekResim = Invoke-WebRequest "$url/img/ornek/sekiller.png" -UseBasicParsing
        Kontrol ($demoQuizler.Content -match "Karışık Etkinlikler 2" -and $ornekResim.StatusCode -eq 200) "Örnek veride v1.2 quizi ve örnek soru resmi var"

        $f = Sayfa "/Quiz/Create" $ogretmenT
        $q15 = Gonder "/Quiz/Create" @{ Title = "v1.2 Cesitlilik Quizi"; Description = "Otomatik test"; DefaultTimeLimitSeconds = 20
                                        __RequestVerificationToken = (Anahtar $f.Content) } $ogretmenT
        $quiz15 = (Adres $q15).Split("/")[-1]
        Kontrol ($q15.Content -match 'id="add-typed"' -and $q15.Content -match 'id="add-info"') "Quiz sayfasında '+ Yazılı cevap' ve '+ Bilgi kartı' kısayolları var"

        # 1) Bilgi kartı: formdan şık ve puan gelse bile puansız, şıksız kaydedilir
        $f = Sayfa "/Quiz/AddQuestion?quizId=$quiz15&type=3" $ogretmenT
        $bilgi = Gonder "/Quiz/AddQuestion?quizId=$quiz15" @{ Type = 3; Text = "Başkent, bir ülkenin yönetim merkezidir."; TimeLimitSeconds = 10; Points = 1000
                    "Options[0]" = "Fazla"; "Options[1]" = "Sik"; __RequestVerificationToken = (Anahtar $f.Content) } $ogretmenT
        Kontrol ($bilgi.Content -match "📖 Bilgi kartı" -and $bilgi.Content -notmatch ">Fazla<") "Bilgi kartı eklendi (şıksız, puansız)"

        # 2) Yazılı cevap: iki kabul edilen cevap
        $f = Sayfa "/Quiz/AddQuestion?quizId=$quiz15&type=4" $ogretmenT
        Kontrol ($f.Content -match 'id="options-title">Kabul edilen cevaplar') "Yazılı cevap formunda şıklar 'Kabul edilen cevaplar' oluyor"
        $yazili = Gonder "/Quiz/AddQuestion?quizId=$quiz15" @{ Type = 4; Text = "Türkiye'nin başkenti neresidir?"; TimeLimitSeconds = 20; Points = 1000
                    "Options[0]" = "Ankara"; "Options[1]" = "Ankara şehri"; __RequestVerificationToken = (Anahtar $f.Content) } $ogretmenT
        Kontrol ($yazili.Content -match "Kabul edilen cevaplar:</strong> Ankara · Ankara şehri") "Yazılı cevap sorusu iki kabul edilen cevapla eklendi"

        # 3) Resimli soru: gerçek PNG kabul, sahte "PNG" (aslında metin) ve uydurma resim adresi red
        $png = Join-Path $env:TEMP ("qa-resim-" + [guid]::NewGuid().ToString("N") + ".png")
        [System.IO.File]::WriteAllBytes($png, [Convert]::FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNk+M9QDwADhgGAWjR9awAAAABJRU5ErkJggg=="))
        $sahte = Join-Path $env:TEMP ("qa-sahte-" + [guid]::NewGuid().ToString("N") + ".png")
        Set-Content -Path $sahte -Value "<script>alert(1)</script>" -Encoding ASCII
        $f = Sayfa "/Quiz/AddQuestion?quizId=$quiz15" $ogretmenT
        $alanlar = @{ Text = "Resimde kaç kare var?"; TimeLimitSeconds = 20; Points = 1000; "Options[0]" = "1"; "Options[1]" = "2"; CorrectIndex = 1
                      __RequestVerificationToken = (Anahtar $f.Content) }
        $sahteCevap = GonderDosyali "/Quiz/AddQuestion?quizId=$quiz15" $alanlar "Image" $sahte $ogretmenT
        Kontrol ($sahteCevap.Content -match "Sadece PNG, JPG, GIF ya da WEBP") "Adı .png olan ama resim olmayan dosya reddediliyor (ilk baytlara bakılıyor)"
        $f = Sayfa "/Quiz/AddQuestion?quizId=$quiz15" $ogretmenT
        $uydurma = Gonder "/Quiz/AddQuestion?quizId=$quiz15" @{ Text = "Uydurma resim"; TimeLimitSeconds = 20; Points = 1000; "Options[0]" = "1"; "Options[1]" = "2"
                    CorrectIndex = 1; ImagePath = "/../../appsettings.json"; __RequestVerificationToken = (Anahtar $f.Content) } $ogretmenT
        Kontrol ($uydurma.Content -match "Geçersiz resim") "Formdan uydurma resim adresi gönderilemiyor"
        $f = Sayfa "/Quiz/AddQuestion?quizId=$quiz15" $ogretmenT
        $alanlar.__RequestVerificationToken = (Anahtar $f.Content)
        $resimli = GonderDosyali "/Quiz/AddQuestion?quizId=$quiz15" $alanlar "Image" $png $ogretmenT
        # Not: Windows PowerShell 5.1'deki HttpClient yönlendirmeyi her zaman takip etmiyor,
        # bu yüzden sonucu yükleme cevabından değil, quiz detay sayfasından okuyoruz.
        $detay = Sayfa "/Quiz/Details/$quiz15" $ogretmenT
        $resimYolu = ""
        if ($detay.Content -match 'src="(/uploads/sorular/[a-f0-9]{32}\.png)"') { $resimYolu = $matches[1] }
        $resimIstek = if ($resimYolu) { Invoke-WebRequest "$url$resimYolu" -UseBasicParsing } else { $null }
        Kontrol ($resimYolu -ne "" -and $resimIstek.StatusCode -eq 200) "Gerçek PNG yüklendi, rastgele adla kaydedildi ve açılıyor ($resimYolu)"
        Remove-Item $png, $sahte -ErrorAction SilentlyContinue

        # Oturum + takım modu
        $d = Sayfa "/Quiz/Details/$quiz15" $ogretmenT
        $y = Gonder "/Quiz/Publish/$quiz15`?publish=true" @{ __RequestVerificationToken = (Anahtar $d.Content) } $ogretmenT
        $h15 = Gonder "/Session/Create?quizId=$quiz15" @{ __RequestVerificationToken = (Anahtar $y.Content) } $ogretmenT
        $s15 = (Adres $h15).Split("/")[-1]
        $kod15 = ""
        if ($h15.Content -match 'id="join-code">([A-Z0-9]{6})<') { $kod15 = $matches[1] }
        Kontrol ($h15.Content -match 'id="team-form"') "Bekleme salonunda takım modu seçimi var"
        $tk = Gonder "/Session/SetTeams/$s15" @{ teamCount = 5; __RequestVerificationToken = (Anahtar $h15.Content) } $ogretmenT
        Kontrol ($tk.Content -match "Takım sayısı 2, 3 ya da 4") "Geçersiz takım sayısı (5) reddediliyor"
        $tk = Gonder "/Session/SetTeams/$s15" @{ teamCount = 2; __RequestVerificationToken = (Anahtar $tk.Content) } $ogretmenT
        foreach ($o in @(@{ S = $ogrenciA; Ad = "Ali" }, @{ S = $ogrenciB; Ad = "Ayse" }, @{ S = $ogrenciC; Ad = "Mehmet" })) {
            $pn = Sayfa "/Student" $o.S
            $null = Gonder "/Student/Join" @{ "Join.JoinCode" = $kod15; "Join.Nickname" = $o.Ad; __RequestVerificationToken = (Anahtar $pn.Content) } $o.S
        }
        $h = Sayfa "/Session/Host/$s15" $ogretmenT
        Kontrol ($h.Content -match "Kırmızı Takım:</strong> Ali, Mehmet" -and $h.Content -match "Mavi Takım:</strong> Ayse") "Öğrenciler katılım sırasına göre dengeli dağıtıldı (Kırmızı: Ali, Mehmet · Mavi: Ayse)"
        $bekle = Sayfa "/Student/Play/$s15" $ogrenciB
        # Emoji (🔵) Razor'da &#x1F535; diye kodlanıyor; eski .NET Framework bunu her zaman çözmüyor, o yüzden ikonu atlıyoruz
        Kontrol ($bekle.Content -match "Takımın: .{0,12}Mavi Takım") "Öğrenci bekleme salonunda takımını görüyor"

        Start-Sleep -Seconds 11 # hız sınırı sayacı sıfırlansın (önceki bölümler)
        $null = Gonder "/Session/Start/$s15" @{ __RequestVerificationToken = (Anahtar $h.Content) } $ogretmenT
        # Soru 1: bilgi kartı
        $oyunA = Sayfa "/Student/Play/$s15" $ogrenciA
        Kontrol ($oyunA.Content -match 'id="info-card-note"' -and $oyunA.Content -notmatch 'id="answer-form"') "Bilgi kartında öğrenciye cevap formu yok, sadece bilgi"
        $bilgiCevap = Gonder "/Student/Answer/$s15" @{ optionIndex = 0; __RequestVerificationToken = (Anahtar $oyunA.Content) } $ogrenciA
        Kontrol ($bilgiCevap.Content -match "bilgi kartı, cevap gerekmiyor") "Bilgi kartına sunucu da cevap kabul etmiyor"

        # Soru 2: yazılı cevap
        $h = Sayfa "/Session/Host/$s15" $ogretmenT
        $null = Gonder "/Session/Next/$s15" @{ __RequestVerificationToken = (Anahtar $h.Content) } $ogretmenT
        $oyunA = Sayfa "/Student/Play/$s15" $ogrenciA
        Kontrol ($oyunA.Content -match 'id="typed-answer"' -and $oyunA.Content -notmatch "Ankara") "Yazılı cevapta öğrenciye cevap kutusu geliyor, kabul edilen cevap (Ankara) sayfada YOK"
        $elli = Gonder "/Student/UsePowerCard/$s15" @{ cardType = 2; __RequestVerificationToken = (Anahtar $oyunA.Content) } $ogrenciA
        Kontrol ($elli.Content -match "yazılı cevap sorularında kullanılamaz") "Yazılı cevapta 50:50 kartı reddediliyor"
        $sik = Gonder "/Student/Answer/$s15" @{ optionIndex = 0; __RequestVerificationToken = (Anahtar $elli.Content) } $ogrenciA
        Kontrol ($sik.Content -match "cevabı yazarak vermelisin") "Yazılı cevap sorusuna şıkla cevap verilemiyor"
        $null = Gonder "/Student/AnswerText/$s15" @{ answerText = "  ANKARA! "; __RequestVerificationToken = (Anahtar $sik.Content) } $ogrenciA
        $oyunB = Sayfa "/Student/Play/$s15" $ogrenciB
        $null = Gonder "/Student/AnswerText/$s15" @{ answerText = "İzmir"; __RequestVerificationToken = (Anahtar $oyunB.Content) } $ogrenciB
        $oyunC = Sayfa "/Student/Play/$s15" $ogrenciC
        $null = Gonder "/Student/AnswerText/$s15" @{ answerText = "ankara şehri"; __RequestVerificationToken = (Anahtar $oyunC.Content) } $ogrenciC
        $hY = Sayfa "/Session/Host/$s15" $ogretmenT
        Kontrol ($hY.Content -match 'id="typed-closed"' -and $hY.Content -match "Kabul edilen cevap: Ankara / Ankara şehri" -and $hY.Content -match "✗ İzmir") "Soru kapanınca öğretmen kabul edilen cevapları ve sınıfın yazdıklarını görüyor"

        # Soru 3: resimli çoktan seçmeli
        $null = Gonder "/Session/Next/$s15" @{ __RequestVerificationToken = (Anahtar $hY.Content) } $ogretmenT
        $oyunA = Sayfa "/Student/Play/$s15" $ogrenciA
        Kontrol ($oyunA.Content -match 'id="question-image"' -and $oyunA.Content -match "5 soru üst üste|soruyu bildin") "Resimli soru öğrenciye resmiyle geliyor; '  ANKARA! ' doğru sayıldı"
        $oyunB = Sayfa "/Student/Play/$s15" $ogrenciB
        Kontrol ($oyunB.Content -match "Senin cevabın: İzmir" -and $oyunB.Content -match "Doğru cevap: Ankara / Ankara şehri") "Yanlış yazan öğrenci kendi cevabını ve doğru cevabı görüyor"
        foreach ($o in @($ogrenciA, $ogrenciB, $ogrenciC)) {
            $sayfa = Sayfa "/Student/Play/$s15" $o
            $null = Gonder "/Student/Answer/$s15" @{ optionIndex = 1; __RequestVerificationToken = (Anahtar $sayfa.Content) } $o
        }
        $h = Sayfa "/Session/Host/$s15" $ogretmenT
        $null = Gonder "/Session/Next/$s15" @{ __RequestVerificationToken = (Anahtar $h.Content) } $ogretmenT

        # Oturum sonu: rozetler, takımlar, rapor
        $sonA = Sayfa "/Student/Play/$s15" $ogrenciA
        Kontrol ($sonA.Content -match 'id="my-badges"' -and $sonA.Content -match "Tam İsabet") "Hepsini bilen öğrenci 'Tam İsabet' rozetini görüyor"
        $sonB = Sayfa "/Student/Play/$s15" $ogrenciB
        Kontrol ($sonB.Content -match "Hiç Pes Etmedi") "Yanlış yapan ama hiç boş bırakmayan öğrenci de rozet alıyor (Hiç Pes Etmedi)"
        $hSon = Sayfa "/Session/Host/$s15" $ogretmenT
        Kontrol ($hSon.Content -match 'id="badge-winners"' -and $hSon.Content -match "Takım Ruhu") "Öğretmen ekranında rozet kazananlar ve takım rozeti var"
        $rapor15 = Sayfa "/Session/Report/$s15" $ogretmenT
        Kontrol ($rapor15.Content -match 'id="team-results"' -and $rapor15.Content -match 'id="class-success">%83<') "Raporda takımlar var; bilgi kartı hesaba girmiyor: 6 cevaptan 5 doğru = %83"
    }
}
catch {
    Yaz "[HATA] Beklenmeyen hata: $($_.Exception.Message)"
    Yaz "       Yer: $(($_.ScriptStackTrace -split "`n" | Select-Object -First 2) -join ' <- ')"
    $script:hata++
}
finally {
    # Siteyi kapat ve geçici veritabanını sil
    if ($site) { & taskkill /PID $site.Id /T /F 2>&1 | Out-Null }
    Start-Sleep -Seconds 1
    Remove-Item "$testDb*" -ErrorAction SilentlyContinue
    $env:ConnectionStrings__Default = $null
    $env:QUIZARENA_AI_API_KEY = $aiAnahtari
}

Yaz ""
Yaz "Geçici test veritabanı silindi; gerçek veritabanına dokunulmadı."
if ($script:hata -eq 0) { Yaz "SONUÇ: TÜM KONTROLLER BAŞARILI ($($script:basarili) kontrol)" }
else { Yaz "SONUÇ: $($script:hata) kontrol başarısız, $($script:basarili) kontrol başarılı" }

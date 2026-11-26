# Uçtan uca entegrasyon testi (Hafta 8'de yazıldı, her hafta yeni kontroller ekleniyor)
#
# Kullanıcı + veritabanı + çekirdek modüllerin birlikte çalıştığını otomatik dener.
# GERÇEK veritabanına (quizarena.db) DOKUNMAZ: test için geçici, boş bir veritabanı açar,
# sonunda onu siler. Bu yüzden istediğin kadar çalıştırabilirsin.
#
# Akış:  Hafta 4 veritabanı -> Hafta 5 kayıt/giriş/rol -> Hafta 6 quiz oluşturma
#        -> Hafta 7 canlı oturum -> Hafta 8 hata düzeltmeleri ve regresyon kontrolleri
#        -> Hafta 9 gerçek zamanlı bağlantı ve cevap verme -> Hafta 10 yapay zekâ ile soru üretimi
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
        Kontrol ($ana.Content -match "v0\.10\.0") "Sayfanın altında sürüm numarası görünüyor (v0.10.0)"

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
                        -WebSession $ogrenciB -UseBasicParsing -MaximumRedirection 0 -ErrorAction Stop
                $kodlar += [int]$r.StatusCode
            } catch {
                if ($_.Exception.Response) { $kodlar += [int]$_.Exception.Response.StatusCode } else { $kodlar += 302 }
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
    }
}
catch {
    Yaz "[HATA] Beklenmeyen hata: $($_.Exception.Message)"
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

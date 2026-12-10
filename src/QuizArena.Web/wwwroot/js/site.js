// QuizArena - küçük arayüz yardımcıları

document.addEventListener("DOMContentLoaded", () => {
    // Silme gibi geri alınamaz işlemlerde onay iste: <form data-confirm="Emin misiniz?">
    document.querySelectorAll("form[data-confirm]").forEach(form => {
        form.addEventListener("submit", e => {
            if (!window.confirm(form.dataset.confirm)) e.preventDefault();
        });
    });

    // Soru formu: "Şık ekle" butonu gizli şık satırlarını sırayla açar
    const addBtn = document.getElementById("add-option");
    if (addBtn) {
        const updateButton = () => {
            const hidden = document.querySelectorAll(".option-row.is-hidden");
            addBtn.disabled = hidden.length === 0;
        };
        addBtn.addEventListener("click", () => {
            const next = document.querySelector(".option-row.is-hidden");
            if (next) {
                next.classList.remove("is-hidden");
                next.querySelector("input[type=text]")?.focus();
            }
            updateButton();
        });
        updateButton();
    }

    // Kayıt formu: rol "Öğretmen" seçilince davet kodu alanını göster
    const roleSelect = document.getElementById("Role");
    const inviteGroup = document.getElementById("invite-code-group");
    if (roleSelect && inviteGroup) {
        const toggle = () => inviteGroup.classList.toggle("d-none", roleSelect.value !== "Teacher");
        roleSelect.addEventListener("change", toggle);
        toggle();
    }
});

// ===== Hafta 7: Canlı oturum ekranları =====

// Oturum ekranı 3 saniyede bir sunucuya "durum ne?" diye soruyor.
// Durum (bekliyor/aktif/bitti) ya da soru değiştiyse sayfayı yeniliyor.
// Hafta 9: Asıl yol artık WebSocket (connectToSession). Bu fonksiyon yedek olarak duruyor:
// WebSocket hiç açılamazsa ya da bağlantı tamamen koparsa bununla devam ediliyor.
function startStatePolling(stateUrl, currentStatus, currentQuestionIndex, onUpdate) {
    return setInterval(function () {
        checkStateOnce(stateUrl, currentStatus, currentQuestionIndex, onUpdate);
    }, 3000);
}

// Sunucuya bir kez "durum ne?" diye sorar, değiştiyse sayfayı yeniler
async function checkStateOnce(stateUrl, currentStatus, currentQuestionIndex, onUpdate) {
    try {
        const response = await fetch(stateUrl, { cache: "no-store" });
        if (!response.ok) return;

        const data = await response.json(); // gelen JSON'u nesneye çeviriyoruz

        if (data.status !== currentStatus || data.currentQuestionIndex !== currentQuestionIndex) {
            location.reload();
            return;
        }

        if (onUpdate) onUpdate(data);
    } catch (e) {
        // Bağlantı anlık koptuysa bir sonraki denemeyi bekle
    }
}

// ===== Hafta 9: Gerçek zamanlı bağlantı (SignalR / WebSocket) =====
//
// options = {
//   sessionId: 5,
//   stateUrl: "/Session/State/5",        // yedek (polling) adresi
//   status: "Active", questionIndex: 0,  // sayfanın açıldığı andaki durum
//   events: { ParticipantsChanged: function (data) {...}, ... },
//   onPollUpdate: function (data) {...}  // polling cevabı gelince
// }
function connectToSession(options) {
    let pollingTimer = null;

    // Yedek plan: 3 saniyede bir sor (Hafta 7'deki yöntem)
    function startPolling() {
        if (pollingTimer === null) {
            setLiveStatus("polling");
            pollingTimer = startStatePolling(options.stateUrl, options.status, options.questionIndex, options.onPollUpdate);
        }
    }

    // signalr.min.js yüklenemediyse (ör. eski tarayıcı) direkt yedek plana geç
    if (!window.signalR) {
        startPolling();
        return;
    }

    const connection = new signalR.HubConnectionBuilder()
        .withUrl("/hubs/quiz")
        // Bağlantı koparsa 0, 2, 5, 10 ve 20 saniye sonra tekrar dener
        .withAutomaticReconnect([0, 2000, 5000, 10000, 20000])
        .build();

    // Sunucu 30 sn boyunca hiç cevap vermezse bağlantıyı kopmuş say (zaman aşımı)
    connection.serverTimeoutInMilliseconds = 30000;

    // Oturum başladı / soru değişti / bitti -> sayfayı yenile, yeni hali sunucudan gelsin
    connection.on("StateChanged", function () {
        location.reload();
    });

    // Sayfaya özel olaylar (katılımcı listesi, cevap sayısı ...)
    Object.keys(options.events || {}).forEach(function (name) {
        connection.on(name, options.events[name]);
    });

    // Bağlantı koptu, kendi kendine yeniden bağlanmaya çalışıyor
    connection.onreconnecting(function () {
        setLiveStatus("reconnecting");
    });

    // Yeniden bağlandı. Koptuğu sırada bir olay kaçırmış olabilir, o yüzden
    // gruba tekrar katılıp durumu bir kez sunucudan kontrol ediyoruz.
    connection.onreconnected(async function () {
        try {
            await connection.invoke("JoinSession", options.sessionId);
            setLiveStatus("live");
        } catch (e) {
            startPolling();
        }
        checkStateOnce(options.stateUrl, options.status, options.questionIndex, options.onPollUpdate);
    });

    // Bütün denemeler başarısız oldu, bağlantı tamamen kapandı -> yedek plan
    connection.onclose(function () {
        startPolling();
    });

    // İlk bağlantı
    (async function () {
        try {
            setLiveStatus("connecting");
            await connection.start();
            await connection.invoke("JoinSession", options.sessionId);
            setLiveStatus("live");
        } catch (e) {
            console.warn("Canlı bağlantı kurulamadı, yedek yönteme geçiliyor.", e);
            startPolling();
        }
    })();

    return connection;
}

// Ekrandaki bağlantı durumu rozetini günceller (id="live-status")
function setLiveStatus(state) {
    const badge = document.getElementById("live-status");
    if (!badge) return;

    const states = {
        connecting:   { text: "Bağlanıyor…", css: "bg-secondary" },
        live:         { text: "● Canlı", css: "bg-success" },
        reconnecting: { text: "Bağlantı koptu, yeniden bağlanıyor…", css: "bg-warning text-dark" },
        polling:      { text: "Yedek mod (3 sn'de bir yenileniyor)", css: "bg-secondary" }
    };
    const s = states[state];
    badge.className = "badge live-status " + s.css;
    badge.textContent = s.text;
}

// Geri sayım: her saniye ekrandaki sayıyı bir azaltır, sıfırda onEnd çalışır
function startCountdown(elementId, seconds, onEnd) {
    const el = document.getElementById(elementId);
    if (!el) return;

    let left = seconds;
    el.textContent = left;
    if (left <= 0) {
        if (onEnd) onEnd();
        return;
    }

    const timer = setInterval(function () {
        left--;
        el.textContent = Math.max(left, 0);
        if (left <= 5) el.classList.add("text-danger");
        if (left <= 0) {
            clearInterval(timer);
            if (onEnd) onEnd();
        }
    }, 1000);
}

// Öğretmen ekranındaki katılımcı listesini günceller
function updateParticipantList(names) {
    const list = document.getElementById("participant-list");
    const count = document.getElementById("participant-count");
    const empty = document.getElementById("no-participants");
    if (!list) return;

    list.innerHTML = "";
    names.forEach(function (name) {
        const li = document.createElement("li");
        li.textContent = name; // textContent: isimdeki HTML kodu çalışmasın (XSS önlemi)
        list.appendChild(li);
    });

    if (count) count.textContent = names.length;
    if (empty) empty.classList.toggle("d-none", names.length > 0);
}

// ===== Hafta 11: Lider tablosu =====

// Sunucudan güncel lider tablosunu (JSON) alıp ekrana çizer
async function refreshLeaderboard(url, myNickname) {
    try {
        const response = await fetch(url, { cache: "no-store" });
        if (!response.ok) return;
        const data = await response.json(); // { myRank, myScore, top: [ {rank, nickname, score} ] }

        renderLeaderboard(data.top, myNickname);
        if (data.teams) renderTeams(data.teams); // v1.2
        const rank = document.getElementById("my-rank");
        if (rank) rank.textContent = data.myRank;
        const score = document.getElementById("my-score");
        if (score) score.textContent = data.myScore;
    } catch (e) {
        // Olmazsa sorun değil, sonraki soruda sayfa zaten yenilenecek
    }
}

// Lider tablosu satırlarını yeniden oluşturur (id="leaderboard-list")
function renderLeaderboard(rows, myNickname) {
    const list = document.getElementById("leaderboard-list");
    if (!list) return;

    const medals = { 1: "🥇", 2: "🥈", 3: "🥉" };
    list.innerHTML = "";
    rows.forEach(function (row) {
        const li = document.createElement("li");
        if (row.nickname === myNickname) li.className = "me";

        const rank = document.createElement("span");
        rank.className = "lb-rank";
        rank.textContent = medals[row.rank] || (row.rank + ".");
        const name = document.createElement("span");
        name.className = "lb-name";
        name.textContent = (row.team ? row.team + " " : "") + row.nickname; // textContent: XSS önlemi; v1.2 takım rengi
        const score = document.createElement("span");
        score.className = "lb-score";
        score.textContent = row.score;

        li.append(rank, name);
        // v1.1: üst üste en az 2 doğru varsa 🔥 seri rozeti (sadece gösterim, puanı etkilemez)
        if (row.streak >= 2) {
            const streak = document.createElement("span");
            streak.className = "lb-streak";
            streak.title = row.streak + " soru üst üste doğru";
            streak.textContent = "🔥" + row.streak;
            li.append(streak);
        }
        li.append(score);
        list.appendChild(li);
    });
}

// v1.2: Takım tablosunu yeniden çizer (id="team-list")
function renderTeams(teams) {
    const list = document.getElementById("team-list");
    if (!list || teams.length === 0) return;
    list.innerHTML = "";
    teams.forEach(function (team) {
        const li = document.createElement("li");
        li.className = "team-" + team.teamNo;
        const rank = document.createElement("span");
        rank.className = "lb-rank";
        rank.textContent = team.rank + ".";
        const name = document.createElement("span");
        name.className = "lb-name";
        name.textContent = team.icon + " " + team.name + " (" + team.members + " kişi)";
        const score = document.createElement("span");
        score.className = "lb-score";
        score.textContent = team.score;
        li.append(rank, name, score);
        list.appendChild(li);
    });
}

// ===== Hafta 14: Klavyeyle cevap verme (erişilebilirlik ve hız) =====
// 1, 2, 3 ... ya da A, B, C ... tuşuna basınca o şıkkın butonuna basılmış gibi olur.
function enableAnswerKeys(formId) {
    const form = document.getElementById(formId);
    if (!form) return;

    document.addEventListener("keydown", function (e) {
        // Bir kutuya yazı yazılıyorsa ya da Ctrl/Alt basılıysa karışma
        if (e.ctrlKey || e.altKey || e.metaKey) return;
        const tag = (e.target.tagName || "").toLowerCase();
        if (tag === "input" || tag === "textarea" || tag === "select") return;

        let index = -1;
        if (e.key >= "1" && e.key <= "6") index = parseInt(e.key, 10) - 1;
        const letter = (e.key || "").toUpperCase();
        if ("ABCDEF".includes(letter) && letter.length === 1) index = "ABCDEF".indexOf(letter);
        if (index < 0) return;

        const button = form.querySelector('button[data-key="' + (index + 1) + '"]');
        if (button && !button.disabled) {
            e.preventDefault();
            button.click();
        }
    });
}

// ===== v1.1: Soru türü formu (Çoktan seçmeli / Doğru-Yanlış / Anket; v1.2: Yazılı cevap / Bilgi kartı) =====
// Kullanıcıya kolaylık: türe göre şıkları ve puan kutusunu düzenler.
// Asıl kurallar sunucuda (QuestionTypeRules.Prepare + QuizValidator); burası sadece görünüm.
// Türler: "0" çoktan seçmeli, "1" doğru/yanlış, "2" anket, "3" bilgi kartı, "4" yazılı cevap
function setupQuestionTypeForm(trueText, falseText) {
    const choices = document.querySelectorAll('#type-choices input[name="Type"]');
    if (choices.length === 0) return;
    const rows = Array.from(document.querySelectorAll("#option-rows .option-row"));
    const rowBox = document.getElementById("option-rows");
    const addBtn = document.getElementById("add-option");
    const points = document.getElementById("Points");
    const pollHint = document.getElementById("poll-points-hint");
    const optionsHint = document.getElementById("options-hint");
    const optionsTitle = document.getElementById("options-title");
    const optionsSection = document.getElementById("options-section");
    const letters = "ABCDEF";
    let lastPoints = points && points.value !== "0" ? points.value : "1000";

    function apply(type) {
        const textInputs = rows.map(r => r.querySelector("input[type=text]"));
        // Önceki türün kilitlerini kaldır
        textInputs.forEach(function (input) { input.readOnly = false; });
        if (points) points.readOnly = false;
        rowBox.classList.remove("no-correct");
        optionsSection.classList.remove("d-none");
        if (addBtn) { addBtn.classList.remove("d-none"); addBtn.textContent = type === "4" ? "+ Cevap ekle" : "+ Şık ekle"; }
        if (pollHint) pollHint.classList.add("d-none");
        optionsTitle.textContent = type === "4" ? "Kabul edilen cevaplar" : "Şıklar";
        rows.forEach(function (row, i) {
            row.querySelector(".swatch").textContent = type === "4" ? String(i + 1) : letters[i];
            row.querySelector("input[type=text]").placeholder = type === "4" ? "Kabul edilen cevap " + (i + 1) : "Şık " + letters[i];
        });

        if (type === "1") { // Doğru / Yanlış
            textInputs[0].value = trueText;
            textInputs[1].value = falseText;
            textInputs[0].readOnly = true;
            textInputs[1].readOnly = true;
            rows.forEach(function (row, i) {
                row.classList.toggle("is-hidden", i >= 2);
                if (i >= 2) row.querySelector("input[type=text]").value = "";
            });
            if (addBtn) addBtn.classList.add("d-none");
            optionsHint.textContent = "(cümle doğruysa 'Doğru'yu, yanlışsa 'Yanlış'ı işaretle)";
        } else {
            // Doğru/Yanlış'tan geliyorsa hazır metinleri temizle, en az 4 kutu görünsün (yazılı cevapta 2)
            if (textInputs[0].value === trueText && textInputs[1].value === falseText) {
                textInputs[0].value = "";
                textInputs[1].value = "";
            }
            const minRows = type === "4" ? 2 : 4;
            rows.forEach(function (row, i) { if (i < minRows) row.classList.remove("is-hidden"); });
            if (type === "2" || type === "3") { // Anket ya da Bilgi kartı: puansız
                if (points) {
                    if (points.value !== "0") lastPoints = points.value;
                    points.value = "0";
                    points.readOnly = true;
                }
                if (pollHint) {
                    pollHint.textContent = type === "3" ? "Bilgi kartı puansızdır." : "Anket puansızdır.";
                    pollHint.classList.remove("d-none");
                }
            }
            if (type === "2") {
                rowBox.classList.add("no-correct");
                rows.forEach(function (row) { row.querySelector("input[type=radio]").checked = false; });
                optionsHint.textContent = "(2-6 şık, doğru cevap yok)";
            } else if (type === "3") {
                optionsSection.classList.add("d-none"); // bilgi kartında şık yok
            } else if (type === "4") {
                rowBox.classList.add("no-correct"); // yazılı cevapta yazılan her cevap doğru
                optionsHint.textContent = "(öğrencinin yazabileceği doğru cevaplar; büyük/küçük harf ve noktalama fark etmez)";
            } else {
                optionsHint.textContent = "(2-6 şık, tek doğru cevap)";
            }
        }
        // Puansız türden çıkınca eski puanı geri koy
        if (type !== "2" && type !== "3" && points && points.value === "0") points.value = lastPoints;

        const textLabel = document.getElementById("text-label");
        if (textLabel) textLabel.textContent = type === "3" ? "Bilgi kartı metni" : "Soru";
        const timeLabel = document.getElementById("time-label");
        if (timeLabel) timeLabel.textContent = type === "3" ? "Gösterim süresi (sn)" : "Süre (sn)";

        document.querySelectorAll("#type-choices .type-choice").forEach(function (label) {
            label.classList.toggle("active", label.querySelector("input").value === type);
        });
    }

    choices.forEach(function (radio) {
        radio.addEventListener("change", function () { apply(radio.value); });
    });
}

// ===== v1.2: Takma ad önerici (katılım formundaki 🎲 butonu) =====
function setupNicknameSuggest(buttonId, inputId, url) {
    const button = document.getElementById(buttonId);
    const input = document.getElementById(inputId);
    if (!button || !input) return;
    button.addEventListener("click", async function () {
        try {
            const response = await fetch(url, { cache: "no-store" });
            if (!response.ok) return;
            const data = await response.json();
            input.value = data.nickname;
            input.focus();
        } catch (e) {
            // olmazsa öğrenci kendisi yazar
        }
    });
}

using Microsoft.EntityFrameworkCore;
using QuizArena.Business.Analysis;
using QuizArena.Business.Common;
using QuizArena.Business.Dtos;
using QuizArena.Business.Scoring;
using QuizArena.Business.Validation;
using QuizArena.Data.Repositories;
using QuizArena.Entities;
using QuizArena.Entities.Enums;

namespace QuizArena.Business.Services;

// Canlı Oturum ve Katılım modülü (Hafta 7)
// Oturumun durumu: Waiting (bekleme salonu) -> Active (sorular soruluyor) -> Finished (bitti)
// Hafta 9: Öğrencinin cevap vermesi, soru süresi ve "soru kapandı mı" kontrolleri eklendi.
// Hafta 11: Süre bonuslu puan (ScoreCalculator), lider tablosu (LeaderboardBuilder) ve güç kartları.
// Hafta 12: Bitmiş oturumun sonuç raporu (SessionReportBuilder).
public class SessionService
{
    private readonly ISessionRepository _sessionRepository;
    private readonly IQuizRepository _quizRepository;

    public SessionService(ISessionRepository sessionRepository, IQuizRepository quizRepository)
    {
        _sessionRepository = sessionRepository;
        _quizRepository = quizRepository;
    }

    // ==================== ÖĞRETMEN ====================

    public async Task<List<SessionListDto>> GetTeacherSessionsAsync(int teacherId)
    {
        var sessions = await _sessionRepository.GetByHostAsync(teacherId);

        var list = new List<SessionListDto>();
        foreach (var s in sessions)
        {
            list.Add(new SessionListDto
            {
                Id = s.Id,
                QuizTitle = s.Quiz.Title,
                JoinCode = s.JoinCode,
                Status = s.Status,
                ParticipantCount = s.Participants.Count,
                CreatedAt = s.CreatedAt
            });
        }
        return list;
    }

    // Yayındaki bir quiz için oturum açar ve katılım kodu üretir
    public async Task<Result<int>> CreateAsync(int quizId, int teacherId)
    {
        var quiz = await _quizRepository.GetWithQuestionsAsync(quizId);
        if (quiz == null)
            return Result<int>.Fail("Quiz bulunamadı.", ErrorType.NotFound);
        if (quiz.TeacherId != teacherId)
            return Result<int>.Fail("Bu quiz size ait değil.", ErrorType.Forbidden);

        // Kural: sadece yayındaki ve sorusu olan quizle oturum açılabilir
        if (!quiz.IsPublished)
            return Result<int>.Fail("Oturum açmak için önce quizi yayınlamalısınız.");
        if (quiz.Questions.Count == 0)
            return Result<int>.Fail("Soru içermeyen quizle oturum açılamaz.");

        // Kural: aynı quiz için zaten bitmemiş bir oturum varsa yenisini açma, ona yönlendir
        var openSession = await _sessionRepository.GetOpenSessionForQuizAsync(quizId);
        if (openSession != null)
            return Result<int>.Ok(openSession.Id);

        var session = new QuizSession
        {
            QuizId = quizId,
            HostId = teacherId,
            JoinCode = await CreateUniqueJoinCodeAsync(),
            Status = SessionStatus.Waiting,
            CurrentQuestionIndex = -1
        };

        await _sessionRepository.AddAsync(session);
        await _sessionRepository.SaveAsync();
        return Result<int>.Ok(session.Id);
    }

    public async Task<Result<SessionHostDto>> GetHostViewAsync(int sessionId, int teacherId)
    {
        var session = await _sessionRepository.GetWithDetailsAsync(sessionId);
        var check = CheckHost(session, teacherId);
        if (!check.Success)
            return Result<SessionHostDto>.Fail(check.Errors[0], check.ErrorType);

        var dto = new SessionHostDto
        {
            Id = session!.Id,
            QuizId = session.QuizId,
            QuizTitle = session.Quiz.Title,
            JoinCode = session.JoinCode,
            Status = session.Status,
            CurrentQuestionIndex = session.CurrentQuestionIndex,
            QuestionCount = session.Quiz.Questions.Count,
            CurrentQuestion = GetCurrentQuestion(session),
            AnsweredCount = CountAnswersForCurrentQuestion(session),
            CreatedAt = session.CreatedAt,
            StartedAt = session.StartedAt,
            EndedAt = session.EndedAt,
            TeamCount = session.TeamCount // v1.2
        };

        foreach (var p in session.Participants.OrderBy(p => p.JoinedAt))
        {
            dto.Participants.Add(new ParticipantDto
            {
                Id = p.Id,
                Nickname = p.Nickname,
                JoinedAt = p.JoinedAt,
                TotalScore = p.TotalScore,
                TeamNo = p.TeamNo // v1.2
            });
        }

        // Hafta 9: Soru kapandıysa (süre bitti ya da herkes cevapladı) doğru cevabı ve
        // hangi şıkkı kaç kişinin seçtiğini göster. Kapanmadan göstermiyorum çünkü bu ekran
        // sınıfa yansıtılıyor, öğrenciler cevabı görmesin.
        var question = GetCurrentQuestionEntity(session);
        int? hiddenQuestionId = null;
        if (question != null)
        {
            dto.IsQuestionClosed = IsQuestionClosed(session, question);
            if (!dto.IsQuestionClosed)
            {
                // Hafta 11: Soru açıkken bu sorunun puanları lider tablosunda gizli
                hiddenQuestionId = question.Id;
                double left = GetCloseLimitSeconds(session, question) - GetElapsedSeconds(session);
                dto.CloseInSeconds = Math.Max(0, (int)Math.Ceiling(left));
            }
            else if (question.Type == QuestionType.TypeAnswer)
            {
                // v1.2: Yazılı cevap kapandı: kabul edilen cevaplar ve sınıfın en çok yazdıkları
                var answers = GetAnswersForQuestion(session, question.Id);
                dto.AcceptedAnswers = question.Options.OrderBy(o => o.OrderNo).Select(o => o.Text).ToList();
                dto.TopTypedAnswers = answers
                    .Where(a => !string.IsNullOrWhiteSpace(a.AnswerText))
                    .GroupBy(a => QuestionTypeRules.NormalizeTyped(a.AnswerText))
                    .Select(g => new TypedAnswerStatDto { Text = g.First().AnswerText!.Trim(), Count = g.Count(), IsCorrect = g.First().IsCorrect })
                    .OrderByDescending(x => x.Count).Take(5).ToList();
            }
            else if (question.Type != QuestionType.InfoCard)
            {
                var options = question.Options.OrderBy(o => o.OrderNo).ToList();
                var answers = GetAnswersForQuestion(session, question.Id);
                for (int i = 0; i < options.Count; i++)
                {
                    if (options[i].IsCorrect)
                        dto.CorrectOptionIndex = i;
                    dto.OptionCounts.Add(answers.Count(a => a.SelectedOptionId == options[i].Id));
                }
            }
        }

        // Hafta 11: Lider tablosu (öğretmen ekranında canlı gösteriliyor)
        dto.Leaderboard = LeaderboardBuilder.Build(session, hiddenQuestionId);
        // v1.2: Takım tablosu (aynı gizleme kuralıyla)
        dto.Teams = TeamRules.Build(session, dto.Leaderboard);
        // v1.2: Oturum bitince rozetler
        if (session.Status == SessionStatus.Finished)
        {
            var report = SessionReportBuilder.Build(session);
            foreach (var badge in BadgeCalculator.All)
            {
                var names = report.Students.Where(s => s.Badges.Any(b => b.Code == badge.Code)).Select(s => s.Nickname).ToList();
                if (names.Count > 0)
                    dto.BadgeWinners.Add(new BadgeWinnerDto { Badge = badge, Nicknames = names });
            }
        }

        return Result<SessionHostDto>.Ok(dto);
    }

    // Bekleme salonundan oturumu başlatır, ilk soruya geçer
    public async Task<Result> StartAsync(int sessionId, int teacherId)
    {
        var session = await _sessionRepository.GetWithDetailsAsync(sessionId);
        var check = CheckHost(session, teacherId);
        if (!check.Success)
            return check;

        if (session!.Status != SessionStatus.Waiting)
            return Result.Fail("Bu oturum zaten başlamış ya da bitmiş.");

        // Kural: en az bir katılımcı olmadan başlatılamaz
        if (session.Participants.Count == 0)
            return Result.Fail("Oturumu başlatmak için en az bir öğrencinin katılması gerekir.");

        session.Status = SessionStatus.Active;
        session.CurrentQuestionIndex = 0;
        session.StartedAt = DateTime.UtcNow;
        session.QuestionStartedAt = DateTime.UtcNow; // Hafta 9: ilk sorunun süresi başladı

        await _sessionRepository.SaveAsync();
        return Result.Ok();
    }

    // Sonraki soruya geçer; son sorudaysa oturumu bitirir
    public async Task<Result> NextQuestionAsync(int sessionId, int teacherId)
    {
        var session = await _sessionRepository.GetWithDetailsAsync(sessionId);
        var check = CheckHost(session, teacherId);
        if (!check.Success)
            return check;

        if (session!.Status != SessionStatus.Active)
            return Result.Fail("Sadece devam eden bir oturumda soru değiştirilebilir.");

        int lastIndex = session.Quiz.Questions.Count - 1;
        if (session.CurrentQuestionIndex < lastIndex)
        {
            session.CurrentQuestionIndex++;
            session.QuestionStartedAt = DateTime.UtcNow; // Hafta 9: yeni sorunun süresi başladı
        }
        else
        {
            // Son sorudaydık, oturumu bitir
            session.Status = SessionStatus.Finished;
            session.EndedAt = DateTime.UtcNow;
        }

        await _sessionRepository.SaveAsync();
        return Result.Ok();
    }

    public async Task<Result> FinishAsync(int sessionId, int teacherId)
    {
        var session = await _sessionRepository.GetWithDetailsAsync(sessionId);
        var check = CheckHost(session, teacherId);
        if (!check.Success)
            return check;

        if (session!.Status != SessionStatus.Active)
            return Result.Fail("Sadece devam eden bir oturum bitirilebilir.");

        session.Status = SessionStatus.Finished;
        session.EndedAt = DateTime.UtcNow;

        await _sessionRepository.SaveAsync();
        return Result.Ok();
    }

    // Henüz başlamamış oturumu iptal eder (siler). Böylece quizin kilidi de açılır.
    public async Task<Result<int>> CancelAsync(int sessionId, int teacherId)
    {
        var session = await _sessionRepository.GetWithDetailsAsync(sessionId);
        var check = CheckHost(session, teacherId);
        if (!check.Success)
            return Result<int>.Fail(check.Errors[0], check.ErrorType);

        if (session!.Status != SessionStatus.Waiting)
            return Result<int>.Fail("Başlamış bir oturum iptal edilemez, ancak bitirilebilir.");

        int quizId = session.QuizId;
        _sessionRepository.Remove(session); // katılımcılar da cascade ile silinir
        await _sessionRepository.SaveAsync();
        return Result<int>.Ok(quizId);
    }

    // ==================== ÖĞRENCİ ====================

    public async Task<List<SessionListDto>> GetStudentSessionsAsync(int studentId)
    {
        var sessions = await _sessionRepository.GetByParticipantUserAsync(studentId);

        var list = new List<SessionListDto>();
        foreach (var s in sessions)
        {
            var me = s.Participants.FirstOrDefault(p => p.UserId == studentId);
            list.Add(new SessionListDto
            {
                Id = s.Id,
                QuizTitle = s.Quiz.Title,
                JoinCode = s.JoinCode,
                Status = s.Status,
                ParticipantCount = s.Participants.Count,
                CreatedAt = s.CreatedAt,
                MyNickname = me?.Nickname
            });
        }
        return list;
    }

    // Öğrenciyi katılım koduyla oturuma ekler, oturumun Id'sini döner
    public async Task<Result<int>> JoinAsync(JoinSessionDto dto, int studentId)
    {
        string code = NormalizeJoinCode(dto.JoinCode);
        string nickname = (dto.Nickname ?? "").Trim();

        var errors = new List<string>();
        if (code.Length != SessionRules.JoinCodeLength)
            errors.Add("Katılım kodu 6 karakter olmalıdır.");
        if (nickname.Length < SessionRules.NicknameMinLength || nickname.Length > SessionRules.NicknameMaxLength)
            errors.Add("Takma ad 2-20 karakter olmalıdır.");
        if (errors.Count > 0)
            return Result<int>.Fail(errors);

        var session = await _sessionRepository.GetByJoinCodeAsync(code);
        if (session == null)
            return Result<int>.Fail("Bu koda ait bir oturum bulunamadı. Kodu kontrol edin.");

        // Öğrenci bu oturuma daha önce katıldıysa tekrar ekleme, direkt oturuma götür
        var alreadyJoined = session.Participants.FirstOrDefault(p => p.UserId == studentId);
        if (alreadyJoined != null)
            return Result<int>.Ok(session.Id);

        // Kural: sadece bekleme salonundaki oturuma katılınabilir
        if (session.Status == SessionStatus.Active)
            return Result<int>.Fail("Bu oturum başladı, artık katılamazsınız.");
        if (session.Status == SessionStatus.Finished)
            return Result<int>.Fail("Bu oturum sona erdi.");

        // Kural: bir oturumda en fazla 50 katılımcı
        if (session.Participants.Count >= SessionRules.MaxParticipants)
            return Result<int>.Fail("Oturum dolu, en fazla 50 kişi katılabilir.");

        // Kural: aynı oturumda aynı takma ad iki kez olamaz (büyük/küçük harf fark etmez)
        bool nicknameTaken = session.Participants.Any(p => TextHelper.Normalize(p.Nickname) == TextHelper.Normalize(nickname));
        if (nicknameTaken)
            return Result<int>.Fail("Bu takma ad bu oturumda kullanılıyor, başka bir ad seçin.");

        session.Participants.Add(new Participant
        {
            UserId = studentId, // katılımcıyı giriş yapan öğrenciye bağlıyorum
            Nickname = nickname,
            JoinedAt = DateTime.UtcNow,
            // v1.2: takım modu açıksa en az kişili takıma
            TeamNo = session.TeamCount > 0 ? TeamRules.PickTeamForNewcomer(session.Participants, session.TeamCount) : null
        });

        try
        {
            await _sessionRepository.SaveAsync();
        }
        catch (DbUpdateException)
        {
            // Hafta 8 düzeltmesi: iki öğrenci aynı anda aynı takma adla katılırsa yukarıdaki
            // kontrolü ikisi de geçebiliyordu; veritabanındaki UNIQUE kural ikinciyi durdurur.
            // Eskiden burada hata sayfası çıkıyordu, artık anlaşılır bir mesaj gösteriyoruz.
            return Result<int>.Fail("Bu takma ad az önce alındı, başka bir ad seçin.");
        }
        return Result<int>.Ok(session.Id);
    }

    public async Task<Result<StudentSessionDto>> GetStudentViewAsync(int sessionId, int studentId)
    {
        var session = await _sessionRepository.GetWithDetailsAsync(sessionId);
        if (session == null)
            return Result<StudentSessionDto>.Fail("Oturum bulunamadı.", ErrorType.NotFound);

        // Sadece bu oturuma katılmış öğrenci görebilir
        var me = session.Participants.FirstOrDefault(p => p.UserId == studentId);
        if (me == null)
            return Result<StudentSessionDto>.Fail("Bu oturuma katılmadınız.", ErrorType.Forbidden);

        var dto = new StudentSessionDto
        {
            SessionId = session.Id,
            QuizTitle = session.Quiz.Title,
            Status = session.Status,
            CurrentQuestionIndex = session.CurrentQuestionIndex,
            QuestionCount = session.Quiz.Questions.Count,
            MyNickname = me.Nickname,
            ParticipantCount = session.Participants.Count,
            CurrentQuestion = GetCurrentQuestion(session), // doğru cevap içermiyor
            MyTotalScore = me.TotalScore,
            MyTeamNo = me.TeamNo // v1.2
        };

        // Hafta 9: Mevcut soruya cevap verdiyse hangi şıkkı seçtiğini göster (tekrar cevap veremez)
        var questions = session.Quiz.Questions.OrderBy(q => q.OrderNo).ToList();
        var current = GetCurrentQuestionEntity(session);
        int? hiddenQuestionId = null;
        if (current != null)
        {
            var options = current.Options.OrderBy(o => o.OrderNo).ToList();
            var myAnswer = me.Answers.FirstOrDefault(a => a.QuestionId == current.Id);
            if (myAnswer != null)
            {
                int index = options.FindIndex(o => o.Id == myAnswer.SelectedOptionId);
                dto.MyAnswerIndex = index >= 0 ? index : null;
                dto.MyTypedAnswer = myAnswer.AnswerText; // v1.2 (yazılı cevapta)
            }

            // Hafta 11: Bu soruda kullandığı kart
            var cardHere = me.PowerCards.FirstOrDefault(c => c.QuestionId == current.Id);
            if (cardHere != null)
            {
                dto.ActiveCardText = PowerCardRules.ActiveText(cardHere.CardType);
                if (cardHere.CardType == PowerCardType.FiftyFifty)
                    dto.HiddenOptionIndexes = PowerCardRules.GetFiftyFiftyHiddenIndexes(options, me.Id, current.Id);
                if (cardHere.CardType == PowerCardType.ExtraTime && dto.CurrentQuestion != null)
                    dto.CurrentQuestion.RemainingSeconds = GetRemainingForParticipant(session, current, me);
            }

            // Kart kullanılabilir mi? Cevap vermemiş, süresi bitmemiş ve bu soruda kart kullanmamış olmalı
            // v1.1: Anket sorusunda puan olmadığı için kart da yok
            dto.CanUsePowerCard = myAnswer == null && cardHere == null && GetRemainingForParticipant(session, current, me) > 0
                                  && QuestionTypeRules.IsScored(current.Type); // v1.2: bilgi kartında da yok

            // Soru açıkken bu sorunun puanı tabloda ve öğrencinin puanında gizli
            if (!IsQuestionClosed(session, current))
                hiddenQuestionId = current.Id;
        }

        // Hafta 11: Güç kartlarının durumu
        foreach (var type in PowerCardRules.AllCards)
        {
            dto.PowerCards.Add(new PowerCardStateDto
            {
                Type = type,
                Name = PowerCardRules.Name(type),
                Description = PowerCardRules.Description(type),
                Used = me.PowerCards.Any(c => c.CardType == type)
            });
        }

        // Hafta 11: Lider tablosu ve sıram. Puanı da tablodan alıyorum ki açık sorunun puanı
        // görünmesin ("doğru yaptım" diye anlaşılmasın).
        var board = LeaderboardBuilder.Build(session, hiddenQuestionId);
        var myRow = board.First(r => r.ParticipantId == me.Id);
        dto.MyRank = myRow.Rank;
        dto.MyTotalScore = myRow.Score;
        dto.TopPlayers = board.Take(SessionRules.LeaderboardTopCount).ToList();

        // v1.1: Cevap serisi (sadece gösterim). Açık soru seriye henüz sayılmıyor.
        var streakIds = LeaderboardBuilder.GetStreakQuestionIds(session, hiddenQuestionId);
        var myCorrectIds = me.Answers.Where(a => a.IsCorrect).Select(a => a.QuestionId).ToHashSet();
        var streak = StreakCalculator.Calculate(streakIds.Select(id => myCorrectIds.Contains(id)));
        dto.MyStreak = streak.Current;
        dto.MyBestStreak = streak.Best;

        // v1.2: Takım tablosu
        dto.Teams = TeamRules.Build(session, board);

        // Hafta 12: Oturum bitince öğrenciye kendi kısa özeti ("8 sorudan 6'sını bildin")
        if (session.Status == SessionStatus.Finished)
        {
            var report = SessionReportBuilder.Build(session);
            var mine = report.Students.FirstOrDefault(r => r.Nickname == me.Nickname);
            if (mine != null)
            {
                dto.MyCorrectCount = mine.CorrectCount;
                dto.AskedQuestionCount = report.ScoredQuestionCount; // v1.1: anketler hariç
                dto.MyBadges = mine.Badges; // v1.2
            }
        }

        // Bir önceki sorunun sonucu. Oturum bittiyse son sorunun sonucu.
        int previousIndex = session.Status == SessionStatus.Finished
            ? session.CurrentQuestionIndex
            : session.CurrentQuestionIndex - 1;
        // v1.2: Önceki "soru" bilgi kartıysa gösterilecek sonuç yok
        if (session.Status != SessionStatus.Waiting && previousIndex >= 0 && previousIndex < questions.Count
            && questions[previousIndex].Type != QuestionType.InfoCard)
        {
            var previous = questions[previousIndex];
            var answer = me.Answers.FirstOrDefault(a => a.QuestionId == previous.Id);
            var correct = previous.Options.FirstOrDefault(o => o.IsCorrect);
            bool doubled = me.PowerCards.Any(c => c.QuestionId == previous.Id && c.CardType == PowerCardType.DoublePoints);
            dto.PreviousResult = new AnswerFeedbackDto
            {
                QuestionNo = previousIndex + 1,
                Answered = answer != null,
                IsCorrect = answer != null && answer.IsCorrect,
                Points = answer?.PointsAwarded ?? 0,
                CorrectOptionText = correct?.Text ?? "",
                Doubled = doubled,
                IsPoll = previous.Type == QuestionType.Poll,
                IsTypeAnswer = previous.Type == QuestionType.TypeAnswer
            };
            if (answer != null && dto.PreviousResult.IsPoll)
                dto.PreviousResult.MyChoiceText = previous.Options.FirstOrDefault(o => o.Id == answer.SelectedOptionId)?.Text;
            if (dto.PreviousResult.IsTypeAnswer)
            {
                // v1.2: kabul edilen bütün cevaplar ve öğrencinin yazdığı (soru kapandı, göstermek güvenli)
                dto.PreviousResult.CorrectOptionText = string.Join(" / ", previous.Options.OrderBy(o => o.OrderNo).Select(o => o.Text));
                dto.PreviousResult.MyChoiceText = answer?.AnswerText;
            }
            if (answer != null && answer.IsCorrect)
            {
                // Puanın ne kadarı hız bonusundan geldi? Aynı formülle tekrar hesaplıyorum.
                var score = ScoreCalculator.Calculate(true, previous.Points, previous.TimeLimitSeconds, answer.ResponseTimeMs, doubled);
                dto.PreviousResult.SpeedBonus = score.SpeedBonus;
            }
        }

        return Result<StudentSessionDto>.Ok(dto);
    }

    // Hafta 9: Öğrenci mevcut soruya cevap verir. optionIndex: 0 = A, 1 = B ...
    // Bütün kontroller sunucuda yapılıyor; tarayıcıdan gelen veriye güvenmiyorum.
    public async Task<Result<AnswerSubmitResultDto>> SubmitAnswerAsync(int sessionId, int studentId, int optionIndex)
    {
        var session = await _sessionRepository.GetWithDetailsAsync(sessionId);
        var (me, question, error) = CheckCanAnswer(session, studentId);
        if (error != null)
            return error;

        // v1.2: bilgi kartına cevap verilmez, yazılı cevap ayrı adresten gelir
        if (question!.Type == QuestionType.TypeAnswer)
            return Result<AnswerSubmitResultDto>.Fail("Bu soruya cevabı yazarak vermelisin.");

        // Kural 3: seçilen şık gerçekten bu sorunun şıkkı olmalı
        var options = question.Options.OrderBy(o => o.OrderNo).ToList();
        if (optionIndex < 0 || optionIndex >= options.Count)
            return Result<AnswerSubmitResultDto>.Fail("Geçersiz şık seçildi.");

        // Hafta 11: 50:50 ile elenen şık seçilemez
        if (HasCard(me!, question.Id, PowerCardType.FiftyFifty) &&
            PowerCardRules.GetFiftyFiftyHiddenIndexes(options, me!.Id, question.Id).Contains(optionIndex))
            return Result<AnswerSubmitResultDto>.Fail("Bu şık 50:50 kartıyla elendi, başka bir şık seç.");

        var selected = options[optionIndex];
        return await SaveAnswerAsync(session!, me!, question, selected.Id, selected.IsCorrect, null);
    }

    // v1.2: Yazılı cevap sorusuna cevap. Yazılan metin kabul edilen cevaplarla karşılaştırılır
    // (Türkçe küçük harf, baştaki/sondaki boşluk ve noktalama önemsiz).
    public async Task<Result<AnswerSubmitResultDto>> SubmitTextAnswerAsync(int sessionId, int studentId, string? answerText)
    {
        var session = await _sessionRepository.GetWithDetailsAsync(sessionId);
        var (me, question, error) = CheckCanAnswer(session, studentId);
        if (error != null)
            return error;

        if (question!.Type != QuestionType.TypeAnswer)
            return Result<AnswerSubmitResultDto>.Fail("Bu soruda şıklardan birini seçmelisin.");

        string text = (answerText ?? "").Trim();
        if (text.Length == 0)
            return Result<AnswerSubmitResultDto>.Fail("Cevabını yazmadın.");
        if (text.Length > QuestionTypeRules.TypedAnswerMaxLength)
            return Result<AnswerSubmitResultDto>.Fail("Cevap en fazla 100 karakter olabilir.");

        var accepted = question.Options.OrderBy(o => o.OrderNo).ToList();
        int match = QuestionTypeRules.MatchTypedAnswer(text, accepted.Select(o => o.Text).ToList());
        int? optionId = match >= 0 ? accepted[match].Id : null; // doğruysa hangi kabul edilen cevapla eşleşti
        return await SaveAnswerAsync(session!, me!, question, optionId, match >= 0, text);
    }

    // Kural 1, 2 ve 4: oturum ve soru uygun mu, daha önce cevap verdi mi, süre doldu mu?
    private (Participant? Me, Question? Question, Result<AnswerSubmitResultDto>? Error) CheckCanAnswer(QuizSession? session, int studentId)
    {
        if (session == null)
            return (null, null, Result<AnswerSubmitResultDto>.Fail("Oturum bulunamadı.", ErrorType.NotFound));

        var me = session.Participants.FirstOrDefault(p => p.UserId == studentId);
        if (me == null)
            return (null, null, Result<AnswerSubmitResultDto>.Fail("Bu oturuma katılmadınız.", ErrorType.Forbidden));

        // Kural 1: sadece devam eden oturumda cevap verilir
        var question = GetCurrentQuestionEntity(session);
        if (question == null)
            return (me, null, Result<AnswerSubmitResultDto>.Fail("Şu an cevaplanacak bir soru yok."));
        if (question.Type == QuestionType.InfoCard)
            return (me, question, Result<AnswerSubmitResultDto>.Fail("Bu bir bilgi kartı, cevap gerekmiyor."));

        // Kural 2: bir soruya sadece bir kez cevap verilir
        if (me.Answers.Any(a => a.QuestionId == question.Id))
            return (me, question, Result<AnswerSubmitResultDto>.Fail("Bu soruyu zaten cevapladın."));

        // Kural 4: süre bittiyse cevap kabul edilmez (küçük bir ağ gecikmesi payı var)
        // Hafta 11: +Süre kartı kullandıysa süresi 10 saniye daha uzun
        int myLimit = question.TimeLimitSeconds + (HasCard(me, question.Id, PowerCardType.ExtraTime) ? SessionRules.ExtraTimeSeconds : 0);
        if (GetElapsedSeconds(session) > myLimit + SessionRules.AnswerGraceSeconds)
            return (me, question, Result<AnswerSubmitResultDto>.Fail("Süre doldu, cevabın kaydedilmedi."));

        return (me, question, null);
    }

    // Cevabı puanıyla birlikte kaydeder (şıklı ve yazılı cevap için ortak)
    private async Task<Result<AnswerSubmitResultDto>> SaveAnswerAsync(QuizSession session, Participant me, Question question,
                                                                      int? selectedOptionId, bool isCorrect, string? answerText)
    {
        double elapsedSeconds = GetElapsedSeconds(session);
        int myLimit = question.TimeLimitSeconds + (HasCard(me, question.Id, PowerCardType.ExtraTime) ? SessionRules.ExtraTimeSeconds : 0);
        int responseTimeMs = (int)(Math.Min(elapsedSeconds, myLimit) * 1000);

        // Hafta 11: Süre bonuslu puan (Hafta 9'da doğruysa sorunun puanının tamamı veriliyordu)
        bool doublePoints = HasCard(me, question.Id, PowerCardType.DoublePoints);
        int points = ScoreCalculator.Calculate(isCorrect, question.Points, question.TimeLimitSeconds, responseTimeMs, doublePoints).Total;

        me.Answers.Add(new ParticipantAnswer
        {
            QuestionId = question.Id,
            SelectedOptionId = selectedOptionId,
            IsCorrect = isCorrect,
            AnswerText = answerText,
            ResponseTimeMs = responseTimeMs,
            PointsAwarded = points,
            AnsweredAt = DateTime.UtcNow
        });
        me.TotalScore += points;

        try
        {
            await _sessionRepository.SaveAsync();
        }
        catch (DbUpdateException)
        {
            // Öğrenci butona çok hızlı iki kez basarsa ikinci kayıt UNIQUE kurala takılır
            return Result<AnswerSubmitResultDto>.Fail("Bu soruyu zaten cevapladın.");
        }

        var result = new AnswerSubmitResultDto
        {
            AnsweredCount = CountAnswersForCurrentQuestion(session),
            ParticipantCount = session.Participants.Count,
            QuestionClosed = IsQuestionClosed(session, question)
        };
        // Herkes cevapladıysa soru kapandı: güncel lider tablosu herkese gönderilecek
        if (result.QuestionClosed)
            result.Leaderboard = LeaderboardBuilder.Build(session, null);
        return Result<AnswerSubmitResultDto>.Ok(result);
    }

    // v1.2: Takım modu. Sadece bekleme salonunda değiştirilebilir; 0 = kapalı, 2-4 takım.
    // Herkes katılım sırasına göre takımlara yeniden dağıtılır.
    public async Task<Result> SetTeamCountAsync(int sessionId, int teacherId, int teamCount)
    {
        var session = await _sessionRepository.GetWithDetailsAsync(sessionId);
        var check = CheckHost(session, teacherId);
        if (!check.Success)
            return check;

        if (session!.Status != SessionStatus.Waiting)
            return Result.Fail("Takım modu sadece oturum başlamadan değiştirilebilir.");
        if (!TeamRules.IsValidTeamCount(teamCount))
            return Result.Fail("Takım sayısı 2, 3 ya da 4 olmalıdır (0 = takım yok).");

        session.TeamCount = teamCount;
        TeamRules.Reassign(session.Participants, teamCount);
        await _sessionRepository.SaveAsync();
        return Result.Ok();
    }

    // Hafta 11: Öğrenci mevcut soruda bir güç kartı kullanır
    public async Task<Result> UsePowerCardAsync(int sessionId, int studentId, PowerCardType cardType)
    {
        var session = await _sessionRepository.GetWithDetailsAsync(sessionId);
        if (session == null)
            return Result.Fail("Oturum bulunamadı.", ErrorType.NotFound);

        var me = session.Participants.FirstOrDefault(p => p.UserId == studentId);
        if (me == null)
            return Result.Fail("Bu oturuma katılmadınız.", ErrorType.Forbidden);

        // Kural 1: geçerli bir kart türü olmalı (formdan 7 gibi uydurma bir sayı gelebilir)
        if (!PowerCardRules.AllCards.Contains(cardType))
            return Result.Fail("Böyle bir güç kartı yok.");

        // Kural 2: açık bir soru olmalı
        var question = GetCurrentQuestionEntity(session);
        if (question == null)
            return Result.Fail("Şu an kart kullanılacak bir soru yok.");

        // Kural 3: cevap verdikten sonra kart kullanılamaz (sonradan 2x yapıp puanı katlamasın)
        if (me.Answers.Any(a => a.QuestionId == question.Id))
            return Result.Fail("Cevap verdikten sonra kart kullanılamaz.");

        // Kural 4: süre bitmiş olmamalı
        if (GetRemainingForParticipant(session, question, me) <= 0)
            return Result.Fail("Süre doldu, kart kullanılamaz.");

        // Kural 5: her kart oturumda 1 kez
        if (me.PowerCards.Any(c => c.CardType == cardType))
            return Result.Fail($"{PowerCardRules.Name(cardType)} kartını bu oturumda zaten kullandın.");

        // Kural 6: bir soruda en fazla 1 kart
        if (me.PowerCards.Any(c => c.QuestionId == question.Id))
            return Result.Fail("Bu soruda zaten bir kart kullandın.");

        // v1.1 Kural: anket sorusunda puan yok, kart da kullanılmaz
        if (question.Type == QuestionType.Poll)
            return Result.Fail("Anket sorularında puan olmadığı için güç kartı kullanılmaz.");
        // v1.2: bilgi kartı soru değil; yazılı cevapta elenecek şık yok
        if (question.Type == QuestionType.InfoCard)
            return Result.Fail("Bilgi kartında güç kartı kullanılmaz.");
        if (cardType == PowerCardType.FiftyFifty && question.Type == QuestionType.TypeAnswer)
            return Result.Fail("50:50 kartı yazılı cevap sorularında kullanılamaz.");

        // Kural 7: 2 şıklı soruda 50:50 olmaz (cevabı direkt verir)
        if (cardType == PowerCardType.FiftyFifty && question.Options.Count < SessionRules.MinOptionsForFiftyFifty)
            return Result.Fail("50:50 kartı en az 3 şıklı sorularda kullanılabilir.");

        me.PowerCards.Add(new PowerCardUse
        {
            QuestionId = question.Id,
            CardType = cardType,
            UsedAt = DateTime.UtcNow
        });

        try
        {
            await _sessionRepository.SaveAsync();
        }
        catch (DbUpdateException)
        {
            // Çok hızlı iki kez basıldıysa veritabanındaki UNIQUE indeksler ikinciyi durdurur
            return Result.Fail("Bu kart zaten kullanıldı.");
        }
        return Result.Ok();
    }

    // ==================== SONUÇ ANALİZİ (Hafta 12) ====================

    // Bitmiş oturumun raporu. Sadece oturumu açan öğretmen görebilir.
    public async Task<Result<SessionReportDto>> GetReportAsync(int sessionId, int teacherId)
    {
        var session = await _sessionRepository.GetWithDetailsAsync(sessionId);
        var check = CheckHost(session, teacherId);
        if (!check.Success)
            return Result<SessionReportDto>.Fail(check.Errors[0], check.ErrorType);

        // Oturum devam ederken rapor yanlış/eksik olur; bitince hazırlıyorum
        if (session!.Status != SessionStatus.Finished)
            return Result<SessionReportDto>.Fail("Rapor, oturum bittikten sonra hazırlanır.");

        return Result<SessionReportDto>.Ok(SessionReportBuilder.Build(session));
    }

    // ==================== GERÇEK ZAMANLI (Hafta 9) ====================

    // Bu kullanıcı bu oturumun canlı bildirimlerini alabilir mi?
    // Sadece oturumu açan öğretmen ve oturuma katılan öğrenci alabilir.
    public async Task<bool> CanWatchAsync(int sessionId, int userId)
    {
        var session = await _sessionRepository.GetWithDetailsAsync(sessionId);
        if (session == null)
            return false;
        return session.HostId == userId || session.Participants.Any(p => p.UserId == userId);
    }

    // Öğrenci katılınca öğretmen ekranındaki listeyi güncellemek için
    public async Task<List<string>> GetParticipantNamesAsync(int sessionId)
    {
        var session = await _sessionRepository.GetWithDetailsAsync(sessionId);
        if (session == null)
            return new List<string>();
        return session.Participants.OrderBy(p => p.JoinedAt).Select(p => p.Nickname).ToList();
    }

    // ==================== YARDIMCI METOTLAR ====================

    // Oturum var mı ve bu öğretmen mi açmış?
    private Result CheckHost(QuizSession? session, int teacherId)
    {
        if (session == null)
            return Result.Fail("Oturum bulunamadı.", ErrorType.NotFound);
        if (session.HostId != teacherId)
            return Result.Fail("Bu oturum size ait değil.", ErrorType.Forbidden);
        return Result.Ok();
    }

    // Şu an gösterilen soru. Doğru cevap bilgisini bilerek almıyorum.
    private LiveQuestionDto? GetCurrentQuestion(QuizSession session)
    {
        var question = GetCurrentQuestionEntity(session);
        if (question == null)
            return null;

        // Kalan süre: sorunun süresi - geçen süre (eksiye düşmesin)
        int remaining = (int)Math.Ceiling(question.TimeLimitSeconds - GetElapsedSeconds(session));
        var dto = new LiveQuestionDto
        {
            OrderNo = session.CurrentQuestionIndex + 1,
            Text = question.Text,
            TimeLimitSeconds = question.TimeLimitSeconds,
            Points = question.Points,
            RemainingSeconds = Math.Max(0, Math.Min(remaining, question.TimeLimitSeconds)),
            Type = question.Type, // v1.1 (sadece tür; doğru cevap yok)
            ImagePath = question.ImagePath // v1.2
        };
        // v1.2: Yazılı cevapta şıklar = kabul edilen cevaplar, yani DOĞRU CEVAP. Asla gönderilmez!
        // Bilgi kartında zaten şık yok.
        if (question.Type == QuestionType.TypeAnswer || question.Type == QuestionType.InfoCard)
            return dto;
        foreach (var option in question.Options.OrderBy(o => o.OrderNo))
        {
            dto.Options.Add(option.Text); // sadece metin, IsCorrect yok
        }
        return dto;
    }

    // Hafta 9: Şu anki soru (entity hali). Oturum aktif değilse null.
    private Question? GetCurrentQuestionEntity(QuizSession session)
    {
        if (session.Status != SessionStatus.Active)
            return null;

        var questions = session.Quiz.Questions.OrderBy(q => q.OrderNo).ToList();
        if (session.CurrentQuestionIndex < 0 || session.CurrentQuestionIndex >= questions.Count)
            return null;

        return questions[session.CurrentQuestionIndex];
    }

    // Soru ekrana geleli kaç saniye oldu? (eski oturumlarda başlangıç zamanı yoksa 0 sayıyorum)
    private double GetElapsedSeconds(QuizSession session)
    {
        if (session.QuestionStartedAt == null)
            return 0;
        return (DateTime.UtcNow - session.QuestionStartedAt.Value).TotalSeconds;
    }

    private List<ParticipantAnswer> GetAnswersForQuestion(QuizSession session, int questionId)
    {
        return session.Participants.SelectMany(p => p.Answers).Where(a => a.QuestionId == questionId).ToList();
    }

    private int CountAnswersForCurrentQuestion(QuizSession session)
    {
        var question = GetCurrentQuestionEntity(session);
        if (question == null)
            return 0;
        return GetAnswersForQuestion(session, question.Id).Count;
    }

    // Hafta 11: Katılımcının bu soruda bu kartı kullanmış mı?
    private bool HasCard(Participant participant, int questionId, PowerCardType type)
    {
        return participant.PowerCards.Any(c => c.QuestionId == questionId && c.CardType == type);
    }

    // Hafta 11: Öğrencinin kendi kalan süresi (+Süre kartı kullandıysa 10 sn fazla)
    private int GetRemainingForParticipant(QuizSession session, Question question, Participant participant)
    {
        int limit = question.TimeLimitSeconds;
        if (HasCard(participant, question.Id, PowerCardType.ExtraTime))
            limit += SessionRules.ExtraTimeSeconds;
        int remaining = (int)Math.Ceiling(limit - GetElapsedSeconds(session));
        return Math.Max(0, Math.Min(remaining, limit));
    }

    // Hafta 11: Soru en geç ne zaman kapanır? Biri +Süre kartı kullandıysa onu da bekliyoruz,
    // yoksa öğretmen ekranında doğru cevap erken görünür ve o öğrenci tahtadan bakar.
    private int GetCloseLimitSeconds(QuizSession session, Question question)
    {
        bool someoneHasExtraTime = session.Participants.Any(p => HasCard(p, question.Id, PowerCardType.ExtraTime));
        return question.TimeLimitSeconds + (someoneHasExtraTime ? SessionRules.ExtraTimeSeconds : 0);
    }

    // Soru kapandı mı? Süre bittiyse ya da herkes cevap verdiyse kapanır.
    private bool IsQuestionClosed(QuizSession session, Question question)
    {
        // v1.2: Bilgi kartında cevap yok; gizlenecek bir şey olmadığı için hep "kapalı"
        if (question.Type == QuestionType.InfoCard)
            return true;
        bool timeIsUp = GetElapsedSeconds(session) >= GetCloseLimitSeconds(session, question);
        bool everyoneAnswered = session.Participants.Count > 0 &&
                                CountAnswersForCurrentQuestion(session) >= session.Participants.Count;
        return timeIsUp || everyoneAnswered;
    }

    // 6 karakterlik, daha önce kullanılmamış bir katılım kodu üretir (ör. K7P2QX)
    private async Task<string> CreateUniqueJoinCodeAsync()
    {
        while (true)
        {
            var chars = new char[SessionRules.JoinCodeLength];
            for (int i = 0; i < chars.Length; i++)
            {
                chars[i] = SessionRules.JoinCodeChars[Random.Shared.Next(SessionRules.JoinCodeChars.Length)];
            }
            string code = new string(chars);

            if (!await _sessionRepository.JoinCodeExistsAsync(code))
                return code;
        }
    }

    // Kodu karşılaştırmadan önce boşlukları silip büyük harfe çeviriyorum ("k7p2qx " -> "K7P2QX")
    private string NormalizeJoinCode(string? code)
    {
        return (code ?? "").Trim().ToUpperInvariant();
    }
}

using Microsoft.EntityFrameworkCore;
using QuizArena.Business.Common;
using QuizArena.Business.Dtos;
using QuizArena.Business.Validation;
using QuizArena.Data.Repositories;
using QuizArena.Entities;
using QuizArena.Entities.Enums;

namespace QuizArena.Business.Services;

// Canlı Oturum ve Katılım modülü (Hafta 7)
// Oturumun durumu: Waiting (bekleme salonu) -> Active (sorular soruluyor) -> Finished (bitti)
// Hafta 9: Öğrencinin cevap vermesi, soru süresi ve "soru kapandı mı" kontrolleri eklendi.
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
            EndedAt = session.EndedAt
        };

        foreach (var p in session.Participants.OrderBy(p => p.JoinedAt))
        {
            dto.Participants.Add(new ParticipantDto
            {
                Id = p.Id,
                Nickname = p.Nickname,
                JoinedAt = p.JoinedAt,
                TotalScore = p.TotalScore
            });
        }

        // Hafta 9: Soru kapandıysa (süre bitti ya da herkes cevapladı) doğru cevabı ve
        // hangi şıkkı kaç kişinin seçtiğini göster. Kapanmadan göstermiyorum çünkü bu ekran
        // sınıfa yansıtılıyor, öğrenciler cevabı görmesin.
        var question = GetCurrentQuestionEntity(session);
        if (question != null)
        {
            dto.IsQuestionClosed = IsQuestionClosed(session, question);
            if (dto.IsQuestionClosed)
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
        bool nicknameTaken = session.Participants.Any(p => p.Nickname.ToLower() == nickname.ToLower());
        if (nicknameTaken)
            return Result<int>.Fail("Bu takma ad bu oturumda kullanılıyor, başka bir ad seçin.");

        session.Participants.Add(new Participant
        {
            UserId = studentId, // katılımcıyı giriş yapan öğrenciye bağlıyorum
            Nickname = nickname,
            JoinedAt = DateTime.UtcNow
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
            MyTotalScore = me.TotalScore
        };

        // Hafta 9: Mevcut soruya cevap verdiyse hangi şıkkı seçtiğini göster (tekrar cevap veremez)
        var questions = session.Quiz.Questions.OrderBy(q => q.OrderNo).ToList();
        var current = GetCurrentQuestionEntity(session);
        if (current != null)
        {
            var myAnswer = me.Answers.FirstOrDefault(a => a.QuestionId == current.Id);
            if (myAnswer != null)
            {
                var options = current.Options.OrderBy(o => o.OrderNo).ToList();
                int index = options.FindIndex(o => o.Id == myAnswer.SelectedOptionId);
                dto.MyAnswerIndex = index >= 0 ? index : null;

                // Bu sorudan aldığı puanı soru kapanana kadar göstermiyorum; yoksa puanı artınca
                // "doğru yaptım" diye anlar ve arkadaşlarına söyleyebilir.
                dto.MyTotalScore = me.TotalScore - myAnswer.PointsAwarded;
            }
        }

        // Bir önceki sorunun sonucu. Oturum bittiyse son sorunun sonucu.
        int previousIndex = session.Status == SessionStatus.Finished
            ? session.CurrentQuestionIndex
            : session.CurrentQuestionIndex - 1;
        if (session.Status != SessionStatus.Waiting && previousIndex >= 0 && previousIndex < questions.Count)
        {
            var previous = questions[previousIndex];
            var answer = me.Answers.FirstOrDefault(a => a.QuestionId == previous.Id);
            var correct = previous.Options.FirstOrDefault(o => o.IsCorrect);
            dto.PreviousResult = new AnswerFeedbackDto
            {
                QuestionNo = previousIndex + 1,
                Answered = answer != null,
                IsCorrect = answer != null && answer.IsCorrect,
                Points = answer?.PointsAwarded ?? 0,
                CorrectOptionText = correct?.Text ?? ""
            };
        }

        return Result<StudentSessionDto>.Ok(dto);
    }

    // Hafta 9: Öğrenci mevcut soruya cevap verir. optionIndex: 0 = A, 1 = B ...
    // Bütün kontroller sunucuda yapılıyor; tarayıcıdan gelen veriye güvenmiyorum.
    public async Task<Result<AnswerSubmitResultDto>> SubmitAnswerAsync(int sessionId, int studentId, int optionIndex)
    {
        var session = await _sessionRepository.GetWithDetailsAsync(sessionId);
        if (session == null)
            return Result<AnswerSubmitResultDto>.Fail("Oturum bulunamadı.", ErrorType.NotFound);

        var me = session.Participants.FirstOrDefault(p => p.UserId == studentId);
        if (me == null)
            return Result<AnswerSubmitResultDto>.Fail("Bu oturuma katılmadınız.", ErrorType.Forbidden);

        // Kural 1: sadece devam eden oturumda cevap verilir
        var question = GetCurrentQuestionEntity(session);
        if (question == null)
            return Result<AnswerSubmitResultDto>.Fail("Şu an cevaplanacak bir soru yok.");

        // Kural 2: bir soruya sadece bir kez cevap verilir
        if (me.Answers.Any(a => a.QuestionId == question.Id))
            return Result<AnswerSubmitResultDto>.Fail("Bu soruyu zaten cevapladın.");

        // Kural 3: seçilen şık gerçekten bu sorunun şıkkı olmalı
        var options = question.Options.OrderBy(o => o.OrderNo).ToList();
        if (optionIndex < 0 || optionIndex >= options.Count)
            return Result<AnswerSubmitResultDto>.Fail("Geçersiz şık seçildi.");

        // Kural 4: süre bittiyse cevap kabul edilmez (küçük bir ağ gecikmesi payı var)
        double elapsedSeconds = GetElapsedSeconds(session);
        if (elapsedSeconds > question.TimeLimitSeconds + SessionRules.AnswerGraceSeconds)
            return Result<AnswerSubmitResultDto>.Fail("Süre doldu, cevabın kaydedilmedi.");

        var selected = options[optionIndex];
        int responseTimeMs = (int)(Math.Min(elapsedSeconds, question.TimeLimitSeconds) * 1000);

        // Hafta 9'da basit puan: doğruysa sorunun puanı, yanlışsa 0.
        int points = selected.IsCorrect ? question.Points : 0;

        me.Answers.Add(new ParticipantAnswer
        {
            QuestionId = question.Id,
            SelectedOptionId = selected.Id,
            IsCorrect = selected.IsCorrect,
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

        return Result<AnswerSubmitResultDto>.Ok(new AnswerSubmitResultDto
        {
            AnsweredCount = CountAnswersForCurrentQuestion(session),
            ParticipantCount = session.Participants.Count
        });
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
            RemainingSeconds = Math.Max(0, Math.Min(remaining, question.TimeLimitSeconds))
        };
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

    // Soru kapandı mı? Süre bittiyse ya da herkes cevap verdiyse kapanır.
    private bool IsQuestionClosed(QuizSession session, Question question)
    {
        bool timeIsUp = GetElapsedSeconds(session) >= question.TimeLimitSeconds;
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

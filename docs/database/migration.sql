CREATE TABLE IF NOT EXISTS "__EFMigrationsHistory" (
    "MigrationId" TEXT NOT NULL CONSTRAINT "PK___EFMigrationsHistory" PRIMARY KEY,
    "ProductVersion" TEXT NOT NULL
);

BEGIN TRANSACTION;

CREATE TABLE "Users" (
    "Id" INTEGER NOT NULL CONSTRAINT "PK_Users" PRIMARY KEY AUTOINCREMENT,
    "FullName" TEXT NOT NULL,
    "Email" TEXT NOT NULL,
    "PasswordHash" TEXT NOT NULL,
    "Role" INTEGER NOT NULL,
    "FailedLoginCount" INTEGER NOT NULL,
    "LockoutEndUtc" TEXT NULL,
    "LastLoginAt" TEXT NULL,
    "CreatedAt" TEXT NOT NULL,
    CONSTRAINT "CK_Users_Role" CHECK ("Role" IN (1, 2))
);

CREATE TABLE "Quizzes" (
    "Id" INTEGER NOT NULL CONSTRAINT "PK_Quizzes" PRIMARY KEY AUTOINCREMENT,
    "TeacherId" INTEGER NOT NULL,
    "Title" TEXT NOT NULL,
    "Description" TEXT NULL,
    "DefaultTimeLimitSeconds" INTEGER NOT NULL,
    "IsPublished" INTEGER NOT NULL,
    "UpdatedAt" TEXT NULL,
    "CreatedAt" TEXT NOT NULL,
    CONSTRAINT "CK_Quizzes_DefaultTime" CHECK ("DefaultTimeLimitSeconds" BETWEEN 5 AND 300),
    CONSTRAINT "FK_Quizzes_Users_TeacherId" FOREIGN KEY ("TeacherId") REFERENCES "Users" ("Id") ON DELETE RESTRICT
);

CREATE TABLE "Questions" (
    "Id" INTEGER NOT NULL CONSTRAINT "PK_Questions" PRIMARY KEY AUTOINCREMENT,
    "QuizId" INTEGER NOT NULL,
    "Text" TEXT NOT NULL,
    "OrderNo" INTEGER NOT NULL,
    "TimeLimitSeconds" INTEGER NOT NULL,
    "Points" INTEGER NOT NULL,
    "CreatedAt" TEXT NOT NULL,
    CONSTRAINT "CK_Questions_Points" CHECK ("Points" BETWEEN 0 AND 5000),
    CONSTRAINT "CK_Questions_TimeLimit" CHECK ("TimeLimitSeconds" BETWEEN 5 AND 300),
    CONSTRAINT "FK_Questions_Quizzes_QuizId" FOREIGN KEY ("QuizId") REFERENCES "Quizzes" ("Id") ON DELETE CASCADE
);

CREATE TABLE "QuizSessions" (
    "Id" INTEGER NOT NULL CONSTRAINT "PK_QuizSessions" PRIMARY KEY AUTOINCREMENT,
    "QuizId" INTEGER NOT NULL,
    "HostId" INTEGER NOT NULL,
    "JoinCode" TEXT NOT NULL,
    "Status" INTEGER NOT NULL,
    "CurrentQuestionIndex" INTEGER NOT NULL,
    "StartedAt" TEXT NULL,
    "EndedAt" TEXT NULL,
    "CreatedAt" TEXT NOT NULL,
    CONSTRAINT "FK_QuizSessions_Quizzes_QuizId" FOREIGN KEY ("QuizId") REFERENCES "Quizzes" ("Id") ON DELETE RESTRICT,
    CONSTRAINT "FK_QuizSessions_Users_HostId" FOREIGN KEY ("HostId") REFERENCES "Users" ("Id") ON DELETE RESTRICT
);

CREATE TABLE "AnswerOptions" (
    "Id" INTEGER NOT NULL CONSTRAINT "PK_AnswerOptions" PRIMARY KEY AUTOINCREMENT,
    "QuestionId" INTEGER NOT NULL,
    "Text" TEXT NOT NULL,
    "OrderNo" INTEGER NOT NULL,
    "IsCorrect" INTEGER NOT NULL,
    "CreatedAt" TEXT NOT NULL,
    CONSTRAINT "FK_AnswerOptions_Questions_QuestionId" FOREIGN KEY ("QuestionId") REFERENCES "Questions" ("Id") ON DELETE CASCADE
);

CREATE TABLE "Participants" (
    "Id" INTEGER NOT NULL CONSTRAINT "PK_Participants" PRIMARY KEY AUTOINCREMENT,
    "SessionId" INTEGER NOT NULL,
    "UserId" INTEGER NULL,
    "Nickname" TEXT NOT NULL,
    "TotalScore" INTEGER NOT NULL,
    "JoinedAt" TEXT NOT NULL,
    "CreatedAt" TEXT NOT NULL,
    CONSTRAINT "FK_Participants_QuizSessions_SessionId" FOREIGN KEY ("SessionId") REFERENCES "QuizSessions" ("Id") ON DELETE CASCADE,
    CONSTRAINT "FK_Participants_Users_UserId" FOREIGN KEY ("UserId") REFERENCES "Users" ("Id") ON DELETE SET NULL
);

CREATE TABLE "ParticipantAnswers" (
    "Id" INTEGER NOT NULL CONSTRAINT "PK_ParticipantAnswers" PRIMARY KEY AUTOINCREMENT,
    "ParticipantId" INTEGER NOT NULL,
    "QuestionId" INTEGER NOT NULL,
    "SelectedOptionId" INTEGER NULL,
    "IsCorrect" INTEGER NOT NULL,
    "ResponseTimeMs" INTEGER NOT NULL,
    "PointsAwarded" INTEGER NOT NULL,
    "AnsweredAt" TEXT NOT NULL,
    "CreatedAt" TEXT NOT NULL,
    CONSTRAINT "FK_ParticipantAnswers_AnswerOptions_SelectedOptionId" FOREIGN KEY ("SelectedOptionId") REFERENCES "AnswerOptions" ("Id") ON DELETE RESTRICT,
    CONSTRAINT "FK_ParticipantAnswers_Participants_ParticipantId" FOREIGN KEY ("ParticipantId") REFERENCES "Participants" ("Id") ON DELETE CASCADE,
    CONSTRAINT "FK_ParticipantAnswers_Questions_QuestionId" FOREIGN KEY ("QuestionId") REFERENCES "Questions" ("Id") ON DELETE RESTRICT
);

CREATE INDEX "IX_AnswerOptions_QuestionId" ON "AnswerOptions" ("QuestionId");

CREATE UNIQUE INDEX "IX_ParticipantAnswers_ParticipantId_QuestionId" ON "ParticipantAnswers" ("ParticipantId", "QuestionId");

CREATE INDEX "IX_ParticipantAnswers_QuestionId" ON "ParticipantAnswers" ("QuestionId");

CREATE INDEX "IX_ParticipantAnswers_SelectedOptionId" ON "ParticipantAnswers" ("SelectedOptionId");

CREATE UNIQUE INDEX "IX_Participants_SessionId_Nickname" ON "Participants" ("SessionId", "Nickname");

CREATE INDEX "IX_Participants_UserId" ON "Participants" ("UserId");

CREATE INDEX "IX_Questions_QuizId_OrderNo" ON "Questions" ("QuizId", "OrderNo");

CREATE INDEX "IX_QuizSessions_HostId" ON "QuizSessions" ("HostId");

CREATE UNIQUE INDEX "IX_QuizSessions_JoinCode" ON "QuizSessions" ("JoinCode");

CREATE INDEX "IX_QuizSessions_QuizId" ON "QuizSessions" ("QuizId");

CREATE INDEX "IX_Quizzes_TeacherId" ON "Quizzes" ("TeacherId");

CREATE UNIQUE INDEX "IX_Users_Email" ON "Users" ("Email");

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20261015160221_InitialCreate', '8.0.11');

COMMIT;

BEGIN TRANSACTION;

ALTER TABLE "QuizSessions" ADD "QuestionStartedAt" TEXT NULL;

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20261126172639_Hafta9_SoruBaslangicZamani', '8.0.11');

COMMIT;

BEGIN TRANSACTION;

CREATE TABLE "PowerCardUses" (
    "Id" INTEGER NOT NULL CONSTRAINT "PK_PowerCardUses" PRIMARY KEY AUTOINCREMENT,
    "ParticipantId" INTEGER NOT NULL,
    "QuestionId" INTEGER NOT NULL,
    "CardType" INTEGER NOT NULL,
    "UsedAt" TEXT NOT NULL,
    "CreatedAt" TEXT NOT NULL,
    CONSTRAINT "CK_PowerCardUses_CardType" CHECK ("CardType" IN (1, 2, 3)),
    CONSTRAINT "FK_PowerCardUses_Participants_ParticipantId" FOREIGN KEY ("ParticipantId") REFERENCES "Participants" ("Id") ON DELETE CASCADE,
    CONSTRAINT "FK_PowerCardUses_Questions_QuestionId" FOREIGN KEY ("QuestionId") REFERENCES "Questions" ("Id") ON DELETE RESTRICT
);

CREATE UNIQUE INDEX "IX_PowerCardUses_ParticipantId_CardType" ON "PowerCardUses" ("ParticipantId", "CardType");

CREATE UNIQUE INDEX "IX_PowerCardUses_ParticipantId_QuestionId" ON "PowerCardUses" ("ParticipantId", "QuestionId");

CREATE INDEX "IX_PowerCardUses_QuestionId" ON "PowerCardUses" ("QuestionId");

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20261126174714_Hafta11_GucKartlari', '8.0.11');

COMMIT;

BEGIN TRANSACTION;

ALTER TABLE "Questions" ADD "Type" INTEGER NOT NULL DEFAULT 0;

CREATE TABLE "ef_temp_Questions" (
    "Id" INTEGER NOT NULL CONSTRAINT "PK_Questions" PRIMARY KEY AUTOINCREMENT,
    "CreatedAt" TEXT NOT NULL,
    "OrderNo" INTEGER NOT NULL,
    "Points" INTEGER NOT NULL,
    "QuizId" INTEGER NOT NULL,
    "Text" TEXT NOT NULL,
    "TimeLimitSeconds" INTEGER NOT NULL,
    "Type" INTEGER NOT NULL,
    CONSTRAINT "CK_Questions_Points" CHECK ("Points" BETWEEN 0 AND 5000),
    CONSTRAINT "CK_Questions_TimeLimit" CHECK ("TimeLimitSeconds" BETWEEN 5 AND 300),
    CONSTRAINT "CK_Questions_Type" CHECK ("Type" IN (0, 1, 2)),
    CONSTRAINT "FK_Questions_Quizzes_QuizId" FOREIGN KEY ("QuizId") REFERENCES "Quizzes" ("Id") ON DELETE CASCADE
);

INSERT INTO "ef_temp_Questions" ("Id", "CreatedAt", "OrderNo", "Points", "QuizId", "Text", "TimeLimitSeconds", "Type")
SELECT "Id", "CreatedAt", "OrderNo", "Points", "QuizId", "Text", "TimeLimitSeconds", "Type"
FROM "Questions";

COMMIT;

PRAGMA foreign_keys = 0;

BEGIN TRANSACTION;

DROP TABLE "Questions";

ALTER TABLE "ef_temp_Questions" RENAME TO "Questions";

COMMIT;

PRAGMA foreign_keys = 1;

BEGIN TRANSACTION;

CREATE INDEX "IX_Questions_QuizId_OrderNo" ON "Questions" ("QuizId", "OrderNo");

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20261209202255_V11_SoruTurleri', '8.0.11');

COMMIT;

BEGIN TRANSACTION;

ALTER TABLE "QuizSessions" ADD "TeamCount" INTEGER NOT NULL DEFAULT 0;

ALTER TABLE "Questions" ADD "ImagePath" TEXT NULL;

ALTER TABLE "Participants" ADD "TeamNo" INTEGER NULL;

ALTER TABLE "ParticipantAnswers" ADD "AnswerText" TEXT NULL;

CREATE TABLE "ef_temp_Questions" (
    "Id" INTEGER NOT NULL CONSTRAINT "PK_Questions" PRIMARY KEY AUTOINCREMENT,
    "CreatedAt" TEXT NOT NULL,
    "ImagePath" TEXT NULL,
    "OrderNo" INTEGER NOT NULL,
    "Points" INTEGER NOT NULL,
    "QuizId" INTEGER NOT NULL,
    "Text" TEXT NOT NULL,
    "TimeLimitSeconds" INTEGER NOT NULL,
    "Type" INTEGER NOT NULL,
    CONSTRAINT "CK_Questions_Points" CHECK ("Points" BETWEEN 0 AND 5000),
    CONSTRAINT "CK_Questions_TimeLimit" CHECK ("TimeLimitSeconds" BETWEEN 5 AND 300),
    CONSTRAINT "CK_Questions_Type" CHECK ("Type" IN (0, 1, 2, 3, 4)),
    CONSTRAINT "FK_Questions_Quizzes_QuizId" FOREIGN KEY ("QuizId") REFERENCES "Quizzes" ("Id") ON DELETE CASCADE
);

INSERT INTO "ef_temp_Questions" ("Id", "CreatedAt", "ImagePath", "OrderNo", "Points", "QuizId", "Text", "TimeLimitSeconds", "Type")
SELECT "Id", "CreatedAt", "ImagePath", "OrderNo", "Points", "QuizId", "Text", "TimeLimitSeconds", "Type"
FROM "Questions";

CREATE TABLE "ef_temp_QuizSessions" (
    "Id" INTEGER NOT NULL CONSTRAINT "PK_QuizSessions" PRIMARY KEY AUTOINCREMENT,
    "CreatedAt" TEXT NOT NULL,
    "CurrentQuestionIndex" INTEGER NOT NULL,
    "EndedAt" TEXT NULL,
    "HostId" INTEGER NOT NULL,
    "JoinCode" TEXT NOT NULL,
    "QuestionStartedAt" TEXT NULL,
    "QuizId" INTEGER NOT NULL,
    "StartedAt" TEXT NULL,
    "Status" INTEGER NOT NULL,
    "TeamCount" INTEGER NOT NULL,
    CONSTRAINT "CK_QuizSessions_TeamCount" CHECK ("TeamCount" = 0 OR "TeamCount" BETWEEN 2 AND 4),
    CONSTRAINT "FK_QuizSessions_Quizzes_QuizId" FOREIGN KEY ("QuizId") REFERENCES "Quizzes" ("Id") ON DELETE RESTRICT,
    CONSTRAINT "FK_QuizSessions_Users_HostId" FOREIGN KEY ("HostId") REFERENCES "Users" ("Id") ON DELETE RESTRICT
);

INSERT INTO "ef_temp_QuizSessions" ("Id", "CreatedAt", "CurrentQuestionIndex", "EndedAt", "HostId", "JoinCode", "QuestionStartedAt", "QuizId", "StartedAt", "Status", "TeamCount")
SELECT "Id", "CreatedAt", "CurrentQuestionIndex", "EndedAt", "HostId", "JoinCode", "QuestionStartedAt", "QuizId", "StartedAt", "Status", "TeamCount"
FROM "QuizSessions";

CREATE TABLE "ef_temp_Participants" (
    "Id" INTEGER NOT NULL CONSTRAINT "PK_Participants" PRIMARY KEY AUTOINCREMENT,
    "CreatedAt" TEXT NOT NULL,
    "JoinedAt" TEXT NOT NULL,
    "Nickname" TEXT NOT NULL,
    "SessionId" INTEGER NOT NULL,
    "TeamNo" INTEGER NULL,
    "TotalScore" INTEGER NOT NULL,
    "UserId" INTEGER NULL,
    CONSTRAINT "CK_Participants_TeamNo" CHECK ("TeamNo" IS NULL OR "TeamNo" BETWEEN 1 AND 4),
    CONSTRAINT "FK_Participants_QuizSessions_SessionId" FOREIGN KEY ("SessionId") REFERENCES "QuizSessions" ("Id") ON DELETE CASCADE,
    CONSTRAINT "FK_Participants_Users_UserId" FOREIGN KEY ("UserId") REFERENCES "Users" ("Id") ON DELETE SET NULL
);

INSERT INTO "ef_temp_Participants" ("Id", "CreatedAt", "JoinedAt", "Nickname", "SessionId", "TeamNo", "TotalScore", "UserId")
SELECT "Id", "CreatedAt", "JoinedAt", "Nickname", "SessionId", "TeamNo", "TotalScore", "UserId"
FROM "Participants";

COMMIT;

PRAGMA foreign_keys = 0;

BEGIN TRANSACTION;

DROP TABLE "Questions";

ALTER TABLE "ef_temp_Questions" RENAME TO "Questions";

DROP TABLE "QuizSessions";

ALTER TABLE "ef_temp_QuizSessions" RENAME TO "QuizSessions";

DROP TABLE "Participants";

ALTER TABLE "ef_temp_Participants" RENAME TO "Participants";

COMMIT;

PRAGMA foreign_keys = 1;

BEGIN TRANSACTION;

CREATE INDEX "IX_Questions_QuizId_OrderNo" ON "Questions" ("QuizId", "OrderNo");

CREATE INDEX "IX_QuizSessions_HostId" ON "QuizSessions" ("HostId");

CREATE UNIQUE INDEX "IX_QuizSessions_JoinCode" ON "QuizSessions" ("JoinCode");

CREATE INDEX "IX_QuizSessions_QuizId" ON "QuizSessions" ("QuizId");

CREATE UNIQUE INDEX "IX_Participants_SessionId_Nickname" ON "Participants" ("SessionId", "Nickname");

CREATE INDEX "IX_Participants_UserId" ON "Participants" ("UserId");

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20261210102133_V12_Cesitlilik', '8.0.11');

COMMIT;


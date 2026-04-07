/*
  CBT System v1.0 - SQL Server Schema
  Run this script in a new database (e.g., CBT_V1).
*/

SET NOCOUNT ON;

/* ===== Master data ===== */

IF OBJECT_ID('dbo.Branches', 'U') IS NULL
BEGIN
  CREATE TABLE dbo.Branches (
    BranchId            INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Branches PRIMARY KEY,
    BranchName          NVARCHAR(200) NOT NULL,
    IsActive            BIT NOT NULL CONSTRAINT DF_Branches_IsActive DEFAULT (1),
    CreatedAtUtc        DATETIME2(0) NOT NULL CONSTRAINT DF_Branches_CreatedAtUtc DEFAULT (SYSUTCDATETIME())
  );
  CREATE UNIQUE INDEX UX_Branches_BranchName ON dbo.Branches(BranchName);
END
GO

IF OBJECT_ID('dbo.Subjects', 'U') IS NULL
BEGIN
  CREATE TABLE dbo.Subjects (
    SubjectId           INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Subjects PRIMARY KEY,
    BranchId            INT NOT NULL,
    SubjectName         NVARCHAR(200) NOT NULL,
    IsActive            BIT NOT NULL CONSTRAINT DF_Subjects_IsActive DEFAULT (1),
    CreatedAtUtc        DATETIME2(0) NOT NULL CONSTRAINT DF_Subjects_CreatedAtUtc DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT FK_Subjects_Branches FOREIGN KEY (BranchId) REFERENCES dbo.Branches(BranchId)
  );
  CREATE UNIQUE INDEX UX_Subjects_Branch_SubjectName ON dbo.Subjects(BranchId, SubjectName);
  CREATE INDEX IX_Subjects_BranchId ON dbo.Subjects(BranchId);
END
GO

IF OBJECT_ID('dbo.Syllabi', 'U') IS NULL
BEGIN
  CREATE TABLE dbo.Syllabi (
    SyllabusId          INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Syllabi PRIMARY KEY,
    SubjectId           INT NOT NULL,
    SyllabusName        NVARCHAR(200) NOT NULL,
    IsActive            BIT NOT NULL CONSTRAINT DF_Syllabi_IsActive DEFAULT (1),
    CreatedAtUtc        DATETIME2(0) NOT NULL CONSTRAINT DF_Syllabi_CreatedAtUtc DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT FK_Syllabi_Subjects FOREIGN KEY (SubjectId) REFERENCES dbo.Subjects(SubjectId)
  );
  CREATE UNIQUE INDEX UX_Syllabi_Subject_SyllabusName ON dbo.Syllabi(SubjectId, SyllabusName);
  CREATE INDEX IX_Syllabi_SubjectId ON dbo.Syllabi(SubjectId);
END
GO

IF OBJECT_ID('dbo.Sections', 'U') IS NULL
BEGIN
  CREATE TABLE dbo.Sections (
    SectionId           INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Sections PRIMARY KEY,
    SyllabusId          INT NOT NULL,
    SectionName         NVARCHAR(200) NOT NULL,
    IsActive            BIT NOT NULL CONSTRAINT DF_Sections_IsActive DEFAULT (1),
    CreatedAtUtc        DATETIME2(0) NOT NULL CONSTRAINT DF_Sections_CreatedAtUtc DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT FK_Sections_Syllabi FOREIGN KEY (SyllabusId) REFERENCES dbo.Syllabi(SyllabusId)
  );
  CREATE UNIQUE INDEX UX_Sections_Syllabus_SectionName ON dbo.Sections(SyllabusId, SectionName);
  CREATE INDEX IX_Sections_SyllabusId ON dbo.Sections(SyllabusId);
END
GO

IF OBJECT_ID('dbo.Chapters', 'U') IS NULL
BEGIN
  CREATE TABLE dbo.Chapters (
    ChapterId           INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Chapters PRIMARY KEY,
    SectionId           INT NOT NULL,
    ChapterName         NVARCHAR(250) NOT NULL,
    IsActive            BIT NOT NULL CONSTRAINT DF_Chapters_IsActive DEFAULT (1),
    CreatedAtUtc        DATETIME2(0) NOT NULL CONSTRAINT DF_Chapters_CreatedAtUtc DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT FK_Chapters_Sections FOREIGN KEY (SectionId) REFERENCES dbo.Sections(SectionId)
  );
  CREATE UNIQUE INDEX UX_Chapters_Section_ChapterName ON dbo.Chapters(SectionId, ChapterName);
  CREATE INDEX IX_Chapters_SectionId ON dbo.Chapters(SectionId);
END
GO

/* ===== Users ===== */

IF OBJECT_ID('dbo.Admins', 'U') IS NULL
BEGIN
  CREATE TABLE dbo.Admins (
    AdminId             INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Admins PRIMARY KEY,
    Username            NVARCHAR(100) NOT NULL,
    PasswordHash        VARBINARY(64) NOT NULL,
    PasswordSalt        VARBINARY(32) NOT NULL,
    MustChangePassword  BIT NOT NULL CONSTRAINT DF_Admins_MustChangePassword DEFAULT (0),
    IsActive            BIT NOT NULL CONSTRAINT DF_Admins_IsActive DEFAULT (1),
    CreatedAtUtc        DATETIME2(0) NOT NULL CONSTRAINT DF_Admins_CreatedAtUtc DEFAULT (SYSUTCDATETIME()),
    LastLoginAtUtc      DATETIME2(0) NULL
  );
  CREATE UNIQUE INDEX UX_Admins_Username ON dbo.Admins(Username);
END
GO

IF OBJECT_ID('dbo.Students', 'U') IS NULL
BEGIN
  CREATE TABLE dbo.Students (
    StudentId           INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Students PRIMARY KEY,
    RegistrationNo      NVARCHAR(50) NULL,
    FullName            NVARCHAR(200) NOT NULL,
    Gender              NVARCHAR(20) NULL,
    DateOfBirth         DATE NULL,
    Phone               NVARCHAR(30) NULL,
    Email               NVARCHAR(200) NULL,
    BranchId            INT NULL,
    Username            NVARCHAR(100) NOT NULL,
    PasswordHash        VARBINARY(64) NOT NULL,
    PasswordSalt        VARBINARY(32) NOT NULL,
    IsActive            BIT NOT NULL CONSTRAINT DF_Students_IsActive DEFAULT (1),
    CreatedAtUtc        DATETIME2(0) NOT NULL CONSTRAINT DF_Students_CreatedAtUtc DEFAULT (SYSUTCDATETIME()),
    LastLoginAtUtc      DATETIME2(0) NULL,
    CONSTRAINT FK_Students_Branches FOREIGN KEY (BranchId) REFERENCES dbo.Branches(BranchId)
  );
  CREATE UNIQUE INDEX UX_Students_Username ON dbo.Students(Username);
  CREATE INDEX IX_Students_BranchId ON dbo.Students(BranchId);
END
GO

/* ===== Question Bank ===== */

IF OBJECT_ID('dbo.Questions', 'U') IS NULL
BEGIN
  CREATE TABLE dbo.Questions (
    QuestionId          BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Questions PRIMARY KEY,
    ChapterId           INT NOT NULL,
    DifficultyLevel     TINYINT NOT NULL, /* 1..5 */
    QuestionText        NVARCHAR(MAX) NOT NULL,
    OptionA             NVARCHAR(1000) NOT NULL,
    OptionB             NVARCHAR(1000) NOT NULL,
    OptionC             NVARCHAR(1000) NOT NULL,
    OptionD             NVARCHAR(1000) NOT NULL,
    CorrectAnswer       CHAR(1) NOT NULL, /* A/B/C/D */
    Status              NVARCHAR(30) NOT NULL CONSTRAINT DF_Questions_Status DEFAULT ('Approved'), /* PendingApproval/Approved/Rejected */
    IsActive            BIT NOT NULL CONSTRAINT DF_Questions_IsActive DEFAULT (1),
    CreatedAtUtc        DATETIME2(0) NOT NULL CONSTRAINT DF_Questions_CreatedAtUtc DEFAULT (SYSUTCDATETIME()),
    UpdatedAtUtc        DATETIME2(0) NULL,
    CONSTRAINT FK_Questions_Chapters FOREIGN KEY (ChapterId) REFERENCES dbo.Chapters(ChapterId),
    CONSTRAINT CK_Questions_CorrectAnswer CHECK (CorrectAnswer IN ('A','B','C','D')),
    CONSTRAINT CK_Questions_Difficulty CHECK (DifficultyLevel BETWEEN 1 AND 5),
    CONSTRAINT CK_Questions_Status CHECK (Status IN ('PendingApproval','Approved','Rejected'))
  );
  CREATE INDEX IX_Questions_Chapter_Approved ON dbo.Questions(ChapterId, Status, DifficultyLevel) INCLUDE (IsActive);
END
GO

/* ===== Bulk upload workflow ===== */

IF OBJECT_ID('dbo.QuestionUploads', 'U') IS NULL
BEGIN
  CREATE TABLE dbo.QuestionUploads (
    UploadId            BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_QuestionUploads PRIMARY KEY,
    UploadedByAdminId   INT NOT NULL,
    OriginalFileName    NVARCHAR(260) NOT NULL,
    UploadedAtUtc       DATETIME2(0) NOT NULL CONSTRAINT DF_QuestionUploads_UploadedAtUtc DEFAULT (SYSUTCDATETIME()),
    Status              NVARCHAR(30) NOT NULL CONSTRAINT DF_QuestionUploads_Status DEFAULT ('PendingApproval'), /* PendingApproval/Processed */
    CONSTRAINT FK_QuestionUploads_Admins FOREIGN KEY (UploadedByAdminId) REFERENCES dbo.Admins(AdminId),
    CONSTRAINT CK_QuestionUploads_Status CHECK (Status IN ('PendingApproval','Processed'))
  );
  CREATE INDEX IX_QuestionUploads_AdminId ON dbo.QuestionUploads(UploadedByAdminId);
END
GO

IF OBJECT_ID('dbo.QuestionUploadItems', 'U') IS NULL
BEGIN
  CREATE TABLE dbo.QuestionUploadItems (
    UploadItemId        BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_QuestionUploadItems PRIMARY KEY,
    UploadId            BIGINT NOT NULL,
    ChapterId           INT NOT NULL,
    DifficultyLevel     TINYINT NOT NULL,
    QuestionText        NVARCHAR(MAX) NOT NULL,
    OptionA             NVARCHAR(1000) NOT NULL,
    OptionB             NVARCHAR(1000) NOT NULL,
    OptionC             NVARCHAR(1000) NOT NULL,
    OptionD             NVARCHAR(1000) NOT NULL,
    CorrectAnswer       CHAR(1) NOT NULL,
    ValidationStatus    NVARCHAR(30) NOT NULL CONSTRAINT DF_QuestionUploadItems_ValidationStatus DEFAULT ('Pending'), /* Pending/Valid/Invalid */
    ValidationMessage   NVARCHAR(1000) NULL,
    ApprovalStatus      NVARCHAR(30) NOT NULL CONSTRAINT DF_QuestionUploadItems_ApprovalStatus DEFAULT ('PendingApproval'), /* PendingApproval/Approved/Rejected */
    ApprovedAtUtc       DATETIME2(0) NULL,
    CONSTRAINT FK_QuestionUploadItems_QuestionUploads FOREIGN KEY (UploadId) REFERENCES dbo.QuestionUploads(UploadId),
    CONSTRAINT FK_QuestionUploadItems_Chapters FOREIGN KEY (ChapterId) REFERENCES dbo.Chapters(ChapterId),
    CONSTRAINT CK_QuestionUploadItems_CorrectAnswer CHECK (CorrectAnswer IN ('A','B','C','D')),
    CONSTRAINT CK_QuestionUploadItems_Difficulty CHECK (DifficultyLevel BETWEEN 1 AND 5),
    CONSTRAINT CK_QuestionUploadItems_ValidationStatus CHECK (ValidationStatus IN ('Pending','Valid','Invalid')),
    CONSTRAINT CK_QuestionUploadItems_ApprovalStatus CHECK (ApprovalStatus IN ('PendingApproval','Approved','Rejected'))
  );
  CREATE INDEX IX_QuestionUploadItems_UploadId ON dbo.QuestionUploadItems(UploadId);
END
GO

/* ===== Tests / Exams ===== */

IF OBJECT_ID('dbo.Tests', 'U') IS NULL
BEGIN
  CREATE TABLE dbo.Tests (
    TestId              BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Tests PRIMARY KEY,
    StudentId           INT NOT NULL,
    Mode                NVARCHAR(20) NOT NULL, /* Learning/Exam */
    SubjectId           INT NULL,
    StartedAtUtc        DATETIME2(0) NOT NULL CONSTRAINT DF_Tests_StartedAtUtc DEFAULT (SYSUTCDATETIME()),
    SubmittedAtUtc      DATETIME2(0) NULL,
    DurationSeconds     INT NOT NULL,
    TotalQuestions      INT NOT NULL,
    Status              NVARCHAR(20) NOT NULL CONSTRAINT DF_Tests_Status DEFAULT ('InProgress'), /* InProgress/Submitted */
    ClientMachineName   NVARCHAR(128) NULL,
    ClientIp            NVARCHAR(50) NULL,
    CONSTRAINT FK_Tests_Students FOREIGN KEY (StudentId) REFERENCES dbo.Students(StudentId),
    CONSTRAINT FK_Tests_Subjects FOREIGN KEY (SubjectId) REFERENCES dbo.Subjects(SubjectId),
    CONSTRAINT CK_Tests_Mode CHECK (Mode IN ('Learning','Exam')),
    CONSTRAINT CK_Tests_Status CHECK (Status IN ('InProgress','Submitted')),
    CONSTRAINT CK_Tests_DurationSeconds CHECK (DurationSeconds > 0),
    CONSTRAINT CK_Tests_TotalQuestions CHECK (TotalQuestions > 0)
  );
  CREATE INDEX IX_Tests_StudentId_StartedAtUtc ON dbo.Tests(StudentId, StartedAtUtc DESC);
  CREATE INDEX IX_Tests_Status ON dbo.Tests(Status);
END
GO

IF OBJECT_ID('dbo.TestQuestions', 'U') IS NULL
BEGIN
  CREATE TABLE dbo.TestQuestions (
    TestQuestionId      BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_TestQuestions PRIMARY KEY,
    TestId              BIGINT NOT NULL,
    QuestionId          BIGINT NOT NULL,
    SequenceNo          INT NOT NULL,
    CONSTRAINT FK_TestQuestions_Tests FOREIGN KEY (TestId) REFERENCES dbo.Tests(TestId),
    CONSTRAINT FK_TestQuestions_Questions FOREIGN KEY (QuestionId) REFERENCES dbo.Questions(QuestionId)
  );
  CREATE UNIQUE INDEX UX_TestQuestions_Test_SequenceNo ON dbo.TestQuestions(TestId, SequenceNo);
  CREATE UNIQUE INDEX UX_TestQuestions_Test_QuestionId ON dbo.TestQuestions(TestId, QuestionId);
  CREATE INDEX IX_TestQuestions_TestId ON dbo.TestQuestions(TestId);
END
GO

IF OBJECT_ID('dbo.StudentAnswers', 'U') IS NULL
BEGIN
  CREATE TABLE dbo.StudentAnswers (
    StudentAnswerId     BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_StudentAnswers PRIMARY KEY,
    TestQuestionId      BIGINT NOT NULL,
    Visited             BIT NOT NULL CONSTRAINT DF_StudentAnswers_Visited DEFAULT (0),
    MarkedForReview     BIT NOT NULL CONSTRAINT DF_StudentAnswers_MarkedForReview DEFAULT (0),
    SelectedOption      CHAR(1) NULL, /* A/B/C/D */
    AnsweredAtUtc       DATETIME2(0) NULL,
    UpdatedAtUtc        DATETIME2(0) NOT NULL CONSTRAINT DF_StudentAnswers_UpdatedAtUtc DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT FK_StudentAnswers_TestQuestions FOREIGN KEY (TestQuestionId) REFERENCES dbo.TestQuestions(TestQuestionId),
    CONSTRAINT CK_StudentAnswers_SelectedOption CHECK (SelectedOption IS NULL OR SelectedOption IN ('A','B','C','D'))
  );
  CREATE UNIQUE INDEX UX_StudentAnswers_TestQuestionId ON dbo.StudentAnswers(TestQuestionId);
END
GO

IF OBJECT_ID('dbo.Results', 'U') IS NULL
BEGIN
  CREATE TABLE dbo.Results (
    ResultId            BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Results PRIMARY KEY,
    TestId              BIGINT NOT NULL,
    CorrectCount        INT NOT NULL,
    WrongCount          INT NOT NULL,
    UnattemptedCount    INT NOT NULL,
    Score               INT NOT NULL,
    TimeTakenSeconds    INT NOT NULL,
    ComputedAtUtc       DATETIME2(0) NOT NULL CONSTRAINT DF_Results_ComputedAtUtc DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT FK_Results_Tests FOREIGN KEY (TestId) REFERENCES dbo.Tests(TestId),
    CONSTRAINT CK_Results_NonNegative CHECK (CorrectCount >= 0 AND WrongCount >= 0 AND UnattemptedCount >= 0 AND Score >= 0 AND TimeTakenSeconds >= 0)
  );
  CREATE UNIQUE INDEX UX_Results_TestId ON dbo.Results(TestId);
END
GO

/* Optional: fast history queries */
IF OBJECT_ID('dbo.PerformanceSnapshots', 'U') IS NULL
BEGIN
  CREATE TABLE dbo.PerformanceSnapshots (
    SnapshotId          BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_PerformanceSnapshots PRIMARY KEY,
    StudentId           INT NOT NULL,
    SubjectId           INT NULL,
    ChapterId           INT NULL,
    SnapshotDate        DATE NOT NULL,
    AttemptedCount      INT NOT NULL,
    CorrectCount        INT NOT NULL,
    WrongCount          INT NOT NULL,
    AccuracyPercent     DECIMAL(5,2) NOT NULL,
    CreatedAtUtc        DATETIME2(0) NOT NULL CONSTRAINT DF_PerformanceSnapshots_CreatedAtUtc DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT FK_PerformanceSnapshots_Students FOREIGN KEY (StudentId) REFERENCES dbo.Students(StudentId),
    CONSTRAINT FK_PerformanceSnapshots_Subjects FOREIGN KEY (SubjectId) REFERENCES dbo.Subjects(SubjectId),
    CONSTRAINT FK_PerformanceSnapshots_Chapters FOREIGN KEY (ChapterId) REFERENCES dbo.Chapters(ChapterId)
  );
  CREATE INDEX IX_PerformanceSnapshots_Student_Date ON dbo.PerformanceSnapshots(StudentId, SnapshotDate DESC);
END
GO

/* Seed: default admin (CHANGE PASSWORD IMMEDIATELY)
   Password hashing is handled by application; this placeholder prevents accidental plaintext seeds.
*/


/*
  CBT v1 incremental script - Scheduled tests
*/

SET NOCOUNT ON;

IF OBJECT_ID('dbo.ScheduledTests', 'U') IS NULL
BEGIN
  CREATE TABLE dbo.ScheduledTests (
    ScheduledTestId     BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_ScheduledTests PRIMARY KEY,
    Title               NVARCHAR(200) NOT NULL,
    BranchId            INT NULL,
    SubjectId           INT NULL,
    SyllabusId          INT NULL,
    SectionId           INT NULL,
    ChapterId           INT NULL,
    DurationMinutes     INT NOT NULL,
    TotalQuestions      INT NOT NULL,
    StartAtUtc          DATETIME2(0) NOT NULL,
    EndAtUtc            DATETIME2(0) NOT NULL,
    IsActive            BIT NOT NULL CONSTRAINT DF_ScheduledTests_IsActive DEFAULT (1),
    CreatedByAdminId    INT NOT NULL,
    CreatedAtUtc        DATETIME2(0) NOT NULL CONSTRAINT DF_ScheduledTests_CreatedAtUtc DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT FK_ScheduledTests_Branches FOREIGN KEY (BranchId) REFERENCES dbo.Branches(BranchId),
    CONSTRAINT FK_ScheduledTests_Subjects FOREIGN KEY (SubjectId) REFERENCES dbo.Subjects(SubjectId),
    CONSTRAINT FK_ScheduledTests_Syllabi FOREIGN KEY (SyllabusId) REFERENCES dbo.Syllabi(SyllabusId),
    CONSTRAINT FK_ScheduledTests_Sections FOREIGN KEY (SectionId) REFERENCES dbo.Sections(SectionId),
    CONSTRAINT FK_ScheduledTests_Chapters FOREIGN KEY (ChapterId) REFERENCES dbo.Chapters(ChapterId),
    CONSTRAINT FK_ScheduledTests_Admins FOREIGN KEY (CreatedByAdminId) REFERENCES dbo.Admins(AdminId)
  );
  CREATE INDEX IX_ScheduledTests_ActiveWindow ON dbo.ScheduledTests(IsActive, StartAtUtc, EndAtUtc);
END
GO

IF COL_LENGTH('dbo.ScheduledTests', 'BranchId') IS NULL
BEGIN
  ALTER TABLE dbo.ScheduledTests ADD BranchId INT NULL;
  ALTER TABLE dbo.ScheduledTests
    ADD CONSTRAINT FK_ScheduledTests_Branches FOREIGN KEY (BranchId) REFERENCES dbo.Branches(BranchId);
  CREATE INDEX IX_ScheduledTests_BranchId ON dbo.ScheduledTests(BranchId);
END
GO

IF COL_LENGTH('dbo.ScheduledTests', 'SyllabusId') IS NULL
BEGIN
  ALTER TABLE dbo.ScheduledTests ADD SyllabusId INT NULL;
  ALTER TABLE dbo.ScheduledTests
    ADD CONSTRAINT FK_ScheduledTests_Syllabi FOREIGN KEY (SyllabusId) REFERENCES dbo.Syllabi(SyllabusId);
  CREATE INDEX IX_ScheduledTests_SyllabusId ON dbo.ScheduledTests(SyllabusId);
END
GO

IF COL_LENGTH('dbo.ScheduledTests', 'SectionId') IS NULL
BEGIN
  ALTER TABLE dbo.ScheduledTests ADD SectionId INT NULL;
  ALTER TABLE dbo.ScheduledTests
    ADD CONSTRAINT FK_ScheduledTests_Sections FOREIGN KEY (SectionId) REFERENCES dbo.Sections(SectionId);
  CREATE INDEX IX_ScheduledTests_SectionId ON dbo.ScheduledTests(SectionId);
END
GO

IF COL_LENGTH('dbo.ScheduledTests', 'ChapterId') IS NULL
BEGIN
  ALTER TABLE dbo.ScheduledTests ADD ChapterId INT NULL;
  ALTER TABLE dbo.ScheduledTests
    ADD CONSTRAINT FK_ScheduledTests_Chapters FOREIGN KEY (ChapterId) REFERENCES dbo.Chapters(ChapterId);
  CREATE INDEX IX_ScheduledTests_ChapterId ON dbo.ScheduledTests(ChapterId);
END
GO

IF COL_LENGTH('dbo.Tests', 'ScheduledTestId') IS NULL
BEGIN
  ALTER TABLE dbo.Tests ADD ScheduledTestId BIGINT NULL;
  ALTER TABLE dbo.Tests
    ADD CONSTRAINT FK_Tests_ScheduledTests FOREIGN KEY (ScheduledTestId) REFERENCES dbo.ScheduledTests(ScheduledTestId);
  CREATE INDEX IX_Tests_ScheduledTestId ON dbo.Tests(ScheduledTestId);
END
GO

IF OBJECT_ID('dbo.ScheduledTestQuestions', 'U') IS NULL
BEGIN
  CREATE TABLE dbo.ScheduledTestQuestions (
    ScheduledTestQuestionId BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_ScheduledTestQuestions PRIMARY KEY,
    ScheduledTestId         BIGINT NOT NULL,
    QuestionId              BIGINT NOT NULL,
    CONSTRAINT FK_ScheduledTestQuestions_ScheduledTests FOREIGN KEY (ScheduledTestId) REFERENCES dbo.ScheduledTests(ScheduledTestId),
    CONSTRAINT FK_ScheduledTestQuestions_Questions FOREIGN KEY (QuestionId) REFERENCES dbo.Questions(QuestionId)
  );
  CREATE INDEX IX_ScheduledTestQuestions_ScheduledTestId ON dbo.ScheduledTestQuestions(ScheduledTestId);
  CREATE UNIQUE INDEX UX_ScheduledTestQuestions_ScheduledTest_Question ON dbo.ScheduledTestQuestions(ScheduledTestId, QuestionId);
END
GO


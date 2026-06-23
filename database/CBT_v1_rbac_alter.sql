/*
  CBT v1 incremental RBAC + workflow ALTER script.
  Applies on existing CBT_V1 without dropping current tables.
*/

SET NOCOUNT ON;

IF OBJECT_ID('dbo.UserAccounts', 'U') IS NULL
BEGIN
  CREATE TABLE dbo.UserAccounts (
    UserId           INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_UserAccounts PRIMARY KEY,
    FullName         NVARCHAR(200) NOT NULL,
    Username         NVARCHAR(100) NOT NULL,
    PasswordHash     VARBINARY(64) NOT NULL,
    PasswordSalt     VARBINARY(32) NOT NULL,
    Email            NVARCHAR(200) NULL,
    IsActive         BIT NOT NULL CONSTRAINT DF_UserAccounts_IsActive DEFAULT (1),
    CreatedAtUtc     DATETIME2(0) NOT NULL CONSTRAINT DF_UserAccounts_CreatedAtUtc DEFAULT (SYSUTCDATETIME()),
    LastLoginAtUtc   DATETIME2(0) NULL
  );
  CREATE UNIQUE INDEX UX_UserAccounts_Username ON dbo.UserAccounts(Username);
END
GO

IF OBJECT_ID('dbo.Roles', 'U') IS NULL
BEGIN
  CREATE TABLE dbo.Roles (
    RoleId           INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Roles PRIMARY KEY,
    RoleCode         NVARCHAR(50) NOT NULL,
    RoleName         NVARCHAR(100) NOT NULL,
    IsActive         BIT NOT NULL CONSTRAINT DF_Roles_IsActive DEFAULT (1)
  );
  CREATE UNIQUE INDEX UX_Roles_RoleCode ON dbo.Roles(RoleCode);
END
GO

IF OBJECT_ID('dbo.UserRoles', 'U') IS NULL
BEGIN
  CREATE TABLE dbo.UserRoles (
    UserRoleId       BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_UserRoles PRIMARY KEY,
    UserId           INT NOT NULL,
    RoleId           INT NOT NULL,
    AssignedAtUtc    DATETIME2(0) NOT NULL CONSTRAINT DF_UserRoles_AssignedAtUtc DEFAULT (SYSUTCDATETIME()),
    IsActive         BIT NOT NULL CONSTRAINT DF_UserRoles_IsActive DEFAULT (1),
    CONSTRAINT FK_UserRoles_UserAccounts FOREIGN KEY (UserId) REFERENCES dbo.UserAccounts(UserId),
    CONSTRAINT FK_UserRoles_Roles FOREIGN KEY (RoleId) REFERENCES dbo.Roles(RoleId)
  );
  CREATE UNIQUE INDEX UX_UserRoles_User_Role ON dbo.UserRoles(UserId, RoleId);
END
GO

IF OBJECT_ID('dbo.PendingQuestions', 'U') IS NULL
BEGIN
  CREATE TABLE dbo.PendingQuestions (
    PendingQuestionId  BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_PendingQuestions PRIMARY KEY,
    SubjectId          INT NOT NULL,
    ChapterId          INT NOT NULL,
    QuestionText       NVARCHAR(MAX) NOT NULL,
    OptionA            NVARCHAR(1000) NOT NULL,
    OptionB            NVARCHAR(1000) NOT NULL,
    OptionC            NVARCHAR(1000) NOT NULL,
    OptionD            NVARCHAR(1000) NOT NULL,
    CorrectAnswer      CHAR(1) NOT NULL,
    DifficultyLevel    TINYINT NOT NULL CONSTRAINT DF_PendingQuestions_Difficulty DEFAULT (1),
    CreatedByUserId    INT NOT NULL,
    Status             NVARCHAR(20) NOT NULL CONSTRAINT DF_PendingQuestions_Status DEFAULT ('Pending'),
    FacultyFeedback    NVARCHAR(500) NULL,
    ReviewedByUserId   INT NULL,
    CreatedAtUtc       DATETIME2(0) NOT NULL CONSTRAINT DF_PendingQuestions_CreatedAtUtc DEFAULT (SYSUTCDATETIME()),
    ReviewedAtUtc      DATETIME2(0) NULL,
    CONSTRAINT FK_PendingQuestions_Subjects FOREIGN KEY (SubjectId) REFERENCES dbo.Subjects(SubjectId),
    CONSTRAINT FK_PendingQuestions_Chapters FOREIGN KEY (ChapterId) REFERENCES dbo.Chapters(ChapterId),
    CONSTRAINT FK_PendingQuestions_CreatedBy FOREIGN KEY (CreatedByUserId) REFERENCES dbo.UserAccounts(UserId),
    CONSTRAINT FK_PendingQuestions_ReviewedBy FOREIGN KEY (ReviewedByUserId) REFERENCES dbo.UserAccounts(UserId),
    CONSTRAINT CK_PendingQuestions_CorrectAnswer CHECK (CorrectAnswer IN ('A','B','C','D')),
    CONSTRAINT CK_PendingQuestions_Status CHECK (Status IN ('Pending','Approved','Rejected'))
  );
  CREATE INDEX IX_PendingQuestions_Status ON dbo.PendingQuestions(Status, CreatedAtUtc DESC);
END
GO

MERGE dbo.Roles AS t
USING (VALUES
 ('ADMIN','Administrator'),
 ('FACULTY','Faculty'),
 ('GUEST','Guest'),
 ('STUDENT','Student')
) AS s(RoleCode, RoleName)
ON t.RoleCode = s.RoleCode
WHEN MATCHED THEN UPDATE SET t.RoleName = s.RoleName, t.IsActive = 1
WHEN NOT MATCHED THEN INSERT(RoleCode, RoleName, IsActive) VALUES (s.RoleCode, s.RoleName, 1);
GO


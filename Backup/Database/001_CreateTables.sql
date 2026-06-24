IF DB_ID(N'CommentManagerDemo') IS NULL
BEGIN
    CREATE DATABASE CommentManagerDemo;
END;
GO

USE CommentManagerDemo;
GO

IF OBJECT_ID(N'dbo.ReminderLog', N'U') IS NOT NULL DROP TABLE dbo.ReminderLog;
IF OBJECT_ID(N'dbo.EmployeeReplies', N'U') IS NOT NULL DROP TABLE dbo.EmployeeReplies;
IF OBJECT_ID(N'dbo.ReviewerComments', N'U') IS NOT NULL DROP TABLE dbo.ReviewerComments;
IF OBJECT_ID(N'dbo.ReviewerAssignments', N'U') IS NOT NULL DROP TABLE dbo.ReviewerAssignments;
IF OBJECT_ID(N'dbo.Reports', N'U') IS NOT NULL DROP TABLE dbo.Reports;
IF OBJECT_ID(N'dbo.Users', N'U') IS NOT NULL DROP TABLE dbo.Users;
GO

CREATE TABLE dbo.Users
(
    UserId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Users PRIMARY KEY,
    UserName NVARCHAR(100) NOT NULL,
    Email NVARCHAR(255) NOT NULL,
    RoleName NVARCHAR(30) NOT NULL,
    IsActive BIT NOT NULL CONSTRAINT DF_Users_IsActive DEFAULT (1),
    CreatedAtUtc DATETIME2(0) NOT NULL CONSTRAINT DF_Users_CreatedAtUtc DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT UQ_Users_Email UNIQUE (Email),
    CONSTRAINT CK_Users_RoleName CHECK (RoleName IN (N'Employee', N'Reviewer', N'Admin'))
);
GO

CREATE TABLE dbo.Reports
(
    ReportId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Reports PRIMARY KEY,
    SubmitterUserId INT NOT NULL,
    Title NVARCHAR(200) NOT NULL,
    ReportBody NVARCHAR(MAX) NULL,
    ReviewStatus NVARCHAR(30) NOT NULL CONSTRAINT DF_Reports_ReviewStatus DEFAULT (N'Submitted'),
    SubmittedAtUtc DATETIME2(0) NOT NULL CONSTRAINT DF_Reports_SubmittedAtUtc DEFAULT (SYSUTCDATETIME()),
    ClosedAtUtc DATETIME2(0) NULL,
    ClosedByUserId INT NULL,
    CONSTRAINT FK_Reports_Submitter FOREIGN KEY (SubmitterUserId) REFERENCES dbo.Users(UserId),
    CONSTRAINT FK_Reports_ClosedBy FOREIGN KEY (ClosedByUserId) REFERENCES dbo.Users(UserId),
    CONSTRAINT CK_Reports_ReviewStatus CHECK (ReviewStatus IN (N'Submitted', N'InReview', N'Closed')),
    CONSTRAINT CK_Reports_ClosedFields CHECK
    (
        (ReviewStatus = N'Closed' AND ClosedAtUtc IS NOT NULL AND ClosedByUserId IS NOT NULL)
        OR
        (ReviewStatus <> N'Closed' AND ClosedAtUtc IS NULL AND ClosedByUserId IS NULL)
    )
);
GO

CREATE TABLE dbo.ReviewerAssignments
(
    AssignmentId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_ReviewerAssignments PRIMARY KEY,
    ReportId INT NOT NULL,
    ReviewerUserId INT NOT NULL,
    AssignedAtUtc DATETIME2(0) NOT NULL CONSTRAINT DF_ReviewerAssignments_AssignedAtUtc DEFAULT (SYSUTCDATETIME()),
    IsActive BIT NOT NULL CONSTRAINT DF_ReviewerAssignments_IsActive DEFAULT (1),
    CONSTRAINT FK_ReviewerAssignments_Report FOREIGN KEY (ReportId) REFERENCES dbo.Reports(ReportId),
    CONSTRAINT FK_ReviewerAssignments_Reviewer FOREIGN KEY (ReviewerUserId) REFERENCES dbo.Users(UserId),
    CONSTRAINT UQ_ReviewerAssignments_ReportReviewer UNIQUE (ReportId, ReviewerUserId)
);
GO

CREATE TABLE dbo.ReviewerComments
(
    ReviewerCommentId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_ReviewerComments PRIMARY KEY,
    ReportId INT NOT NULL,
    ReviewerUserId INT NOT NULL,
    CommentText NVARCHAR(MAX) NOT NULL,
    IsUnreadByEmployee BIT NOT NULL CONSTRAINT DF_ReviewerComments_IsUnreadByEmployee DEFAULT (1),
    HasEmployeeReply BIT NOT NULL CONSTRAINT DF_ReviewerComments_HasEmployeeReply DEFAULT (0),
    CreatedAtUtc DATETIME2(0) NOT NULL CONSTRAINT DF_ReviewerComments_CreatedAtUtc DEFAULT (SYSUTCDATETIME()),
    LastReminderAtUtc DATETIME2(0) NULL,
    ReminderCount INT NOT NULL CONSTRAINT DF_ReviewerComments_ReminderCount DEFAULT (0),
    CONSTRAINT FK_ReviewerComments_Report FOREIGN KEY (ReportId) REFERENCES dbo.Reports(ReportId),
    CONSTRAINT FK_ReviewerComments_Reviewer FOREIGN KEY (ReviewerUserId) REFERENCES dbo.Users(UserId),
    CONSTRAINT CK_ReviewerComments_ReminderCount CHECK (ReminderCount >= 0)
);
GO

CREATE TABLE dbo.EmployeeReplies
(
    EmployeeReplyId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_EmployeeReplies PRIMARY KEY,
    ReviewerCommentId INT NOT NULL,
    ReportId INT NOT NULL,
    EmployeeUserId INT NOT NULL,
    ReplyText NVARCHAR(MAX) NOT NULL,
    IsUnreadByReviewer BIT NOT NULL CONSTRAINT DF_EmployeeReplies_IsUnreadByReviewer DEFAULT (1),
    CreatedAtUtc DATETIME2(0) NOT NULL CONSTRAINT DF_EmployeeReplies_CreatedAtUtc DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT FK_EmployeeReplies_ReviewerComment FOREIGN KEY (ReviewerCommentId) REFERENCES dbo.ReviewerComments(ReviewerCommentId),
    CONSTRAINT FK_EmployeeReplies_Report FOREIGN KEY (ReportId) REFERENCES dbo.Reports(ReportId),
    CONSTRAINT FK_EmployeeReplies_Employee FOREIGN KEY (EmployeeUserId) REFERENCES dbo.Users(UserId)
);
GO

CREATE TABLE dbo.ReminderLog
(
    ReminderLogId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_ReminderLog PRIMARY KEY,
    ReviewerCommentId INT NOT NULL,
    ReportId INT NOT NULL,
    SentByReviewerUserId INT NOT NULL,
    ReminderMessage NVARCHAR(500) NULL,
    SentAtUtc DATETIME2(0) NOT NULL CONSTRAINT DF_ReminderLog_SentAtUtc DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT FK_ReminderLog_ReviewerComment FOREIGN KEY (ReviewerCommentId) REFERENCES dbo.ReviewerComments(ReviewerCommentId),
    CONSTRAINT FK_ReminderLog_Report FOREIGN KEY (ReportId) REFERENCES dbo.Reports(ReportId),
    CONSTRAINT FK_ReminderLog_SentByReviewer FOREIGN KEY (SentByReviewerUserId) REFERENCES dbo.Users(UserId)
);
GO

CREATE INDEX IX_Reports_Submitter_Status ON dbo.Reports(SubmitterUserId, ReviewStatus);
CREATE INDEX IX_ReviewerAssignments_Reviewer ON dbo.ReviewerAssignments(ReviewerUserId, IsActive);
CREATE INDEX IX_ReviewerComments_Report ON dbo.ReviewerComments(ReportId, CreatedAtUtc);
CREATE INDEX IX_ReviewerComments_UnreadEmployee ON dbo.ReviewerComments(ReportId, IsUnreadByEmployee);
CREATE INDEX IX_ReviewerComments_ReminderCandidates ON dbo.ReviewerComments(ReviewerUserId, HasEmployeeReply, CreatedAtUtc);
CREATE INDEX IX_EmployeeReplies_Comment ON dbo.EmployeeReplies(ReviewerCommentId, CreatedAtUtc);
CREATE INDEX IX_EmployeeReplies_UnreadReviewer ON dbo.EmployeeReplies(ReportId, IsUnreadByReviewer);
GO

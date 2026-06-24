USE CommentManagerDemo;
GO

INSERT INTO dbo.Users (UserName, Email, RoleName)
VALUES
    (N'Alice Employee', N'alice.employee@example.com', N'Employee'),
    (N'Ben Employee', N'ben.employee@example.com', N'Employee'),
    (N'Rita Reviewer', N'rita.reviewer@example.com', N'Reviewer'),
    (N'Noah Reviewer', N'noah.reviewer@example.com', N'Reviewer'),
    (N'Ada Admin', N'ada.admin@example.com', N'Admin');
GO

INSERT INTO dbo.Reports (SubmitterUserId, Title, ReportBody, ReviewStatus, SubmittedAtUtc)
VALUES
    (1, N'Q1 Expense Summary', N'Expense summary for Q1 with department totals.', N'InReview', DATEADD(DAY, -8, SYSUTCDATETIME())),
    (1, N'Customer Feedback Rollup', N'Monthly customer feedback analysis.', N'InReview', DATEADD(DAY, -3, SYSUTCDATETIME())),
    (2, N'Operational Risk Report', N'Risk report for operations review.', N'Submitted', DATEADD(DAY, -1, SYSUTCDATETIME()));
GO

INSERT INTO dbo.ReviewerAssignments (ReportId, ReviewerUserId, AssignedAtUtc)
VALUES
    (1, 3, DATEADD(DAY, -8, SYSUTCDATETIME())),
    (2, 3, DATEADD(DAY, -3, SYSUTCDATETIME())),
    (3, 4, DATEADD(DAY, -1, SYSUTCDATETIME()));
GO

INSERT INTO dbo.ReviewerComments
(
    ReportId,
    ReviewerUserId,
    CommentText,
    IsUnreadByEmployee,
    HasEmployeeReply,
    CreatedAtUtc,
    LastReminderAtUtc,
    ReminderCount
)
VALUES
    (1, 3, N'Please attach the missing vendor invoice for the travel section.', 0, 1, DATEADD(DAY, -7, SYSUTCDATETIME()), NULL, 0),
    (1, 3, N'Please clarify why software costs increased in March.', 1, 0, DATEADD(DAY, -6, SYSUTCDATETIME()), DATEADD(DAY, -1, SYSUTCDATETIME()), 1),
    (2, 3, N'Can you add the response count by region?', 1, 0, DATEADD(DAY, -2, SYSUTCDATETIME()), NULL, 0),
    (3, 4, N'Please include the mitigation owner for each high risk item.', 1, 0, DATEADD(HOUR, -12, SYSUTCDATETIME()), NULL, 0);
GO

INSERT INTO dbo.EmployeeReplies
(
    ReviewerCommentId,
    ReportId,
    EmployeeUserId,
    ReplyText,
    IsUnreadByReviewer,
    CreatedAtUtc
)
VALUES
    (1, 1, 1, N'I uploaded the vendor invoice and updated the attachment list.', 1, DATEADD(DAY, -5, SYSUTCDATETIME()));
GO

INSERT INTO dbo.ReminderLog
(
    ReviewerCommentId,
    ReportId,
    SentByReviewerUserId,
    ReminderMessage,
    SentAtUtc
)
VALUES
    (2, 1, 3, N'Please reply to the March software cost question.', DATEADD(DAY, -1, SYSUTCDATETIME()));
GO

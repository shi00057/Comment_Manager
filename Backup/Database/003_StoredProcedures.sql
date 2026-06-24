USE CommentManagerDemo;
GO

CREATE OR ALTER PROCEDURE dbo.usp_GetEmployeeDashboardCounts
    @EmployeeUserId INT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        OpenReportCount = COALESCE(SUM(CASE WHEN r.ReviewStatus <> N'Closed' THEN 1 ELSE 0 END), 0),
        UnreadReviewerCommentCount = (
            SELECT COUNT(*)
            FROM dbo.ReviewerComments rc
            INNER JOIN dbo.Reports rr ON rr.ReportId = rc.ReportId
            WHERE rr.SubmitterUserId = @EmployeeUserId
              AND rr.ReviewStatus <> N'Closed'
              AND rc.IsUnreadByEmployee = 1
        )
    FROM dbo.Reports r
    WHERE r.SubmitterUserId = @EmployeeUserId;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_GetReviewerDashboardCounts
    @ReviewerUserId INT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        AssignedOpenReportCount = COUNT(DISTINCT CASE WHEN r.ReviewStatus <> N'Closed' THEN r.ReportId END),
        UnreadEmployeeReplyCount = (
            SELECT COUNT(*)
            FROM dbo.EmployeeReplies er
            INNER JOIN dbo.Reports rr ON rr.ReportId = er.ReportId
            INNER JOIN dbo.ReviewerAssignments aa ON aa.ReportId = rr.ReportId
            WHERE aa.ReviewerUserId = @ReviewerUserId
              AND aa.IsActive = 1
              AND rr.ReviewStatus <> N'Closed'
              AND er.IsUnreadByReviewer = 1
        ),
        ReminderCandidateCount = (
            SELECT COUNT(*)
            FROM dbo.ReviewerComments rc
            INNER JOIN dbo.Reports rr ON rr.ReportId = rc.ReportId
            WHERE rc.ReviewerUserId = @ReviewerUserId
              AND rr.ReviewStatus <> N'Closed'
              AND rc.HasEmployeeReply = 0
              AND rc.CreatedAtUtc <= DATEADD(DAY, -5, SYSUTCDATETIME())
        )
    FROM dbo.ReviewerAssignments a
    INNER JOIN dbo.Reports r ON r.ReportId = a.ReportId
    WHERE a.ReviewerUserId = @ReviewerUserId
      AND a.IsActive = 1;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_GetReportsForEmployee
    @EmployeeUserId INT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        r.ReportId,
        r.Title,
        r.ReviewStatus,
        r.SubmittedAtUtc,
        r.ClosedAtUtc,
        UnreadReviewerCommentCount = COUNT(CASE WHEN rc.IsUnreadByEmployee = 1 THEN 1 END)
    FROM dbo.Reports r
    LEFT JOIN dbo.ReviewerComments rc ON rc.ReportId = r.ReportId
    WHERE r.SubmitterUserId = @EmployeeUserId
    GROUP BY r.ReportId, r.Title, r.ReviewStatus, r.SubmittedAtUtc, r.ClosedAtUtc
    ORDER BY r.SubmittedAtUtc DESC;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_GetReportsForReviewer
    @ReviewerUserId INT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        r.ReportId,
        r.Title,
        SubmitterName = u.UserName,
        r.ReviewStatus,
        r.SubmittedAtUtc,
        r.ClosedAtUtc,
        UnreadEmployeeReplyCount = COUNT(CASE WHEN er.IsUnreadByReviewer = 1 THEN 1 END)
    FROM dbo.ReviewerAssignments a
    INNER JOIN dbo.Reports r ON r.ReportId = a.ReportId
    INNER JOIN dbo.Users u ON u.UserId = r.SubmitterUserId
    LEFT JOIN dbo.EmployeeReplies er ON er.ReportId = r.ReportId
    WHERE a.ReviewerUserId = @ReviewerUserId
      AND a.IsActive = 1
    GROUP BY r.ReportId, r.Title, u.UserName, r.ReviewStatus, r.SubmittedAtUtc, r.ClosedAtUtc
    ORDER BY r.SubmittedAtUtc DESC;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_CreateReport
    @SubmitterUserId INT,
    @Title NVARCHAR(200),
    @ReportBody NVARCHAR(MAX) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    INSERT INTO dbo.Reports (SubmitterUserId, Title, ReportBody)
    VALUES (@SubmitterUserId, @Title, @ReportBody);

    SELECT SCOPE_IDENTITY() AS ReportId;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_GetReportById
    @ReportId INT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        r.ReportId,
        r.SubmitterUserId,
        SubmitterName = u.UserName,
        r.Title,
        r.ReportBody,
        r.ReviewStatus,
        r.SubmittedAtUtc,
        r.ClosedAtUtc,
        r.ClosedByUserId
    FROM dbo.Reports r
    INNER JOIN dbo.Users u ON u.UserId = r.SubmitterUserId
    WHERE r.ReportId = @ReportId;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_UpdateReport
    @ReportId INT,
    @SubmitterUserId INT,
    @Title NVARCHAR(200),
    @ReportBody NVARCHAR(MAX) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE dbo.Reports
    SET Title = @Title,
        ReportBody = @ReportBody
    WHERE ReportId = @ReportId
      AND SubmitterUserId = @SubmitterUserId
      AND ReviewStatus <> N'Closed';

    IF @@ROWCOUNT = 0
    BEGIN
        THROW 50008, 'Report was not found or is closed.', 1;
    END;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_DeleteReport
    @ReportId INT,
    @SubmitterUserId INT
AS
BEGIN
    SET NOCOUNT ON;

    IF NOT EXISTS
    (
        SELECT 1
        FROM dbo.Reports
        WHERE ReportId = @ReportId
          AND SubmitterUserId = @SubmitterUserId
          AND ReviewStatus <> N'Closed'
    )
    BEGIN
        THROW 50009, 'Report was not found or is closed.', 1;
    END;

    BEGIN TRANSACTION;

    DELETE rl
    FROM dbo.ReminderLog rl
    WHERE rl.ReportId = @ReportId;

    DELETE er
    FROM dbo.EmployeeReplies er
    WHERE er.ReportId = @ReportId;

    DELETE rc
    FROM dbo.ReviewerComments rc
    WHERE rc.ReportId = @ReportId;

    DELETE ra
    FROM dbo.ReviewerAssignments ra
    WHERE ra.ReportId = @ReportId;

    DELETE r
    FROM dbo.Reports r
    WHERE r.ReportId = @ReportId
      AND r.SubmitterUserId = @SubmitterUserId;

    COMMIT TRANSACTION;
END;
GO
CREATE OR ALTER PROCEDURE dbo.usp_AssignReviewer
    @ReportId INT,
    @ReviewerUserId INT
AS
BEGIN
    SET NOCOUNT ON;

    IF NOT EXISTS (SELECT 1 FROM dbo.Reports WHERE ReportId = @ReportId AND ReviewStatus <> N'Closed')
    BEGIN
        THROW 50001, 'Report not found or is closed.', 1;
    END;

    IF NOT EXISTS (SELECT 1 FROM dbo.Users WHERE UserId = @ReviewerUserId AND RoleName = N'Reviewer')
    BEGIN
        THROW 50002, 'Reviewer not found.', 1;
    END;

    INSERT INTO dbo.ReviewerAssignments (ReportId, ReviewerUserId)
    VALUES (@ReportId, @ReviewerUserId);

    UPDATE dbo.Reports
    SET ReviewStatus = N'InReview'
    WHERE ReportId = @ReportId
      AND ReviewStatus = N'Submitted';
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_AddReviewerComment
    @ReportId INT,
    @ReviewerUserId INT,
    @CommentText NVARCHAR(MAX)
AS
BEGIN
    SET NOCOUNT ON;

    IF EXISTS (SELECT 1 FROM dbo.Reports WHERE ReportId = @ReportId AND ReviewStatus = N'Closed')
    BEGIN
        THROW 50003, 'Cannot add comments to a closed report.', 1;
    END;

    IF NOT EXISTS
    (
        SELECT 1
        FROM dbo.ReviewerAssignments
        WHERE ReportId = @ReportId
          AND ReviewerUserId = @ReviewerUserId
          AND IsActive = 1
    )
    BEGIN
        THROW 50004, 'Reviewer is not assigned to this report.', 1;
    END;

    INSERT INTO dbo.ReviewerComments (ReportId, ReviewerUserId, CommentText)
    VALUES (@ReportId, @ReviewerUserId, @CommentText);

    SELECT SCOPE_IDENTITY() AS ReviewerCommentId;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_AddEmployeeReply
    @ReviewerCommentId INT,
    @EmployeeUserId INT,
    @ReplyText NVARCHAR(MAX)
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @ReportId INT;

    SELECT @ReportId = rc.ReportId
    FROM dbo.ReviewerComments rc
    INNER JOIN dbo.Reports r ON r.ReportId = rc.ReportId
    WHERE rc.ReviewerCommentId = @ReviewerCommentId
      AND r.SubmitterUserId = @EmployeeUserId
      AND r.ReviewStatus <> N'Closed';

    IF @ReportId IS NULL
    BEGIN
        THROW 50005, 'Cannot reply to this comment.', 1;
    END;

    INSERT INTO dbo.EmployeeReplies (ReviewerCommentId, ReportId, EmployeeUserId, ReplyText)
    VALUES (@ReviewerCommentId, @ReportId, @EmployeeUserId, @ReplyText);

    UPDATE dbo.ReviewerComments
    SET HasEmployeeReply = 1,
        IsUnreadByEmployee = 0
    WHERE ReviewerCommentId = @ReviewerCommentId;

    SELECT SCOPE_IDENTITY() AS EmployeeReplyId;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_GetReportThread
    @ReportId INT,
    @CurrentUserId INT
AS
BEGIN
    SET NOCOUNT ON;

    IF EXISTS
    (
        SELECT 1
        FROM dbo.Reports
        WHERE ReportId = @ReportId
          AND SubmitterUserId = @CurrentUserId
    )
    BEGIN
        UPDATE dbo.ReviewerComments
        SET IsUnreadByEmployee = 0
        WHERE ReportId = @ReportId
          AND IsUnreadByEmployee = 1;
    END;

    IF EXISTS
    (
        SELECT 1
        FROM dbo.ReviewerAssignments
        WHERE ReportId = @ReportId
          AND ReviewerUserId = @CurrentUserId
          AND IsActive = 1
    )
    BEGIN
        UPDATE dbo.EmployeeReplies
        SET IsUnreadByReviewer = 0
        WHERE ReportId = @ReportId
          AND IsUnreadByReviewer = 1;
    END;

    SELECT
        rc.ReviewerCommentId,
        rc.ReportId,
        rc.ReviewerUserId,
        ReviewerName = reviewer.UserName,
        rc.CommentText,
        rc.IsUnreadByEmployee,
        rc.HasEmployeeReply,
        rc.CreatedAtUtc,
        rc.LastReminderAtUtc,
        rc.ReminderCount
    FROM dbo.ReviewerComments rc
    INNER JOIN dbo.Users reviewer ON reviewer.UserId = rc.ReviewerUserId
    WHERE rc.ReportId = @ReportId
    ORDER BY rc.CreatedAtUtc;

    SELECT
        er.EmployeeReplyId,
        er.ReviewerCommentId,
        er.ReportId,
        er.EmployeeUserId,
        EmployeeName = employee.UserName,
        er.ReplyText,
        er.IsUnreadByReviewer,
        er.CreatedAtUtc
    FROM dbo.EmployeeReplies er
    INNER JOIN dbo.Users employee ON employee.UserId = er.EmployeeUserId
    WHERE er.ReportId = @ReportId
    ORDER BY er.CreatedAtUtc;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_GetReminderCandidates
    @ReviewerUserId INT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        rc.ReviewerCommentId,
        rc.ReportId,
        r.Title,
        SubmitterName = u.UserName,
        rc.CommentText,
        rc.CreatedAtUtc,
        rc.LastReminderAtUtc,
        rc.ReminderCount
    FROM dbo.ReviewerComments rc
    INNER JOIN dbo.Reports r ON r.ReportId = rc.ReportId
    INNER JOIN dbo.Users u ON u.UserId = r.SubmitterUserId
    WHERE rc.ReviewerUserId = @ReviewerUserId
      AND r.ReviewStatus <> N'Closed'
      AND rc.HasEmployeeReply = 0
      AND rc.CreatedAtUtc <= DATEADD(DAY, -5, SYSUTCDATETIME())
    ORDER BY rc.CreatedAtUtc;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_SendReminder
    @ReviewerCommentId INT,
    @ReviewerUserId INT,
    @ReminderMessage NVARCHAR(500) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @ReportId INT;

    SELECT @ReportId = rc.ReportId
    FROM dbo.ReviewerComments rc
    INNER JOIN dbo.Reports r ON r.ReportId = rc.ReportId
    WHERE rc.ReviewerCommentId = @ReviewerCommentId
      AND rc.ReviewerUserId = @ReviewerUserId
      AND rc.HasEmployeeReply = 0
      AND rc.CreatedAtUtc <= DATEADD(DAY, -5, SYSUTCDATETIME())
      AND r.ReviewStatus <> N'Closed';

    IF @ReportId IS NULL
    BEGIN
        THROW 50006, 'Reminder is not available for this comment.', 1;
    END;

    UPDATE dbo.ReviewerComments
    SET LastReminderAtUtc = SYSUTCDATETIME(),
        ReminderCount = ReminderCount + 1
    WHERE ReviewerCommentId = @ReviewerCommentId;

    INSERT INTO dbo.ReminderLog
    (
        ReviewerCommentId,
        ReportId,
        SentByReviewerUserId,
        ReminderMessage
    )
    VALUES
    (
        @ReviewerCommentId,
        @ReportId,
        @ReviewerUserId,
        @ReminderMessage
    );
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_CloseReportReview
    @ReportId INT,
    @ReviewerUserId INT
AS
BEGIN
    SET NOCOUNT ON;

    IF NOT EXISTS
    (
        SELECT 1
        FROM dbo.ReviewerAssignments
        WHERE ReportId = @ReportId
          AND ReviewerUserId = @ReviewerUserId
          AND IsActive = 1
    )
    BEGIN
        THROW 50007, 'Reviewer is not assigned to this report.', 1;
    END;

    UPDATE dbo.Reports
    SET ReviewStatus = N'Closed',
        ClosedAtUtc = SYSUTCDATETIME(),
        ClosedByUserId = @ReviewerUserId
    WHERE ReportId = @ReportId
      AND ReviewStatus <> N'Closed';
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_GetEmployeeNotificationCounts
    @EmployeeUserId INT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        UnreadReviewerCommentCount = (
            SELECT COUNT(*)
            FROM dbo.ReviewerComments rc
            INNER JOIN dbo.Reports r ON r.ReportId = rc.ReportId
            WHERE r.SubmitterUserId = @EmployeeUserId
              AND r.ReviewStatus <> N'Closed'
              AND rc.IsUnreadByEmployee = 1
        ),
        WaitingForEmployeeReplyCount = (
            SELECT COUNT(*)
            FROM dbo.ReviewerComments rc
            INNER JOIN dbo.Reports r ON r.ReportId = rc.ReportId
            WHERE r.SubmitterUserId = @EmployeeUserId
              AND r.ReviewStatus <> N'Closed'
              AND rc.HasEmployeeReply = 0
        );
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_GetReviewerNotificationCounts
    @ReviewerUserId INT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        UnreadEmployeeReplyCount = (
            SELECT COUNT(*)
            FROM dbo.EmployeeReplies er
            INNER JOIN dbo.Reports r ON r.ReportId = er.ReportId
            INNER JOIN dbo.ReviewerAssignments a ON a.ReportId = r.ReportId
            WHERE a.ReviewerUserId = @ReviewerUserId
              AND a.IsActive = 1
              AND r.ReviewStatus <> N'Closed'
              AND er.IsUnreadByReviewer = 1
        ),
        WaitingForReplyCount = (
            SELECT COUNT(*)
            FROM dbo.ReviewerComments rc
            INNER JOIN dbo.Reports r ON r.ReportId = rc.ReportId
            WHERE rc.ReviewerUserId = @ReviewerUserId
              AND r.ReviewStatus <> N'Closed'
              AND rc.HasEmployeeReply = 0
        ),
        OverdueCommentCount = (
            SELECT COUNT(*)
            FROM dbo.ReviewerComments rc
            INNER JOIN dbo.Reports r ON r.ReportId = rc.ReportId
            WHERE rc.ReviewerUserId = @ReviewerUserId
              AND r.ReviewStatus <> N'Closed'
              AND rc.HasEmployeeReply = 0
              AND rc.CreatedAtUtc < DATEADD(DAY, -5, SYSUTCDATETIME())
        );
END;
GO

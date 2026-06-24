using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;

namespace CommentManager
{
    public class ReportSummary
    {
        public int ReportId { get; set; }
        public string Title { get; set; }
        public string ReviewStatus { get; set; }
        public DateTime SubmittedAtUtc { get; set; }
        public DateTime? ClosedAtUtc { get; set; }
        public string SubmitterName { get; set; }
        public int UnreadCount { get; set; }
    }

    public class ReportInfo
    {
        public int ReportId { get; set; }
        public int SubmitterUserId { get; set; }
        public string SubmitterName { get; set; }
        public string Title { get; set; }
        public string ReportBody { get; set; }
        public string ReviewStatus { get; set; }
        public DateTime SubmittedAtUtc { get; set; }
        public DateTime? ClosedAtUtc { get; set; }
        public int? ClosedByUserId { get; set; }

        public bool IsClosed
        {
            get { return string.Equals(ReviewStatus, "Closed", StringComparison.OrdinalIgnoreCase); }
        }
    }

    public class ReportRepository
    {
        public IList<ReportSummary> GetReportsForUser(int userId, string roleName, string filter)
        {
            if (string.Equals(roleName, "Reviewer", StringComparison.OrdinalIgnoreCase))
            {
                return GetReportsForReviewer(userId, filter);
            }

            return GetReportsForEmployee(userId, filter);
        }

        public IList<ReportSummary> GetReportsForEmployee(int employeeUserId, string filter)
        {
            List<ReportSummary> reports = new List<ReportSummary>();
            string sql = @"
                SELECT
                    r.ReportId,
                    r.Title,
                    r.ReviewStatus,
                    r.SubmittedAtUtc,
                    r.ClosedAtUtc,
                    SubmitterName = u.UserName,
                    UnreadCount = COUNT(CASE WHEN rc.IsUnreadByEmployee = 1 THEN 1 END)
                FROM dbo.Reports r
                INNER JOIN dbo.Users u ON u.UserId = r.SubmitterUserId
                LEFT JOIN dbo.ReviewerComments rc ON rc.ReportId = r.ReportId
                WHERE r.SubmitterUserId = @UserId
                  AND (@PendingReplyOnly = 0 OR EXISTS
                  (
                      SELECT 1
                      FROM dbo.ReviewerComments pending
                      WHERE pending.ReportId = r.ReportId
                        AND pending.HasEmployeeReply = 0
                        AND r.ReviewStatus <> N'Closed'
                  ))
                GROUP BY r.ReportId, r.Title, r.ReviewStatus, r.SubmittedAtUtc, r.ClosedAtUtc, u.UserName
                ORDER BY r.SubmittedAtUtc DESC;";

            using (SqlConnection connection = DatabaseHelper.CreateConnection())
            using (SqlCommand command = DatabaseHelper.CreateTextCommand(sql, connection))
            {
                command.Parameters.Add("@UserId", SqlDbType.Int).Value = employeeUserId;
                command.Parameters.Add("@PendingReplyOnly", SqlDbType.Bit).Value = string.Equals(filter, "pending-reply", StringComparison.OrdinalIgnoreCase);
                connection.Open();
                ReadReportSummaries(command, reports);
            }

            return reports;
        }

        public IList<ReportSummary> GetReportsForReviewer(int reviewerUserId, string filter)
        {
            List<ReportSummary> reports = new List<ReportSummary>();
            string sql = @"
                SELECT
                    r.ReportId,
                    r.Title,
                    r.ReviewStatus,
                    r.SubmittedAtUtc,
                    r.ClosedAtUtc,
                    SubmitterName = u.UserName,
                    UnreadCount = COUNT(CASE WHEN er.IsUnreadByReviewer = 1 THEN 1 END)
                FROM dbo.ReviewerAssignments a
                INNER JOIN dbo.Reports r ON r.ReportId = a.ReportId
                INNER JOIN dbo.Users u ON u.UserId = r.SubmitterUserId
                LEFT JOIN dbo.EmployeeReplies er ON er.ReportId = r.ReportId
                WHERE a.ReviewerUserId = @UserId
                  AND a.IsActive = @IsActive
                  AND (@OverdueOnly = 0 OR EXISTS
                  (
                      SELECT 1
                      FROM dbo.ReviewerComments overdue
                      WHERE overdue.ReportId = r.ReportId
                        AND overdue.ReviewerUserId = @UserId
                        AND overdue.HasEmployeeReply = 0
                        AND overdue.CreatedAtUtc < DATEADD(DAY, -5, SYSUTCDATETIME())
                        AND r.ReviewStatus <> N'Closed'
                  ))
                GROUP BY r.ReportId, r.Title, r.ReviewStatus, r.SubmittedAtUtc, r.ClosedAtUtc, u.UserName
                ORDER BY r.SubmittedAtUtc DESC;";

            using (SqlConnection connection = DatabaseHelper.CreateConnection())
            using (SqlCommand command = DatabaseHelper.CreateTextCommand(sql, connection))
            {
                command.Parameters.Add("@UserId", SqlDbType.Int).Value = reviewerUserId;
                command.Parameters.Add("@IsActive", SqlDbType.Bit).Value = true;
                command.Parameters.Add("@OverdueOnly", SqlDbType.Bit).Value = string.Equals(filter, "overdue", StringComparison.OrdinalIgnoreCase);
                connection.Open();
                ReadReportSummaries(command, reports);
            }

            return reports;
        }

        public ReportInfo GetReportById(int reportId)
        {
            using (SqlConnection connection = DatabaseHelper.CreateConnection())
            using (SqlCommand command = DatabaseHelper.CreateStoredProcedure("dbo.usp_GetReportById", connection))
            {
                command.Parameters.Add("@ReportId", SqlDbType.Int).Value = reportId;
                connection.Open();

                using (SqlDataReader reader = command.ExecuteReader())
                {
                    if (!reader.Read())
                    {
                        return null;
                    }

                    return new ReportInfo
                    {
                        ReportId = (int)reader["ReportId"],
                        SubmitterUserId = (int)reader["SubmitterUserId"],
                        SubmitterName = reader["SubmitterName"].ToString(),
                        Title = reader["Title"].ToString(),
                        ReportBody = reader["ReportBody"] == DBNull.Value ? string.Empty : reader["ReportBody"].ToString(),
                        ReviewStatus = reader["ReviewStatus"].ToString(),
                        SubmittedAtUtc = (DateTime)reader["SubmittedAtUtc"],
                        ClosedAtUtc = reader["ClosedAtUtc"] == DBNull.Value ? (DateTime?)null : (DateTime)reader["ClosedAtUtc"],
                        ClosedByUserId = reader["ClosedByUserId"] == DBNull.Value ? (int?)null : (int)reader["ClosedByUserId"]
                    };
                }
            }
        }

        public bool IsReviewerAssigned(int reportId, int reviewerUserId)
        {
            using (SqlConnection connection = DatabaseHelper.CreateConnection())
            using (SqlCommand command = DatabaseHelper.CreateTextCommand(@"
                SELECT COUNT(1)
                FROM dbo.ReviewerAssignments
                WHERE ReportId = @ReportId
                  AND ReviewerUserId = @ReviewerUserId
                  AND IsActive = @IsActive;", connection))
            {
                command.Parameters.Add("@ReportId", SqlDbType.Int).Value = reportId;
                command.Parameters.Add("@ReviewerUserId", SqlDbType.Int).Value = reviewerUserId;
                command.Parameters.Add("@IsActive", SqlDbType.Bit).Value = true;
                connection.Open();
                return Convert.ToInt32(command.ExecuteScalar()) > 0;
            }
        }
        public void CloseReportReview(int reportId, int reviewerUserId)
        {
            using (SqlConnection connection = DatabaseHelper.CreateConnection())
            using (SqlCommand command = DatabaseHelper.CreateStoredProcedure("dbo.usp_CloseReportReview", connection))
            {
                command.Parameters.Add("@ReportId", SqlDbType.Int).Value = reportId;
                command.Parameters.Add("@ReviewerUserId", SqlDbType.Int).Value = reviewerUserId;
                connection.Open();
                command.ExecuteNonQuery();
            }
        }

        private static void ReadReportSummaries(SqlCommand command, List<ReportSummary> reports)
        {
            using (SqlDataReader reader = command.ExecuteReader())
            {
                while (reader.Read())
                {
                    reports.Add(new ReportSummary
                    {
                        ReportId = (int)reader["ReportId"],
                        Title = reader["Title"].ToString(),
                        ReviewStatus = reader["ReviewStatus"].ToString(),
                        SubmittedAtUtc = (DateTime)reader["SubmittedAtUtc"],
                        ClosedAtUtc = reader["ClosedAtUtc"] == DBNull.Value ? (DateTime?)null : (DateTime)reader["ClosedAtUtc"],
                        SubmitterName = reader["SubmitterName"].ToString(),
                        UnreadCount = Convert.ToInt32(reader["UnreadCount"])
                    });
                }
            }
        }
    }
}
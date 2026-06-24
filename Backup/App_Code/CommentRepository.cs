using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Linq;

namespace CommentManager
{
    public class ReviewerCommentItem
    {
        public int ReviewerCommentId { get; set; }
        public int ReportId { get; set; }
        public int ReviewerUserId { get; set; }
        public string ReviewerName { get; set; }
        public string CommentText { get; set; }
        public bool IsUnreadByEmployee { get; set; }
        public bool HasEmployeeReply { get; set; }
        public DateTime CreatedAtUtc { get; set; }
        public DateTime? LastReminderAtUtc { get; set; }
        public int ReminderCount { get; set; }
        public IList<EmployeeReplyItem> Replies { get; set; }

        public bool IsOverdue
        {
            get { return !HasEmployeeReply && CreatedAtUtc < DateTime.UtcNow.AddDays(-5); }
        }
    }

    public class EmployeeReplyItem
    {
        public int EmployeeReplyId { get; set; }
        public int ReviewerCommentId { get; set; }
        public int ReportId { get; set; }
        public int EmployeeUserId { get; set; }
        public string EmployeeName { get; set; }
        public string ReplyText { get; set; }
        public bool IsUnreadByReviewer { get; set; }
        public DateTime CreatedAtUtc { get; set; }
    }

    public class CommentRepository
    {
        public IList<ReviewerCommentItem> GetReportThread(int reportId, int currentUserId)
        {
            List<ReviewerCommentItem> comments = new List<ReviewerCommentItem>();
            List<EmployeeReplyItem> replies = new List<EmployeeReplyItem>();

            using (SqlConnection connection = DatabaseHelper.CreateConnection())
            using (SqlCommand command = DatabaseHelper.CreateStoredProcedure("dbo.usp_GetReportThread", connection))
            {
                command.Parameters.Add("@ReportId", SqlDbType.Int).Value = reportId;
                command.Parameters.Add("@CurrentUserId", SqlDbType.Int).Value = currentUserId;
                connection.Open();

                using (SqlDataReader reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        comments.Add(new ReviewerCommentItem
                        {
                            ReviewerCommentId = (int)reader["ReviewerCommentId"],
                            ReportId = (int)reader["ReportId"],
                            ReviewerUserId = (int)reader["ReviewerUserId"],
                            ReviewerName = reader["ReviewerName"].ToString(),
                            CommentText = reader["CommentText"].ToString(),
                            IsUnreadByEmployee = (bool)reader["IsUnreadByEmployee"],
                            HasEmployeeReply = (bool)reader["HasEmployeeReply"],
                            CreatedAtUtc = (DateTime)reader["CreatedAtUtc"],
                            LastReminderAtUtc = reader["LastReminderAtUtc"] == DBNull.Value ? (DateTime?)null : (DateTime)reader["LastReminderAtUtc"],
                            ReminderCount = (int)reader["ReminderCount"],
                            Replies = new List<EmployeeReplyItem>()
                        });
                    }

                    if (reader.NextResult())
                    {
                        while (reader.Read())
                        {
                            replies.Add(new EmployeeReplyItem
                            {
                                EmployeeReplyId = (int)reader["EmployeeReplyId"],
                                ReviewerCommentId = (int)reader["ReviewerCommentId"],
                                ReportId = (int)reader["ReportId"],
                                EmployeeUserId = (int)reader["EmployeeUserId"],
                                EmployeeName = reader["EmployeeName"].ToString(),
                                ReplyText = reader["ReplyText"].ToString(),
                                IsUnreadByReviewer = (bool)reader["IsUnreadByReviewer"],
                                CreatedAtUtc = (DateTime)reader["CreatedAtUtc"]
                            });
                        }
                    }
                }
            }

            foreach (ReviewerCommentItem comment in comments)
            {
                comment.Replies = replies.Where(r => r.ReviewerCommentId == comment.ReviewerCommentId).ToList();
            }

            return comments;
        }

        public int AddReviewerComment(int reportId, int reviewerUserId, string commentText)
        {
            using (SqlConnection connection = DatabaseHelper.CreateConnection())
            using (SqlCommand command = DatabaseHelper.CreateStoredProcedure("dbo.usp_AddReviewerComment", connection))
            {
                command.Parameters.Add("@ReportId", SqlDbType.Int).Value = reportId;
                command.Parameters.Add("@ReviewerUserId", SqlDbType.Int).Value = reviewerUserId;
                command.Parameters.Add("@CommentText", SqlDbType.NVarChar).Value = commentText;
                connection.Open();
                return Convert.ToInt32(command.ExecuteScalar());
            }
        }

        public int AddEmployeeReply(int reviewerCommentId, int employeeUserId, string replyText)
        {
            using (SqlConnection connection = DatabaseHelper.CreateConnection())
            using (SqlCommand command = DatabaseHelper.CreateStoredProcedure("dbo.usp_AddEmployeeReply", connection))
            {
                command.Parameters.Add("@ReviewerCommentId", SqlDbType.Int).Value = reviewerCommentId;
                command.Parameters.Add("@EmployeeUserId", SqlDbType.Int).Value = employeeUserId;
                command.Parameters.Add("@ReplyText", SqlDbType.NVarChar).Value = replyText;
                connection.Open();
                return Convert.ToInt32(command.ExecuteScalar());
            }
        }

        public void SendReminder(int reviewerCommentId, int reviewerUserId, string reminderMessage)
        {
            using (SqlConnection connection = DatabaseHelper.CreateConnection())
            using (SqlCommand command = DatabaseHelper.CreateStoredProcedure("dbo.usp_SendReminder", connection))
            {
                command.Parameters.Add("@ReviewerCommentId", SqlDbType.Int).Value = reviewerCommentId;
                command.Parameters.Add("@ReviewerUserId", SqlDbType.Int).Value = reviewerUserId;
                command.Parameters.Add("@ReminderMessage", SqlDbType.NVarChar, 500).Value = string.IsNullOrWhiteSpace(reminderMessage) ? (object)DBNull.Value : reminderMessage;
                connection.Open();
                command.ExecuteNonQuery();
            }
        }
    }
}
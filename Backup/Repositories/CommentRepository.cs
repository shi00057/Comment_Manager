using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using CommentManager.Models;

namespace CommentManager.Repositories
{
    public class CommentRepository
    {
        private readonly DbConnectionFactory _connectionFactory;

        public CommentRepository()
            : this(new DbConnectionFactory())
        {
        }

        public CommentRepository(DbConnectionFactory connectionFactory)
        {
            _connectionFactory = connectionFactory;
        }

        public int AddReviewerComment(int reportId, int reviewerUserId, string commentText)
        {
            using (SqlConnection connection = _connectionFactory.CreateConnection())
            using (SqlCommand command = new SqlCommand("dbo.usp_AddReviewerComment", connection))
            {
                command.CommandType = CommandType.StoredProcedure;
                command.Parameters.Add("@ReportId", SqlDbType.Int).Value = reportId;
                command.Parameters.Add("@ReviewerUserId", SqlDbType.Int).Value = reviewerUserId;
                command.Parameters.Add("@CommentText", SqlDbType.NVarChar).Value = commentText;
                connection.Open();
                return System.Convert.ToInt32(command.ExecuteScalar());
            }
        }

        public int AddEmployeeReply(int reviewerCommentId, int employeeUserId, string replyText)
        {
            using (SqlConnection connection = _connectionFactory.CreateConnection())
            using (SqlCommand command = new SqlCommand("dbo.usp_AddEmployeeReply", connection))
            {
                command.CommandType = CommandType.StoredProcedure;
                command.Parameters.Add("@ReviewerCommentId", SqlDbType.Int).Value = reviewerCommentId;
                command.Parameters.Add("@EmployeeUserId", SqlDbType.Int).Value = employeeUserId;
                command.Parameters.Add("@ReplyText", SqlDbType.NVarChar).Value = replyText;
                connection.Open();
                return System.Convert.ToInt32(command.ExecuteScalar());
            }
        }

        public ReportThread GetReportThread(int reportId, int currentUserId)
        {
            ReportThread thread = new ReportThread();

            using (SqlConnection connection = _connectionFactory.CreateConnection())
            using (SqlCommand command = new SqlCommand("dbo.usp_GetReportThread", connection))
            {
                command.CommandType = CommandType.StoredProcedure;
                command.Parameters.Add("@ReportId", SqlDbType.Int).Value = reportId;
                command.Parameters.Add("@CurrentUserId", SqlDbType.Int).Value = currentUserId;
                connection.Open();

                using (SqlDataReader reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        thread.ReviewerComments.Add(new ReviewerComment
                        {
                            ReviewerCommentId = reader.GetInt32Value("ReviewerCommentId"),
                            ReportId = reader.GetInt32Value("ReportId"),
                            ReviewerUserId = reader.GetInt32Value("ReviewerUserId"),
                            ReviewerName = reader.GetStringValue("ReviewerName"),
                            CommentText = reader.GetStringValue("CommentText"),
                            IsUnreadByEmployee = reader.GetBooleanValue("IsUnreadByEmployee"),
                            HasEmployeeReply = reader.GetBooleanValue("HasEmployeeReply"),
                            CreatedAtUtc = reader.GetDateTimeValue("CreatedAtUtc"),
                            LastReminderAtUtc = reader.GetNullableDateTimeValue("LastReminderAtUtc"),
                            ReminderCount = reader.GetInt32Value("ReminderCount")
                        });
                    }

                    if (reader.NextResult())
                    {
                        while (reader.Read())
                        {
                            thread.EmployeeReplies.Add(new EmployeeReply
                            {
                                EmployeeReplyId = reader.GetInt32Value("EmployeeReplyId"),
                                ReviewerCommentId = reader.GetInt32Value("ReviewerCommentId"),
                                ReportId = reader.GetInt32Value("ReportId"),
                                EmployeeUserId = reader.GetInt32Value("EmployeeUserId"),
                                EmployeeName = reader.GetStringValue("EmployeeName"),
                                ReplyText = reader.GetStringValue("ReplyText"),
                                IsUnreadByReviewer = reader.GetBooleanValue("IsUnreadByReviewer"),
                                CreatedAtUtc = reader.GetDateTimeValue("CreatedAtUtc")
                            });
                        }
                    }
                }
            }

            return thread;
        }

        public IList<ReminderCandidate> GetReminderCandidates(int reviewerUserId)
        {
            List<ReminderCandidate> candidates = new List<ReminderCandidate>();

            using (SqlConnection connection = _connectionFactory.CreateConnection())
            using (SqlCommand command = new SqlCommand("dbo.usp_GetReminderCandidates", connection))
            {
                command.CommandType = CommandType.StoredProcedure;
                command.Parameters.Add("@ReviewerUserId", SqlDbType.Int).Value = reviewerUserId;
                connection.Open();

                using (SqlDataReader reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        candidates.Add(new ReminderCandidate
                        {
                            ReviewerCommentId = reader.GetInt32Value("ReviewerCommentId"),
                            ReportId = reader.GetInt32Value("ReportId"),
                            Title = reader.GetStringValue("Title"),
                            SubmitterName = reader.GetStringValue("SubmitterName"),
                            CommentText = reader.GetStringValue("CommentText"),
                            CreatedAtUtc = reader.GetDateTimeValue("CreatedAtUtc"),
                            LastReminderAtUtc = reader.GetNullableDateTimeValue("LastReminderAtUtc"),
                            ReminderCount = reader.GetInt32Value("ReminderCount")
                        });
                    }
                }
            }

            return candidates;
        }

        public void SendReminder(int reviewerCommentId, int reviewerUserId, string reminderMessage)
        {
            using (SqlConnection connection = _connectionFactory.CreateConnection())
            using (SqlCommand command = new SqlCommand("dbo.usp_SendReminder", connection))
            {
                command.CommandType = CommandType.StoredProcedure;
                command.Parameters.Add("@ReviewerCommentId", SqlDbType.Int).Value = reviewerCommentId;
                command.Parameters.Add("@ReviewerUserId", SqlDbType.Int).Value = reviewerUserId;
                command.Parameters.Add("@ReminderMessage", SqlDbType.NVarChar, 500).Value = (object)reminderMessage ?? System.DBNull.Value;
                connection.Open();
                command.ExecuteNonQuery();
            }
        }
    }
}
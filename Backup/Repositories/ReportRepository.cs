using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using CommentManager.Models;

namespace CommentManager.Repositories
{
    public class ReportRepository
    {
        private readonly DbConnectionFactory _connectionFactory;

        public ReportRepository()
            : this(new DbConnectionFactory())
        {
        }

        public ReportRepository(DbConnectionFactory connectionFactory)
        {
            _connectionFactory = connectionFactory;
        }

        public IList<EmployeeReportListItem> GetReportsForEmployee(int employeeUserId)
        {
            List<EmployeeReportListItem> reports = new List<EmployeeReportListItem>();

            using (SqlConnection connection = _connectionFactory.CreateConnection())
            using (SqlCommand command = new SqlCommand("dbo.usp_GetReportsForEmployee", connection))
            {
                command.CommandType = CommandType.StoredProcedure;
                command.Parameters.Add("@EmployeeUserId", SqlDbType.Int).Value = employeeUserId;
                connection.Open();

                using (SqlDataReader reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        reports.Add(new EmployeeReportListItem
                        {
                            ReportId = reader.GetInt32Value("ReportId"),
                            Title = reader.GetStringValue("Title"),
                            ReviewStatus = reader.GetStringValue("ReviewStatus"),
                            SubmittedAtUtc = reader.GetDateTimeValue("SubmittedAtUtc"),
                            ClosedAtUtc = reader.GetNullableDateTimeValue("ClosedAtUtc"),
                            UnreadReviewerCommentCount = reader.GetInt32Value("UnreadReviewerCommentCount")
                        });
                    }
                }
            }

            return reports;
        }

        public IList<ReviewerReportListItem> GetReportsForReviewer(int reviewerUserId)
        {
            List<ReviewerReportListItem> reports = new List<ReviewerReportListItem>();

            using (SqlConnection connection = _connectionFactory.CreateConnection())
            using (SqlCommand command = new SqlCommand("dbo.usp_GetReportsForReviewer", connection))
            {
                command.CommandType = CommandType.StoredProcedure;
                command.Parameters.Add("@ReviewerUserId", SqlDbType.Int).Value = reviewerUserId;
                connection.Open();

                using (SqlDataReader reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        reports.Add(new ReviewerReportListItem
                        {
                            ReportId = reader.GetInt32Value("ReportId"),
                            Title = reader.GetStringValue("Title"),
                            SubmitterName = reader.GetStringValue("SubmitterName"),
                            ReviewStatus = reader.GetStringValue("ReviewStatus"),
                            SubmittedAtUtc = reader.GetDateTimeValue("SubmittedAtUtc"),
                            ClosedAtUtc = reader.GetNullableDateTimeValue("ClosedAtUtc"),
                            UnreadEmployeeReplyCount = reader.GetInt32Value("UnreadEmployeeReplyCount")
                        });
                    }
                }
            }

            return reports;
        }

        public ReportDetail GetReportById(int reportId)
        {
            using (SqlConnection connection = _connectionFactory.CreateConnection())
            using (SqlCommand command = new SqlCommand("dbo.usp_GetReportById", connection))
            {
                command.CommandType = CommandType.StoredProcedure;
                command.Parameters.Add("@ReportId", SqlDbType.Int).Value = reportId;
                connection.Open();

                using (SqlDataReader reader = command.ExecuteReader())
                {
                    if (!reader.Read())
                    {
                        return null;
                    }

                    return new ReportDetail
                    {
                        ReportId = reader.GetInt32Value("ReportId"),
                        SubmitterUserId = reader.GetInt32Value("SubmitterUserId"),
                        SubmitterName = reader.GetStringValue("SubmitterName"),
                        Title = reader.GetStringValue("Title"),
                        ReportBody = reader.GetStringValue("ReportBody"),
                        ReviewStatus = reader.GetStringValue("ReviewStatus"),
                        SubmittedAtUtc = reader.GetDateTimeValue("SubmittedAtUtc"),
                        ClosedAtUtc = reader.GetNullableDateTimeValue("ClosedAtUtc"),
                        ClosedByUserId = reader.GetNullableInt32Value("ClosedByUserId")
                    };
                }
            }
        }

        public int CreateReport(int submitterUserId, string title, string reportBody)
        {
            using (SqlConnection connection = _connectionFactory.CreateConnection())
            using (SqlCommand command = new SqlCommand("dbo.usp_CreateReport", connection))
            {
                command.CommandType = CommandType.StoredProcedure;
                command.Parameters.Add("@SubmitterUserId", SqlDbType.Int).Value = submitterUserId;
                command.Parameters.Add("@Title", SqlDbType.NVarChar, 200).Value = title;
                command.Parameters.Add("@ReportBody", SqlDbType.NVarChar).Value = (object)reportBody ?? System.DBNull.Value;
                connection.Open();
                return System.Convert.ToInt32(command.ExecuteScalar());
            }
        }

        public void UpdateReport(int reportId, int submitterUserId, string title, string reportBody)
        {
            using (SqlConnection connection = _connectionFactory.CreateConnection())
            using (SqlCommand command = new SqlCommand("dbo.usp_UpdateReport", connection))
            {
                command.CommandType = CommandType.StoredProcedure;
                command.Parameters.Add("@ReportId", SqlDbType.Int).Value = reportId;
                command.Parameters.Add("@SubmitterUserId", SqlDbType.Int).Value = submitterUserId;
                command.Parameters.Add("@Title", SqlDbType.NVarChar, 200).Value = title;
                command.Parameters.Add("@ReportBody", SqlDbType.NVarChar).Value = (object)reportBody ?? System.DBNull.Value;
                connection.Open();
                command.ExecuteNonQuery();
            }
        }

        public void DeleteReport(int reportId, int submitterUserId)
        {
            using (SqlConnection connection = _connectionFactory.CreateConnection())
            using (SqlCommand command = new SqlCommand("dbo.usp_DeleteReport", connection))
            {
                command.CommandType = CommandType.StoredProcedure;
                command.Parameters.Add("@ReportId", SqlDbType.Int).Value = reportId;
                command.Parameters.Add("@SubmitterUserId", SqlDbType.Int).Value = submitterUserId;
                connection.Open();
                command.ExecuteNonQuery();
            }
        }

        public void CloseReportReview(int reportId, int reviewerUserId)
        {
            using (SqlConnection connection = _connectionFactory.CreateConnection())
            using (SqlCommand command = new SqlCommand("dbo.usp_CloseReportReview", connection))
            {
                command.CommandType = CommandType.StoredProcedure;
                command.Parameters.Add("@ReportId", SqlDbType.Int).Value = reportId;
                command.Parameters.Add("@ReviewerUserId", SqlDbType.Int).Value = reviewerUserId;
                connection.Open();
                command.ExecuteNonQuery();
            }
        }
    }
}
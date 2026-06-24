using System.Data;
using System.Data.SqlClient;
using CommentManager.Models;

namespace CommentManager.Repositories
{
    public class DashboardRepository
    {
        private readonly DbConnectionFactory _connectionFactory;

        public DashboardRepository()
            : this(new DbConnectionFactory())
        {
        }

        public DashboardRepository(DbConnectionFactory connectionFactory)
        {
            _connectionFactory = connectionFactory;
        }

        public EmployeeDashboardCounts GetEmployeeDashboardCounts(int employeeUserId)
        {
            using (SqlConnection connection = _connectionFactory.CreateConnection())
            using (SqlCommand command = new SqlCommand("dbo.usp_GetEmployeeDashboardCounts", connection))
            {
                command.CommandType = CommandType.StoredProcedure;
                command.Parameters.Add("@EmployeeUserId", SqlDbType.Int).Value = employeeUserId;
                connection.Open();

                using (SqlDataReader reader = command.ExecuteReader())
                {
                    if (!reader.Read())
                    {
                        return new EmployeeDashboardCounts();
                    }

                    return new EmployeeDashboardCounts
                    {
                        OpenReportCount = reader.GetInt32Value("OpenReportCount"),
                        UnreadReviewerCommentCount = reader.GetInt32Value("UnreadReviewerCommentCount")
                    };
                }
            }
        }

        public ReviewerDashboardCounts GetReviewerDashboardCounts(int reviewerUserId)
        {
            using (SqlConnection connection = _connectionFactory.CreateConnection())
            using (SqlCommand command = new SqlCommand("dbo.usp_GetReviewerDashboardCounts", connection))
            {
                command.CommandType = CommandType.StoredProcedure;
                command.Parameters.Add("@ReviewerUserId", SqlDbType.Int).Value = reviewerUserId;
                connection.Open();

                using (SqlDataReader reader = command.ExecuteReader())
                {
                    if (!reader.Read())
                    {
                        return new ReviewerDashboardCounts();
                    }

                    return new ReviewerDashboardCounts
                    {
                        AssignedOpenReportCount = reader.GetInt32Value("AssignedOpenReportCount"),
                        UnreadEmployeeReplyCount = reader.GetInt32Value("UnreadEmployeeReplyCount"),
                        ReminderCandidateCount = reader.GetInt32Value("ReminderCandidateCount")
                    };
                }
            }
        }
    }
}
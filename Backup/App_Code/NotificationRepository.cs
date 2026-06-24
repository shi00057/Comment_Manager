using System.Data;
using System.Data.SqlClient;

namespace CommentManager
{
    public class EmployeeNotificationCounts
    {
        public int UnreadReviewerCommentCount { get; set; }
        public int WaitingForEmployeeReplyCount { get; set; }
    }

    public class ReviewerNotificationCounts
    {
        public int UnreadEmployeeReplyCount { get; set; }
        public int WaitingForReplyCount { get; set; }
        public int OverdueCommentCount { get; set; }
    }

    public class NotificationRepository
    {
        public EmployeeNotificationCounts GetEmployeeCounts(int employeeUserId)
        {
            using (SqlConnection connection = DatabaseHelper.CreateConnection())
            using (SqlCommand command = DatabaseHelper.CreateStoredProcedure("dbo.usp_GetEmployeeNotificationCounts", connection))
            {
                command.Parameters.Add("@EmployeeUserId", SqlDbType.Int).Value = employeeUserId;
                connection.Open();

                using (SqlDataReader reader = command.ExecuteReader())
                {
                    if (!reader.Read())
                    {
                        return new EmployeeNotificationCounts();
                    }

                    return new EmployeeNotificationCounts
                    {
                        UnreadReviewerCommentCount = (int)reader["UnreadReviewerCommentCount"],
                        WaitingForEmployeeReplyCount = (int)reader["WaitingForEmployeeReplyCount"]
                    };
                }
            }
        }

        public ReviewerNotificationCounts GetReviewerCounts(int reviewerUserId)
        {
            using (SqlConnection connection = DatabaseHelper.CreateConnection())
            using (SqlCommand command = DatabaseHelper.CreateStoredProcedure("dbo.usp_GetReviewerNotificationCounts", connection))
            {
                command.Parameters.Add("@ReviewerUserId", SqlDbType.Int).Value = reviewerUserId;
                connection.Open();

                using (SqlDataReader reader = command.ExecuteReader())
                {
                    if (!reader.Read())
                    {
                        return new ReviewerNotificationCounts();
                    }

                    return new ReviewerNotificationCounts
                    {
                        UnreadEmployeeReplyCount = (int)reader["UnreadEmployeeReplyCount"],
                        WaitingForReplyCount = (int)reader["WaitingForReplyCount"],
                        OverdueCommentCount = (int)reader["OverdueCommentCount"]
                    };
                }
            }
        }
    }
}
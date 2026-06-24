using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;

namespace CommentManager
{
    public class DemoUser
    {
        public int UserId { get; set; }
        public string UserName { get; set; }
        public string RoleName { get; set; }
        public string Email { get; set; }
    }

    public class UserRepository
    {
        public IList<DemoUser> GetActiveUsers()
        {
            List<DemoUser> users = new List<DemoUser>();

            using (SqlConnection connection = DatabaseHelper.CreateConnection())
            using (SqlCommand command = DatabaseHelper.CreateTextCommand(@"
                SELECT UserId, UserName, Email, RoleName
                FROM dbo.Users
                WHERE IsActive = @IsActive
                ORDER BY RoleName, UserName;", connection))
            {
                command.Parameters.Add("@IsActive", SqlDbType.Bit).Value = true;
                connection.Open();

                using (SqlDataReader reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        users.Add(new DemoUser
                        {
                            UserId = (int)reader["UserId"],
                            UserName = reader["UserName"].ToString(),
                            Email = reader["Email"].ToString(),
                            RoleName = reader["RoleName"].ToString()
                        });
                    }
                }
            }

            return users;
        }

        public DemoUser GetUserById(int userId)
        {
            using (SqlConnection connection = DatabaseHelper.CreateConnection())
            using (SqlCommand command = DatabaseHelper.CreateTextCommand(@"
                SELECT UserId, UserName, Email, RoleName
                FROM dbo.Users
                WHERE UserId = @UserId AND IsActive = @IsActive;", connection))
            {
                command.Parameters.Add("@UserId", SqlDbType.Int).Value = userId;
                command.Parameters.Add("@IsActive", SqlDbType.Bit).Value = true;
                connection.Open();

                using (SqlDataReader reader = command.ExecuteReader())
                {
                    if (!reader.Read())
                    {
                        return null;
                    }

                    return new DemoUser
                    {
                        UserId = (int)reader["UserId"],
                        UserName = reader["UserName"].ToString(),
                        Email = reader["Email"].ToString(),
                        RoleName = reader["RoleName"].ToString()
                    };
                }
            }
        }
    }
}
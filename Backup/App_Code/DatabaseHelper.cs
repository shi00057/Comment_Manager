using System.Configuration;
using System.Data;
using System.Data.SqlClient;

namespace CommentManager
{
    public static class DatabaseHelper
    {
        public static SqlConnection CreateConnection()
        {
            string connectionString = ConfigurationManager.ConnectionStrings["CommentManagerDb"].ConnectionString;
            return new SqlConnection(connectionString);
        }

        public static SqlCommand CreateStoredProcedure(string procedureName, SqlConnection connection)
        {
            SqlCommand command = new SqlCommand(procedureName, connection);
            command.CommandType = CommandType.StoredProcedure;
            return command;
        }

        public static SqlCommand CreateTextCommand(string sql, SqlConnection connection)
        {
            SqlCommand command = new SqlCommand(sql, connection);
            command.CommandType = CommandType.Text;
            return command;
        }
    }
}
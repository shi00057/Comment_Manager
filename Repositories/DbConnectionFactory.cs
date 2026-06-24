using System.Configuration;
using System.Data.SqlClient;

namespace CommentManager.Repositories
{
    public class DbConnectionFactory
    {
        private readonly string _connectionString;

        public DbConnectionFactory()
            : this(ConfigurationManager.ConnectionStrings["CommentManagerDb"].ConnectionString)
        {
        }

        public DbConnectionFactory(string connectionString)
        {
            _connectionString = connectionString;
        }

        public SqlConnection CreateConnection()
        {
            return new SqlConnection(_connectionString);
        }
    }
}
using System;
using System.Data.SqlClient;

namespace CommentManager.Repositories
{
    internal static class SqlDataReaderExtensions
    {
        public static int GetInt32Value(this SqlDataReader reader, string name)
        {
            return Convert.ToInt32(reader[name]);
        }

        public static bool GetBooleanValue(this SqlDataReader reader, string name)
        {
            return Convert.ToBoolean(reader[name]);
        }

        public static string GetStringValue(this SqlDataReader reader, string name)
        {
            object value = reader[name];
            return value == DBNull.Value ? string.Empty : Convert.ToString(value);
        }

        public static DateTime GetDateTimeValue(this SqlDataReader reader, string name)
        {
            return Convert.ToDateTime(reader[name]);
        }

        public static DateTime? GetNullableDateTimeValue(this SqlDataReader reader, string name)
        {
            object value = reader[name];
            return value == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(value);
        }

        public static int? GetNullableInt32Value(this SqlDataReader reader, string name)
        {
            object value = reader[name];
            return value == DBNull.Value ? (int?)null : Convert.ToInt32(value);
        }
    }
}
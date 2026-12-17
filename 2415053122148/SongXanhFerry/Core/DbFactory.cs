using System.Data.Common;
using Microsoft.Data.SqlClient;
using MySqlConnector;

namespace SongXanhFerry.Core
{
    /// <summary>Nơi duy nhất tạo kết nối tới SQL Server và MySQL.</summary>
    public static class DbFactory
    {
        public static DbConnection CreateSql(string connectionString)
        {
            return new SqlConnection(connectionString);
        }

        public static DbConnection CreateMy(string connectionString)
        {
            return new MySqlConnection(connectionString);
        }
    }
}

using Microsoft.Data.SqlClient;

namespace ExamSchedulingSystem
{
    public static class DatabaseConnection
    {
        private static readonly string connectionString =
            @"Server=.;Database=ExamSchedulingSystemDB;Trusted_Connection=True;TrustServerCertificate=True;";

        public static SqlConnection GetConnection()
        {
            return new SqlConnection(connectionString);
        }
    }
}
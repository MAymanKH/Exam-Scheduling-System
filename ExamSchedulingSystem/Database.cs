
using Microsoft.Data.SqlClient;
using System;

namespace ExamSchedulingSystem
{
    public static class Database
    {
        private const string DefaultConnectionString =
            "Server=localhost;Database=ExamSchedulingSystemDB;Integrated Security=True;" +
            "Encrypt=True;TrustServerCertificate=True;Connect Timeout=5";

        public static SqlConnection CreateConnection()
        {
            string? connectionString =
                Environment.GetEnvironmentVariable(
                    "EXAM_SCHEDULING_CONNECTION_STRING");

            return new SqlConnection(
                string.IsNullOrWhiteSpace(connectionString)
                    ? DefaultConnectionString
                    : connectionString);
        }
    }
}

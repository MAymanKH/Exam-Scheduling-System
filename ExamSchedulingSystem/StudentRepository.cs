using System;
using System.Data;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Data.SqlClient;

namespace ExamSchedulingSystem
{
    public sealed record StudentImportRow(string StudentID, string StudentName, int RowNumber);
    public sealed record StudentImportIssue(int RowNumber, string StudentID, string Reason);
    public sealed record StudentImportResult(int Imported, List<StudentImportIssue> Issues);

    public class StudentRepository
    {
        public async Task<DataTable> GetAllStudentsAsync(CancellationToken cancellationToken = default)
        {
            const string query = @"
                SELECT s.StudentID AS [Student ID],
                       s.StudentName AS [Student Name],
                       COUNT(e.CourseID) AS [Course Count],
                       ISNULL(STRING_AGG(c.CourseName, ', '), '') AS Courses
                FROM dbo.Students s
                LEFT JOIN dbo.Enrollments e ON s.StudentID = e.StudentID
                LEFT JOIN dbo.Courses c ON e.CourseID = c.CourseID
                GROUP BY s.StudentID, s.StudentName
                ORDER BY s.StudentID;";

            var table = new DataTable();
            await using var connection = Database.CreateConnection();
            await connection.OpenAsync(cancellationToken);
            await using var command = new SqlCommand(query, connection);
            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            table.Load(reader);
            return table;
        }

        public async Task<StudentImportResult> ImportStudentsAsync(
            IReadOnlyCollection<StudentImportRow> rows,
            CancellationToken cancellationToken = default)
        {
            var issues = new List<StudentImportIssue>();
            int imported = 0;

            await using var connection = Database.CreateConnection();
            await connection.OpenAsync(cancellationToken);
            await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync(cancellationToken);

            try
            {
                foreach (StudentImportRow row in rows)
                {
                    await using var existsCommand = new SqlCommand(
                        "SELECT COUNT(1) FROM dbo.Students WHERE StudentID = @StudentID;",
                        connection, transaction);
                    existsCommand.Parameters.Add("@StudentID", SqlDbType.VarChar, 20).Value = row.StudentID;
                    bool exists = Convert.ToInt32(await existsCommand.ExecuteScalarAsync(cancellationToken)) > 0;

                    if (exists)
                    {
                        issues.Add(new StudentImportIssue(row.RowNumber, row.StudentID, "Student ID already exists in the database."));
                        continue;
                    }

                    await using var insertCommand = new SqlCommand(
                        "INSERT INTO dbo.Students (StudentID, StudentName) VALUES (@StudentID, @StudentName);",
                        connection, transaction);
                    insertCommand.Parameters.Add("@StudentID", SqlDbType.VarChar, 20).Value = row.StudentID;
                    insertCommand.Parameters.Add("@StudentName", SqlDbType.NVarChar, 150).Value = row.StudentName;
                    await insertCommand.ExecuteNonQueryAsync(cancellationToken);
                    imported++;
                }

                await transaction.CommitAsync(cancellationToken);
                return new StudentImportResult(imported, issues);
            }
            catch
            {
                await transaction.RollbackAsync(CancellationToken.None);
                throw;
            }
        }
    }
}

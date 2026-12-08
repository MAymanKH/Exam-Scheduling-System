using System;
using System.Data;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Data.SqlClient;

namespace ExamSchedulingSystem
{
    public class StudentRepository
    {
        public async Task<DataTable> GetAllStudentsAsync(
            CancellationToken cancellationToken = default)
        {
            const string query = @"
                SELECT
                    s.StudentID AS [Student ID],
                    s.StudentName AS [Student Name],
                    COUNT(e.CourseID) AS [Course Count],
                    ISNULL(STRING_AGG(c.CourseName, ', '), '') AS [Courses]
                FROM Students AS s
                LEFT JOIN Enrollments AS e ON e.StudentID = s.StudentID
                LEFT JOIN Courses AS c ON c.CourseID = e.CourseID
                GROUP BY s.StudentID, s.StudentName
                ORDER BY s.StudentID;";

            var result = new DataTable();
            result.Columns.Add("Student ID", typeof(string));
            result.Columns.Add("Student Name", typeof(string));
            result.Columns.Add("Course Count", typeof(int));
            result.Columns.Add("Courses", typeof(string));

            await using var connection = Database.CreateConnection();
            await connection.OpenAsync(cancellationToken);

            await using var command = new SqlCommand(query, connection);
            await using var reader = await command.ExecuteReaderAsync(cancellationToken);

            int idOrdinal = reader.GetOrdinal("Student ID");
            int nameOrdinal = reader.GetOrdinal("Student Name");
            int countOrdinal = reader.GetOrdinal("Course Count");
            int coursesOrdinal = reader.GetOrdinal("Courses");

            // Read each row asynchronously instead of calling DataTable.Load(reader),
            // which reads synchronously and can block the UI thread.
            while (await reader.ReadAsync(cancellationToken))
            {
                result.Rows.Add(
                    reader.IsDBNull(idOrdinal) ? string.Empty : reader.GetString(idOrdinal),
                    reader.IsDBNull(nameOrdinal) ? string.Empty : reader.GetString(nameOrdinal),
                    reader.IsDBNull(countOrdinal) ? 0 : reader.GetInt32(countOrdinal),
                    reader.IsDBNull(coursesOrdinal) ? string.Empty : reader.GetString(coursesOrdinal));
            }

            // Return the completed table. The UI binds it only after all rows are read.
            return result;
        }
    }
}

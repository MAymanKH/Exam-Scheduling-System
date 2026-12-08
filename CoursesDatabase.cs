
using Microsoft.Data.SqlClient;
using System.Data;

namespace ExamSchedulingSystem
{
    internal static class CoursesDatabase
    {
        public static async Task<DataTable> GetCoursesAsync(
            string search = "",
            string subject = "",
            CancellationToken cancellationToken = default)
        {
            DataTable dt = new DataTable();

            using (SqlConnection con = Database.CreateConnection())
            {
                string query = @"
                    SELECT CourseID, CourseName
                    FROM dbo.Courses
                    WHERE
                    (
                        CourseID LIKE @Search
                        OR CourseName LIKE @Search
                    )
                    AND CourseID LIKE @Subject
                    ORDER BY CourseID";

                using (SqlCommand cmd = new SqlCommand(query, con))
                {
                    cmd.Parameters.Add(
                        "@Search", SqlDbType.NVarChar, 152
                    ).Value = "%" + search.Trim() + "%";

                    cmd.Parameters.Add(
                        "@Subject", SqlDbType.VarChar, 21
                    ).Value = subject.Trim() + "%";

                    await con.OpenAsync(cancellationToken);
                    using (SqlDataReader reader =
                        await cmd.ExecuteReaderAsync(cancellationToken))
                    {
                        dt.Columns.Add("CourseID", typeof(string));
                        dt.Columns.Add("CourseName", typeof(string));

                        while (await reader.ReadAsync(cancellationToken))
                        {
                            dt.Rows.Add(
                                reader["CourseID"].ToString(),
                                reader["CourseName"].ToString()
                            );
                        }
                    }
                }
            }

            return dt;
        }

        public static async Task<string[]> GetCourseIdsAsync(
            CancellationToken cancellationToken = default)
        {
            DataTable courses = await GetCoursesAsync(
                cancellationToken: cancellationToken);

            return courses.AsEnumerable()
                .Select(row => row.Field<string>("CourseID")!)
                .ToArray();
        }
    }
}

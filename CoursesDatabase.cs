using Microsoft.Data.SqlClient;
using System.Data;

namespace ExamSchedulingSystem
{
    internal static class CoursesDatabase
    {
        public static DataTable GetCourses(
            string search = "", string subject = "")
        {
            DataTable dt = new DataTable();

            using (SqlConnection con =
                DatabaseConnection.GetConnection())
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

                using (SqlCommand cmd =
                    new SqlCommand(query, con))
                {
                    cmd.Parameters.Add(
                        "@Search", SqlDbType.NVarChar, 152
                    ).Value = "%" + search.Trim() + "%";

                    cmd.Parameters.Add(
                        "@Subject", SqlDbType.VarChar, 21
                    ).Value = subject.Trim() + "%";

                    using (SqlDataAdapter adapter =
                        new SqlDataAdapter(cmd))
                    {
                        adapter.Fill(dt);
                    }
                }
            }

            return dt;
        }

        public static string[] GetCourseIds()
        {
            return GetCourses()
                .AsEnumerable()
                .Select(row => row.Field<string>("CourseID")!)
                .ToArray();
        }
    }
}
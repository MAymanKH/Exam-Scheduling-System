//using System.Data;
//using Microsoft.Data.SqlClient;

//namespace ExamSchedulingSystem
//{
//    public class StudentRepository
//    {
//        public DataTable GetAllStudents()
//        {
//            DataTable studentsTable = new DataTable();

//            string query = @"
//                SELECT
//                    s.StudentID AS [Student ID],
//                    s.StudentName AS [Student Name],
//                    COUNT(e.CourseID) AS [Course Count],
//                    ISNULL(
//                        STRING_AGG(c.CourseName, ', '),
//                        ''
//                    ) AS Courses
//                FROM Students s
//                LEFT JOIN Enrollments e
//                    ON s.StudentID = e.StudentID
//                LEFT JOIN Courses c
//                    ON e.CourseID = c.CourseID
//                GROUP BY
//                    s.StudentID,
//                    s.StudentName
//                ORDER BY s.StudentID;
//            ";

//            // mohamed ayman
//            using (SqlConnection connection = DatabaseConnection.GetConnection())
//            {
//                using (SqlDataAdapter adapter =
//                       new SqlDataAdapter(query, connection))
//                {
//                    adapter.Fill(studentsTable);
//                }
//            }

//            return studentsTable;
//        }
//    }
//}
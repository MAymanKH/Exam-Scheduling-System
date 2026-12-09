namespace ExamSchedulingSystem
{
    internal sealed record DashboardData(
        int Students, int Courses, int Conflicts, int Halls, int? ScheduleId,
        List<DashboardData.DashboardExam> Exams, (string Label, int Value)[] EnrollmentsBySubject)
    {
        internal sealed record DashboardExam(string CourseId, DateTime Date, TimeSpan Start, TimeSpan End, string Room);

        internal static async Task<DashboardData> LoadAsync()
        {
            using var connection = Database.CreateConnection();
            await connection.OpenAsync();
            using var command = connection.CreateCommand();
            command.CommandText = """
                DECLARE @ScheduleID int;
                SELECT TOP (1) @ScheduleID = ScheduleID
                FROM dbo.Schedules
                ORDER BY CreatedAt DESC, ScheduleID DESC;

                -- An exam can use multiple rooms in the same slot.
                WITH ExamSlots AS (
                    SELECT DISTINCT e.ExamID, e.CourseID, t.ExamDate, t.StartTime, t.EndTime
                    FROM dbo.Exams AS e
                    JOIN dbo.ExamAllocations AS a ON a.ExamID = e.ExamID
                    JOIN dbo.TimeSlots AS t ON t.SlotID = a.SlotID
                    WHERE e.ScheduleID = @ScheduleID
                ), ConflictingCourses AS (
                    SELECT DISTINCT a.CourseID AS FirstCourseID, b.CourseID AS SecondCourseID
                    FROM ExamSlots AS a
                    JOIN ExamSlots AS b ON a.ExamID < b.ExamID
                        AND a.ExamDate = b.ExamDate
                        AND a.StartTime < b.EndTime
                        AND b.StartTime < a.EndTime
                )
                SELECT (SELECT COUNT(*) FROM dbo.Students),
                       (SELECT COUNT(*) FROM dbo.Courses),
                       (SELECT COUNT(*)
                        FROM ConflictingCourses AS c
                        JOIN dbo.Enrollments AS e ON e.CourseID = c.FirstCourseID
                        JOIN dbo.Enrollments AS other ON other.CourseID = c.SecondCourseID
                            AND other.StudentID = e.StudentID),
                       (SELECT COUNT(*) FROM dbo.Rooms),
                       @ScheduleID;

                SELECT e.CourseID, t.ExamDate, t.StartTime, t.EndTime, r.RoomName
                FROM dbo.Exams AS e
                JOIN dbo.ExamAllocations AS a ON a.ExamID = e.ExamID
                JOIN dbo.TimeSlots AS t ON t.SlotID = a.SlotID
                JOIN dbo.Rooms AS r ON r.RoomID = a.RoomID
                WHERE e.ScheduleID = @ScheduleID
                ORDER BY t.ExamDate, t.StartTime, e.CourseID, r.RoomName;

                SELECT c.CourseID, COUNT(e.StudentID)
                FROM dbo.Courses AS c
                LEFT JOIN dbo.Enrollments AS e ON e.CourseID = c.CourseID
                GROUP BY c.CourseID;
                """;

            using var reader = await command.ExecuteReaderAsync();
            await reader.ReadAsync();
            int students = reader.GetInt32(0);
            int courses = reader.GetInt32(1);
            int conflicts = reader.GetInt32(2);
            int halls = reader.GetInt32(3);
            int? scheduleId = reader.IsDBNull(4) ? null : reader.GetInt32(4);

            var exams = new List<DashboardExam>();
            await reader.NextResultAsync();
            while (await reader.ReadAsync())
            {
                exams.Add(new DashboardExam(reader.GetString(0), reader.GetDateTime(1),
                    reader.GetTimeSpan(2), reader.GetTimeSpan(3), reader.GetString(4)));
            }

            var enrollments = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            await reader.NextResultAsync();
            while (await reader.ReadAsync())
            {
                string subject = new(reader.GetString(0).TakeWhile(char.IsLetter).ToArray());
                if (subject.Length == 0)
                    subject = "Other";
                enrollments[subject] = enrollments.GetValueOrDefault(subject) + reader.GetInt32(1);
            }

            var bySubject = enrollments.OrderByDescending(entry => entry.Value)
                .ThenBy(entry => entry.Key).Select(entry => (entry.Key, entry.Value)).ToArray();
            return new DashboardData(students, courses, conflicts, halls, scheduleId, exams, bySubject);
        }
    }
}

using System.Data;
using Microsoft.Data.SqlClient;
using ExamSchedulingSystem.Scheduling.Models;

namespace ExamSchedulingSystem.Scheduling.Data
{
    /// <summary>
    /// All SQL for the Scheduling module. The connection comes from the shared
    /// connection class through a factory, e.g.:
    ///     new SchedulingRepository(() => DbConnection.GetConnection());
    /// The factory must return a NEW, CLOSED SqlConnection each time.
    /// </summary>
    public class SchedulingRepository
    {
        private static readonly string[] AllowedStatuses = { "Draft", "Approved", "Published" };
        private readonly Func<SqlConnection> _connectionFactory;

        public SchedulingRepository(Func<SqlConnection> connectionFactory)
        {
            _connectionFactory = connectionFactory ?? throw new ArgumentNullException(nameof(connectionFactory));
        }

        // ---------------------------------------------------------------
        // Reading input for the algorithm (SqlDataReader)
        // ---------------------------------------------------------------

        public List<CourseInfo> LoadCourses()
        {
            const string sql = @"
                SELECT c.CourseID, c.CourseName, COUNT(e.StudentID) AS EnrolledCount
                FROM dbo.Courses c
                LEFT JOIN dbo.Enrollments e ON e.CourseID = c.CourseID
                GROUP BY c.CourseID, c.CourseName
                ORDER BY c.CourseID;";

            var list = new List<CourseInfo>();
            using var conn = _connectionFactory();
            conn.Open();
            using var cmd = new SqlCommand(sql, conn);
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                list.Add(new CourseInfo
                {
                    CourseID = reader.GetString(0),
                    CourseName = reader.GetString(1),
                    EnrolledCount = reader.GetInt32(2)
                });
            }
            return list;
        }

        public List<RoomInfo> LoadRooms()
        {
            const string sql = "SELECT RoomID, RoomName, Capacity FROM dbo.Rooms ORDER BY RoomName;";

            var list = new List<RoomInfo>();
            using var conn = _connectionFactory();
            conn.Open();
            using var cmd = new SqlCommand(sql, conn);
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                list.Add(new RoomInfo
                {
                    RoomID = reader.GetInt32(0),
                    RoomName = reader.GetString(1),
                    Capacity = reader.GetInt32(2)
                });
            }
            return list;
        }

        public List<TimeSlotInfo> LoadTimeSlots()
        {
            const string sql = @"
                SELECT SlotID, ExamDate, StartTime, EndTime
                FROM dbo.TimeSlots
                ORDER BY ExamDate, StartTime;";

            var list = new List<TimeSlotInfo>();
            using var conn = _connectionFactory();
            conn.Open();
            using var cmd = new SqlCommand(sql, conn);
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                list.Add(new TimeSlotInfo
                {
                    SlotID = reader.GetInt32(0),
                    ExamDate = reader.GetDateTime(1),
                    StartTime = reader.GetTimeSpan(2),
                    EndTime = reader.GetTimeSpan(3)
                });
            }
            return list;
        }

        /// <summary>StudentID -> list of CourseIDs the student is enrolled in.</summary>
        public Dictionary<string, List<string>> LoadStudentCourses()
        {
            const string sql = "SELECT StudentID, CourseID FROM dbo.Enrollments;";

            var map = new Dictionary<string, List<string>>();
            using var conn = _connectionFactory();
            conn.Open();
            using var cmd = new SqlCommand(sql, conn);
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                string student = reader.GetString(0);
                string course = reader.GetString(1);
                if (!map.TryGetValue(student, out var courses))
                    map[student] = courses = new List<string>();
                courses.Add(course);
            }
            return map;
        }

        // ---------------------------------------------------------------
        // Saving the generated schedule (Transaction: Commit / Rollback)
        // ---------------------------------------------------------------

        /// <summary>
        /// Saves Schedules + Exams + ExamAllocations in ONE transaction.
        /// Either everything is saved, or nothing is. Returns the new ScheduleID.
        /// Cancelling (before the Commit) throws OperationCanceledException and rolls everything back.
        /// </summary>
        public int SaveSchedule(
            ScheduleGenerationResult result,
            string status = "Draft",
            CancellationToken cancellationToken = default,
            Action<int, int>? examSaved = null)
        {
            if (result == null) throw new ArgumentNullException(nameof(result));
            if (result.Assignments.Count == 0)
                throw new InvalidOperationException("There are no exams to save.");
            if (!AllowedStatuses.Contains(status))
                throw new ArgumentException("Invalid status.", nameof(status));

            using var conn = _connectionFactory();
            conn.Open();
            using var tx = conn.BeginTransaction();

            try
            {
                int scheduleId;
                using (var cmd = new SqlCommand(
                    "INSERT INTO dbo.Schedules (Status) OUTPUT INSERTED.ScheduleID VALUES (@Status);",
                    conn, tx))
                {
                    cmd.Parameters.Add("@Status", SqlDbType.VarChar, 20).Value = status;
                    scheduleId = (int)cmd.ExecuteScalar()!;
                }

                int saved = 0;
                foreach (var exam in result.Assignments)
                {
                    cancellationToken.ThrowIfCancellationRequested();

                    int examId;
                    using (var cmd = new SqlCommand(
                        @"INSERT INTO dbo.Exams (ScheduleID, CourseID)
                          OUTPUT INSERTED.ExamID
                          VALUES (@ScheduleID, @CourseID);", conn, tx))
                    {
                        cmd.Parameters.Add("@ScheduleID", SqlDbType.Int).Value = scheduleId;
                        cmd.Parameters.Add("@CourseID", SqlDbType.VarChar, 20).Value = exam.Course.CourseID;
                        examId = (int)cmd.ExecuteScalar()!;
                    }

                    // One allocation row per (room, slot): an exam can use several rooms and several slots.
                    foreach (var slot in exam.Slots)
                    {
                        foreach (var room in exam.Rooms)
                        {
                            using var cmd = new SqlCommand(
                                @"INSERT INTO dbo.ExamAllocations (ExamID, RoomID, SlotID)
                                  VALUES (@ExamID, @RoomID, @SlotID);", conn, tx);
                            cmd.Parameters.Add("@ExamID", SqlDbType.Int).Value = examId;
                            cmd.Parameters.Add("@RoomID", SqlDbType.Int).Value = room.RoomID;
                            cmd.Parameters.Add("@SlotID", SqlDbType.Int).Value = slot.SlotID;
                            cmd.ExecuteNonQuery();
                        }
                    }

                    examSaved?.Invoke(++saved, result.Assignments.Count);
                }

                cancellationToken.ThrowIfCancellationRequested();
                tx.Commit();
                return scheduleId;
            }
            catch
            {
                try { tx.Rollback(); } catch { /* connection already broken; nothing to roll back */ }
                throw;
            }
        }

        // ---------------------------------------------------------------
        // Display (DataTable + SqlDataAdapter -> DataGridView)
        // ---------------------------------------------------------------

        /// <summary>All saved schedules with their exam counts, newest first.</summary>
        public DataTable GetSchedules()
        {
            const string sql = @"
                SELECT s.ScheduleID, s.CreatedAt, s.Status, COUNT(ex.ExamID) AS ExamCount
                FROM dbo.Schedules s
                LEFT JOIN dbo.Exams ex ON ex.ScheduleID = s.ScheduleID
                GROUP BY s.ScheduleID, s.CreatedAt, s.Status
                ORDER BY s.ScheduleID DESC;";

            var table = new DataTable();
            using var conn = _connectionFactory();
            using var adapter = new SqlDataAdapter(sql, conn);
            adapter.Fill(table);
            return table;
        }

        /// <summary>ScheduleID of the most recently created schedule, or null if none is saved.</summary>
        public int? GetLatestScheduleId()
        {
            const string sql = @"
                SELECT TOP (1) ScheduleID
                FROM dbo.Schedules
                ORDER BY CreatedAt DESC, ScheduleID DESC;";

            using var conn = _connectionFactory();
            conn.Open();
            using var cmd = new SqlCommand(sql, conn);
            object? value = cmd.ExecuteScalar();
            return value == null || value == DBNull.Value ? null : (int)value;
        }

        /// <summary>The full timetable of one schedule (one row per exam, room and slot).</summary>
        public DataTable GetScheduleDetails(int scheduleId)
        {
            const string sql = @"
                SELECT ex.ExamID, c.CourseID, c.CourseName,
                       t.ExamDate, t.StartTime, t.EndTime,
                       r.RoomName, r.Capacity,
                       (SELECT COUNT(*) FROM dbo.Enrollments en
                        WHERE en.CourseID = c.CourseID) AS Students
                FROM dbo.Exams ex
                JOIN dbo.Courses c          ON c.CourseID = ex.CourseID
                JOIN dbo.ExamAllocations a  ON a.ExamID   = ex.ExamID
                JOIN dbo.Rooms r            ON r.RoomID   = a.RoomID
                JOIN dbo.TimeSlots t        ON t.SlotID   = a.SlotID
                WHERE ex.ScheduleID = @ScheduleID
                ORDER BY t.ExamDate, t.StartTime, c.CourseID, r.RoomName;";

            var table = new DataTable();
            using var conn = _connectionFactory();
            using var adapter = new SqlDataAdapter(sql, conn);
            adapter.SelectCommand.Parameters.Add("@ScheduleID", SqlDbType.Int).Value = scheduleId;
            adapter.Fill(table);
            return table;
        }

        /// <summary>Number of exams per day in one saved schedule (for the "Busiest exam days" chart).</summary>
        public List<(DateTime Date, int Exams)> GetExamsPerDay(int scheduleId)
        {
            const string sql = @"
                SELECT t.ExamDate, COUNT(DISTINCT ex.ExamID)
                FROM dbo.Exams ex
                JOIN dbo.ExamAllocations a ON a.ExamID = ex.ExamID
                JOIN dbo.TimeSlots t       ON t.SlotID = a.SlotID
                WHERE ex.ScheduleID = @ScheduleID
                GROUP BY t.ExamDate
                ORDER BY t.ExamDate;";

            var list = new List<(DateTime Date, int Exams)>();
            using var conn = _connectionFactory();
            conn.Open();
            using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.Add("@ScheduleID", SqlDbType.Int).Value = scheduleId;
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
                list.Add((reader.GetDateTime(0), reader.GetInt32(1)));
            return list;
        }

        /// <summary>The exams of one saved schedule with their slots and rooms (for the conflict report).</summary>
        public List<ExamSpan> LoadExamSpans(int scheduleId)
        {
            const string sql = @"
                SELECT ex.ExamID, c.CourseID, c.CourseName, t.ExamDate, t.StartTime, t.EndTime, r.RoomName
                FROM dbo.Exams ex
                JOIN dbo.Courses c          ON c.CourseID = ex.CourseID
                JOIN dbo.ExamAllocations a  ON a.ExamID   = ex.ExamID
                JOIN dbo.Rooms r            ON r.RoomID   = a.RoomID
                JOIN dbo.TimeSlots t        ON t.SlotID   = a.SlotID
                WHERE ex.ScheduleID = @ScheduleID
                ORDER BY ex.ExamID, t.ExamDate, t.StartTime, r.RoomName;";

            // One database row per (room, slot): collect the distinct slots and rooms of each exam.
            var exams = new Dictionary<int, (string CourseId, string CourseName, List<ExamSlotRange> Slots, List<string> Rooms)>();
            using var conn = _connectionFactory();
            conn.Open();
            using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.Add("@ScheduleID", SqlDbType.Int).Value = scheduleId;
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                int examId = reader.GetInt32(0);
                if (!exams.TryGetValue(examId, out var exam))
                    exams[examId] = exam = (reader.GetString(1), reader.GetString(2),
                        new List<ExamSlotRange>(), new List<string>());

                var slot = new ExamSlotRange(reader.GetDateTime(3), reader.GetTimeSpan(4), reader.GetTimeSpan(5));
                if (!exam.Slots.Contains(slot)) exam.Slots.Add(slot);
                string room = reader.GetString(6);
                if (!exam.Rooms.Contains(room)) exam.Rooms.Add(room);
            }

            return exams.Select(e => new ExamSpan(e.Key, e.Value.CourseId, e.Value.CourseName,
                e.Value.Slots, e.Value.Rooms)).ToList();
        }

        /// <summary>Every student enrollment with the student's name.</summary>
        public List<StudentEnrollment> LoadEnrollmentsWithNames()
        {
            const string sql = @"
                SELECT e.StudentID, s.StudentName, e.CourseID
                FROM dbo.Enrollments e
                JOIN dbo.Students s ON s.StudentID = e.StudentID
                ORDER BY e.StudentID, e.CourseID;";

            var list = new List<StudentEnrollment>();
            using var conn = _connectionFactory();
            conn.Open();
            using var cmd = new SqlCommand(sql, conn);
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
                list.Add(new StudentEnrollment(reader.GetString(0), reader.GetString(1), reader.GetString(2)));
            return list;
        }

        // ---------------------------------------------------------------
        // Manage saved schedules
        // ---------------------------------------------------------------

        public void UpdateStatus(int scheduleId, string status)
        {
            if (!AllowedStatuses.Contains(status))
                throw new ArgumentException("Status must be Draft, Approved or Published.", nameof(status));

            using var conn = _connectionFactory();
            conn.Open();
            using var cmd = new SqlCommand(
                "UPDATE dbo.Schedules SET Status = @Status WHERE ScheduleID = @ScheduleID;", conn);
            cmd.Parameters.Add("@Status", SqlDbType.VarChar, 20).Value = status;
            cmd.Parameters.Add("@ScheduleID", SqlDbType.Int).Value = scheduleId;
            if (cmd.ExecuteNonQuery() == 0)
                throw new InvalidOperationException("Schedule not found.");
        }

        /// <summary>Deletes a schedule and its dependents in the right order, in one transaction.</summary>
        public void DeleteSchedule(int scheduleId)
        {
            using var conn = _connectionFactory();
            conn.Open();
            using var tx = conn.BeginTransaction();

            try
            {
                Execute(conn, tx,
                    @"DELETE a FROM dbo.ExamAllocations a
                      JOIN dbo.Exams ex ON ex.ExamID = a.ExamID
                      WHERE ex.ScheduleID = @ScheduleID;", scheduleId);
                Execute(conn, tx, "DELETE FROM dbo.Exams WHERE ScheduleID = @ScheduleID;", scheduleId);
                Execute(conn, tx, "DELETE FROM dbo.Schedules WHERE ScheduleID = @ScheduleID;", scheduleId);
                tx.Commit();
            }
            catch
            {
                try { tx.Rollback(); } catch { }
                throw;
            }
        }

        private static void Execute(SqlConnection conn, SqlTransaction tx, string sql, int scheduleId)
        {
            using var cmd = new SqlCommand(sql, conn, tx);
            cmd.Parameters.Add("@ScheduleID", SqlDbType.Int).Value = scheduleId;
            cmd.ExecuteNonQuery();
        }
    }
}

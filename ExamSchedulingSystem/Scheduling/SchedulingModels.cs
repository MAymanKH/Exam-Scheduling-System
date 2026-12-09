namespace ExamSchedulingSystem.Scheduling.Models
{
    public class CourseInfo
    {
        public string CourseID { get; set; } = "";
        public string CourseName { get; set; } = "";
        /// <summary>Calculated from Enrollments (not stored).</summary>
        public int EnrolledCount { get; set; }
        /// <summary>
        /// How many back-to-back time slots the exam needs. Default 1.
        /// The database has no column for this yet; see SchedulingService.Generate.
        /// </summary>
        public int SlotsNeeded { get; set; } = 1;
    }

    public class RoomInfo
    {
        public int RoomID { get; set; }
        public string RoomName { get; set; } = "";
        public int Capacity { get; set; }
    }

    public class TimeSlotInfo
    {
        public int SlotID { get; set; }
        public DateTime ExamDate { get; set; }
        public TimeSpan StartTime { get; set; }
        public TimeSpan EndTime { get; set; }

        /// <summary>True when both slots are on the same date and their time ranges intersect.</summary>
        public bool OverlapsWith(TimeSlotInfo other)
        {
            return ExamDate.Date == other.ExamDate.Date
                && StartTime < other.EndTime
                && other.StartTime < EndTime;
        }

        public override string ToString()
            => $"{ExamDate:yyyy-MM-dd} {StartTime:hh\\:mm}-{EndTime:hh\\:mm}";
    }

    /// <summary>
    /// One exam: a course, one or more back-to-back time slots, and one or more rooms.
    /// The same rooms are used for every slot of the exam.
    /// </summary>
    public class ExamAssignment
    {
        public CourseInfo Course { get; set; } = new CourseInfo();
        public List<TimeSlotInfo> Slots { get; set; } = new List<TimeSlotInfo>();
        public List<RoomInfo> Rooms { get; set; } = new List<RoomInfo>();

        public TimeSlotInfo FirstSlot => Slots[0];

        /// <summary>True when any slot of this exam overlaps any of the given slots.</summary>
        public bool OverlapsWith(IEnumerable<TimeSlotInfo> other)
        {
            var otherList = other as IList<TimeSlotInfo> ?? other.ToList();
            return Slots.Any(mine => otherList.Any(mine.OverlapsWith));
        }
    }

    public class UnscheduledCourse
    {
        public CourseInfo Course { get; set; } = new CourseInfo();
        public string Reason { get; set; } = "";
    }

    /// <summary>One time range of a saved exam (an exam can have several back-to-back slots).</summary>
    public record ExamSlotRange(DateTime Date, TimeSpan Start, TimeSpan End);

    /// <summary>A saved exam as read from the database: its slots and rooms.</summary>
    public record ExamSpan(int ExamId, string CourseId, string CourseName,
        IReadOnlyList<ExamSlotRange> Slots, IReadOnlyList<string> Rooms)
    {
        public ExamSlotRange FirstSlot => Slots.OrderBy(s => s.Date).ThenBy(s => s.Start).First();
        public ExamSlotRange LastSlot => Slots.OrderBy(s => s.Date).ThenBy(s => s.Start).Last();
    }

    public record StudentEnrollment(string StudentId, string StudentName, string CourseId);

    /// <summary>A student who has two exams of the same schedule at overlapping times.</summary>
    public record StudentConflict(string StudentId, string StudentName, DateTime Date, ExamSpan First, ExamSpan Second);

    /// <summary>Progress of Generate / Save, reported to the GUI (0-100 and a short message).</summary>
    public record GenerationProgress(int Percent, string Message);

    public class ScheduleGenerationResult
    {
        public List<ExamAssignment> Assignments { get; } = new List<ExamAssignment>();
        public List<UnscheduledCourse> Unscheduled { get; } = new List<UnscheduledCourse>();
        public bool IsComplete => Unscheduled.Count == 0;
    }
}

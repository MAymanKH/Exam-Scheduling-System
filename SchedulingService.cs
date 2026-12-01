using System.Data;
using ExamSchedulingSystem.Scheduling.Algorithm;
using ExamSchedulingSystem.Scheduling.Data;
using ExamSchedulingSystem.Scheduling.Models;

namespace ExamSchedulingSystem.Scheduling.Services
{
    /// <summary>What the Generate / Save / display buttons on the form call.</summary>
    public class SchedulingService
    {
        private readonly SchedulingRepository _repo;
        private readonly ExamSchedulerAlgorithm _algorithm = new ExamSchedulerAlgorithm();

        public SchedulingService(SchedulingRepository repo)
        {
            _repo = repo ?? throw new ArgumentNullException(nameof(repo));
        }

        /// <summary>
        /// Reads the data from the database and runs the algorithm. Nothing is saved yet.
        /// <paramref name="slotsNeededByCourse"/> (CourseID -> number of back-to-back slots) is optional;
        /// courses that are not in it get 1 slot.
        /// Throws InvalidOperationException (with a message for the user) when a required table is empty.
        /// </summary>
        public ScheduleGenerationResult Generate(IDictionary<string, int>? slotsNeededByCourse = null)
        {
            var courses = _repo.LoadCourses();
            var rooms = _repo.LoadRooms();
            var slots = _repo.LoadTimeSlots();
            var studentCourses = _repo.LoadStudentCourses();

            if (courses.Count == 0) throw new InvalidOperationException("There are no courses in the database.");
            if (rooms.Count == 0) throw new InvalidOperationException("There are no rooms in the database.");
            if (slots.Count == 0) throw new InvalidOperationException("There are no time slots in the database.");
            if (studentCourses.Count == 0)
                throw new InvalidOperationException(
                    "There are no student enrollments in the database, so no schedule was generated.");

            if (slotsNeededByCourse != null)
            {
                foreach (var course in courses)
                {
                    if (slotsNeededByCourse.TryGetValue(course.CourseID, out int needed) && needed > 1)
                        course.SlotsNeeded = needed;
                }
            }

            return _algorithm.Generate(courses, rooms, slots, studentCourses);
        }

        /// <summary>Saves the result (transaction) and returns the new ScheduleID.</summary>
        public int Save(ScheduleGenerationResult result) => _repo.SaveSchedule(result);

        /// <summary>ScheduleID of the most recent saved schedule, or null.</summary>
        public int? GetLatestScheduleId() => _repo.GetLatestScheduleId();

        public DataTable GetSchedules() => _repo.GetSchedules();
        public DataTable GetScheduleDetails(int scheduleId) => _repo.GetScheduleDetails(scheduleId);
        public void UpdateStatus(int scheduleId, string status) => _repo.UpdateStatus(scheduleId, status);
        public void DeleteSchedule(int scheduleId) => _repo.DeleteSchedule(scheduleId);
    }
}

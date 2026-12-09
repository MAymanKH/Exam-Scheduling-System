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
        /// Demo helper: milliseconds to pause after each course / saved exam, so the progress bar and
        /// the Cancel button can be seen with the small sample data. Keep it 0 in normal use.
        /// The pause ends immediately when the operation is cancelled.
        /// </summary>
        public int DemoDelayMs { get; set; }

        /// <summary>
        /// Reads the data from the database and runs the algorithm. Nothing is saved yet.
        /// <paramref name="slotsNeededByCourse"/> (CourseID -> number of back-to-back slots) is optional;
        /// courses that are not in it get 1 slot.
        /// <paramref name="progress"/> receives 0-80 %; call it from the UI thread's Progress&lt;T&gt; and the
        /// reports are marshalled back to the UI automatically. Cancelling throws OperationCanceledException.
        /// Throws InvalidOperationException (with a message for the user) when a required table is empty.
        /// </summary>
        public ScheduleGenerationResult Generate(
            IDictionary<string, int>? slotsNeededByCourse = null,
            IProgress<GenerationProgress>? progress = null,
            CancellationToken cancellationToken = default)
        {
            progress?.Report(new GenerationProgress(0, "Loading courses..."));
            var courses = _repo.LoadCourses();
            cancellationToken.ThrowIfCancellationRequested();

            progress?.Report(new GenerationProgress(5, "Loading rooms..."));
            var rooms = _repo.LoadRooms();
            cancellationToken.ThrowIfCancellationRequested();

            progress?.Report(new GenerationProgress(10, "Loading time slots..."));
            var slots = _repo.LoadTimeSlots();
            cancellationToken.ThrowIfCancellationRequested();

            progress?.Report(new GenerationProgress(15, "Loading enrollments..."));
            var studentCourses = _repo.LoadStudentCourses();
            cancellationToken.ThrowIfCancellationRequested();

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

            // The algorithm owns 20 % -> 80 %.
            var result = _algorithm.Generate(courses, rooms, slots, studentCourses,
                (done, total) =>
                {
                    progress?.Report(new GenerationProgress(20 + done * 60 / total,
                        $"Scheduling courses ({done}/{total})..."));
                    Pause(cancellationToken);
                },
                cancellationToken);

            progress?.Report(new GenerationProgress(80, "Schedule generated."));
            return result;
        }

        /// <summary>
        /// Saves the result in one transaction and returns the new ScheduleID. Reports 80-100 %.
        /// Cancelling before the Commit rolls everything back (nothing is saved).
        /// </summary>
        public int Save(
            ScheduleGenerationResult result,
            IProgress<GenerationProgress>? progress = null,
            CancellationToken cancellationToken = default)
        {
            progress?.Report(new GenerationProgress(80, "Saving schedule..."));
            int scheduleId = _repo.SaveSchedule(result, "Draft", cancellationToken,
                (done, total) =>
                {
                    progress?.Report(new GenerationProgress(80 + done * 20 / total,
                        $"Saving exams ({done}/{total})..."));
                    Pause(cancellationToken);
                });
            progress?.Report(new GenerationProgress(100, "Done."));
            return scheduleId;
        }

        private void Pause(CancellationToken cancellationToken)
        {
            if (DemoDelayMs > 0)
                cancellationToken.WaitHandle.WaitOne(DemoDelayMs);   // returns early when cancelled
        }

        /// <summary>ScheduleID of the most recent saved schedule, or null.</summary>
        public int? GetLatestScheduleId() => _repo.GetLatestScheduleId();

        /// <summary>Exams per day of one saved schedule (chart data).</summary>
        public List<(DateTime Date, int Exams)> GetExamsPerDay(int scheduleId) => _repo.GetExamsPerDay(scheduleId);

        /// <summary>Students who have two exams at overlapping times in one saved schedule.</summary>
        public List<StudentConflict> GetConflicts(int scheduleId)
            => ScheduleConflictFinder.Find(_repo.LoadExamSpans(scheduleId), _repo.LoadEnrollmentsWithNames());

        public DataTable GetSchedules() => _repo.GetSchedules();
        public DataTable GetScheduleDetails(int scheduleId) => _repo.GetScheduleDetails(scheduleId);
        public void UpdateStatus(int scheduleId, string status) => _repo.UpdateStatus(scheduleId, status);
        public void DeleteSchedule(int scheduleId) => _repo.DeleteSchedule(scheduleId);
    }
}

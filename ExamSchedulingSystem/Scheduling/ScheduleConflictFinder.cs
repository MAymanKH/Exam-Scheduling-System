using ExamSchedulingSystem.Scheduling.Models;

namespace ExamSchedulingSystem.Scheduling.Algorithm
{
    /// <summary>
    /// Finds the students who have two exams of the same schedule at overlapping times
    /// (same date, time ranges intersect). Works on in-memory data, so it is easy to test.
    /// </summary>
    public static class ScheduleConflictFinder
    {
        public static List<StudentConflict> Find(IEnumerable<ExamSpan> exams, IEnumerable<StudentEnrollment> enrollments)
        {
            var examByCourse = exams.GroupBy(e => e.CourseId).ToDictionary(g => g.Key, g => g.First());
            var conflicts = new List<StudentConflict>();

            foreach (var student in enrollments.GroupBy(e => e.StudentId))
            {
                string name = student.First().StudentName;
                var theirExams = student.Select(e => e.CourseId).Distinct()
                    .Where(examByCourse.ContainsKey)
                    .Select(course => examByCourse[course])
                    .OrderBy(e => e.FirstSlot.Date).ThenBy(e => e.FirstSlot.Start).ThenBy(e => e.CourseId)
                    .ToList();

                for (int i = 0; i < theirExams.Count; i++)
                    for (int j = i + 1; j < theirExams.Count; j++)
                    {
                        DateTime? day = OverlapDay(theirExams[i], theirExams[j]);
                        if (day != null)
                            conflicts.Add(new StudentConflict(student.Key, name, day.Value, theirExams[i], theirExams[j]));
                    }
            }

            return conflicts.OrderBy(c => c.Date).ThenBy(c => c.StudentId)
                            .ThenBy(c => c.First.CourseId).ThenBy(c => c.Second.CourseId).ToList();
        }

        /// <summary>The date on which two exams overlap, or null if they never do.</summary>
        private static DateTime? OverlapDay(ExamSpan a, ExamSpan b)
        {
            foreach (var x in a.Slots)
                foreach (var y in b.Slots)
                    if (x.Date.Date == y.Date.Date && x.Start < y.End && y.Start < x.End)
                        return x.Date.Date;
            return null;
        }
    }
}

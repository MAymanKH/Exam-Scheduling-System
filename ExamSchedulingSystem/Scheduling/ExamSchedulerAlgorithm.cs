using ExamSchedulingSystem.Scheduling.Models;

namespace ExamSchedulingSystem.Scheduling.Algorithm
{
    /// <summary>
    /// Greedy scheduler. It works only on in-memory data (loaded from the database
    /// by SchedulingRepository), so it is easy to test without SQL Server.
    ///
    /// Rules enforced:
    ///  1. A student never has two exams in overlapping time slots.
    ///  2. A room is never used by two exams in overlapping time slots.
    ///  3. The rooms chosen for an exam have enough total capacity for its enrolled students
    ///     (an exam may use several rooms at the same time).
    ///  4. Each course gets at most one exam. An exam needing N slots (CourseInfo.SlotsNeeded)
    ///     gets N back-to-back slots on the same day, and keeps the same rooms for all of them.
    /// </summary>
    public class ExamSchedulerAlgorithm
    {
        /// <summary>
        /// Largest allowed pause between two slots of the same exam.
        /// Zero means strictly back-to-back (next slot starts exactly when the previous one ends).
        /// </summary>
        public TimeSpan MaxGapBetweenSlots { get; set; } = TimeSpan.Zero;

        public ScheduleGenerationResult Generate(
            IList<CourseInfo> courses,
            IList<RoomInfo> rooms,
            IList<TimeSlotInfo> slots,
            IDictionary<string, List<string>> studentCourses,
            Action<int, int>? courseProcessed = null,
            CancellationToken cancellationToken = default)
        {
            var result = new ScheduleGenerationResult();

            var conflicts = BuildConflictMap(courses, studentCourses);
            var orderedSlots = slots.OrderBy(s => s.ExamDate).ThenBy(s => s.StartTime).ToList();
            var windowsByLength = new Dictionary<int, List<List<TimeSlotInfo>>>();

            // Hardest courses first: most conflicts, then longest, then biggest.
            var orderedCourses = courses
                .OrderByDescending(c => conflicts[c.CourseID].Count)
                .ThenByDescending(c => Math.Max(c.SlotsNeeded, 1))
                .ThenByDescending(c => c.EnrolledCount)
                .ThenBy(c => c.CourseID)
                .ToList();

            var assignedByCourse = new Dictionary<string, ExamAssignment>();
            int processed = 0;

            foreach (var course in orderedCourses)
            {
                cancellationToken.ThrowIfCancellationRequested();
                int needed = Math.Max(course.EnrolledCount, 1);
                int slotsNeeded = Math.Max(course.SlotsNeeded, 1);

                if (!windowsByLength.TryGetValue(slotsNeeded, out var windows))
                    windowsByLength[slotsNeeded] = windows = BuildWindows(orderedSlots, slotsNeeded);

                ExamAssignment? placed = null;
                bool foundConflictFreeWindow = false;

                foreach (var window in windows)
                {
                    if (HasStudentConflict(course, window, conflicts, assignedByCourse))
                        continue;

                    foundConflictFreeWindow = true;

                    var busyRoomIds = new HashSet<int>(
                        result.Assignments
                              .Where(a => a.OverlapsWith(window))
                              .SelectMany(a => a.Rooms.Select(r => r.RoomID)));

                    var freeRooms = rooms.Where(r => !busyRoomIds.Contains(r.RoomID)).ToList();
                    var chosen = PickRooms(freeRooms, needed);
                    if (chosen == null)
                        continue;

                    placed = new ExamAssignment { Course = course, Slots = window, Rooms = chosen };
                    break;
                }

                if (placed != null)
                {
                    result.Assignments.Add(placed);
                    assignedByCourse[course.CourseID] = placed;
                }
                else
                {
                    string reason;
                    if (windows.Count == 0)
                        reason = slotsNeeded == 1
                            ? "There are no time slots."
                            : $"The time slots do not contain {slotsNeeded} back-to-back slots on the same day.";
                    else if (!foundConflictFreeWindow)
                        reason = "Every possible time overlaps with an exam of a course that shares students with it.";
                    else
                        reason = $"No free rooms with enough capacity ({needed} seats needed) in any conflict-free time.";

                    result.Unscheduled.Add(new UnscheduledCourse { Course = course, Reason = reason });
                }

                courseProcessed?.Invoke(++processed, orderedCourses.Count);
            }

            result.Assignments.Sort((a, b) =>
            {
                int d = a.FirstSlot.ExamDate.CompareTo(b.FirstSlot.ExamDate);
                if (d != 0) return d;
                d = a.FirstSlot.StartTime.CompareTo(b.FirstSlot.StartTime);
                return d != 0 ? d : string.CompareOrdinal(a.Course.CourseID, b.Course.CourseID);
            });

            return result;
        }

        /// <summary>
        /// Every possible run of <paramref name="length"/> back-to-back slots on one day,
        /// one run per starting slot (earliest first). For length 1 this is just every slot.
        /// </summary>
        private List<List<TimeSlotInfo>> BuildWindows(List<TimeSlotInfo> ordered, int length)
        {
            var windows = new List<List<TimeSlotInfo>>();

            for (int i = 0; i < ordered.Count; i++)
            {
                var chain = new List<TimeSlotInfo> { ordered[i] };
                int from = i + 1;

                while (chain.Count < length)
                {
                    var last = chain[chain.Count - 1];
                    int nextIndex = -1;

                    for (int j = from; j < ordered.Count; j++)
                    {
                        var candidate = ordered[j];
                        if (candidate.ExamDate.Date != last.ExamDate.Date)
                            break;                                   // sorted by date: no later match today

                        var gap = candidate.StartTime - last.EndTime;
                        if (gap < TimeSpan.Zero)
                            continue;                                // overlaps the previous slot
                        if (gap > MaxGapBetweenSlots)
                            break;                                   // sorted by start: gaps only grow

                        nextIndex = j;
                        break;
                    }

                    if (nextIndex < 0)
                        break;

                    chain.Add(ordered[nextIndex]);
                    from = nextIndex + 1;
                }

                if (chain.Count == length)
                    windows.Add(chain);
            }

            return windows;
        }

        /// <summary>course -> set of courses that share at least one student with it.</summary>
        private static Dictionary<string, HashSet<string>> BuildConflictMap(
            IList<CourseInfo> courses, IDictionary<string, List<string>> studentCourses)
        {
            var map = courses.ToDictionary(c => c.CourseID, _ => new HashSet<string>());

            foreach (var enrolled in studentCourses.Values)
            {
                var ids = enrolled.Distinct().Where(map.ContainsKey).ToList();
                for (int i = 0; i < ids.Count; i++)
                    for (int j = i + 1; j < ids.Count; j++)
                    {
                        map[ids[i]].Add(ids[j]);
                        map[ids[j]].Add(ids[i]);
                    }
            }
            return map;
        }

        private static bool HasStudentConflict(
            CourseInfo course, List<TimeSlotInfo> window,
            Dictionary<string, HashSet<string>> conflicts,
            Dictionary<string, ExamAssignment> assignedByCourse)
        {
            foreach (var otherId in conflicts[course.CourseID])
            {
                if (assignedByCourse.TryGetValue(otherId, out var other) && other.OverlapsWith(window))
                    return true;
            }
            return false;
        }

        /// <summary>
        /// Smallest single room that fits; otherwise the biggest free rooms until capacity is covered.
        /// Returns null when the free rooms together are not enough.
        /// </summary>
        private static List<RoomInfo>? PickRooms(List<RoomInfo> freeRooms, int needed)
        {
            var single = freeRooms.Where(r => r.Capacity >= needed)
                                  .OrderBy(r => r.Capacity)
                                  .FirstOrDefault();
            if (single != null)
                return new List<RoomInfo> { single };

            if (freeRooms.Sum(r => r.Capacity) < needed)
                return null;

            var chosen = new List<RoomInfo>();
            int total = 0;
            foreach (var room in freeRooms.OrderByDescending(r => r.Capacity))
            {
                chosen.Add(room);
                total += room.Capacity;
                if (total >= needed) break;
            }
            return chosen;
        }
    }
}

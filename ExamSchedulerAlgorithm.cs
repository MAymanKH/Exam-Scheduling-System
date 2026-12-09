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
    ///     (an exam may use several rooms in the same slot).
    ///  4. Each course gets at most one exam (one slot).
    /// </summary>
    public class ExamSchedulerAlgorithm
    {
        public ScheduleGenerationResult Generate(
            IList<CourseInfo> courses,
            IList<RoomInfo> rooms,
            IList<TimeSlotInfo> slots,
            IDictionary<string, List<string>> studentCourses)
        {
            var result = new ScheduleGenerationResult();

            var conflicts = BuildConflictMap(courses, studentCourses);
            var orderedSlots = slots.OrderBy(s => s.ExamDate).ThenBy(s => s.StartTime).ToList();

            // Hardest courses first: most conflicts, then biggest.
            var orderedCourses = courses
                .OrderByDescending(c => conflicts[c.CourseID].Count)
                .ThenByDescending(c => c.EnrolledCount)
                .ThenBy(c => c.CourseID)
                .ToList();

            var assignedByCourse = new Dictionary<string, ExamAssignment>();

            foreach (var course in orderedCourses)
            {
                int needed = Math.Max(course.EnrolledCount, 1);
                ExamAssignment? placed = null;
                bool foundConflictFreeSlot = false;

                foreach (var slot in orderedSlots)
                {
                    if (HasStudentConflict(course, slot, conflicts, assignedByCourse))
                        continue;

                    foundConflictFreeSlot = true;

                    var busyRoomIds = new HashSet<int>(
                        result.Assignments
                              .Where(a => a.Slot.OverlapsWith(slot))
                              .SelectMany(a => a.Rooms.Select(r => r.RoomID)));

                    var freeRooms = rooms.Where(r => !busyRoomIds.Contains(r.RoomID)).ToList();
                    var chosen = PickRooms(freeRooms, needed);
                    if (chosen == null)
                        continue;

                    placed = new ExamAssignment { Course = course, Slot = slot, Rooms = chosen };
                    break;
                }

                if (placed != null)
                {
                    result.Assignments.Add(placed);
                    assignedByCourse[course.CourseID] = placed;
                }
                else
                {
                    result.Unscheduled.Add(new UnscheduledCourse
                    {
                        Course = course,
                        Reason = foundConflictFreeSlot
                            ? $"No free rooms with enough capacity ({needed} seats needed) in any conflict-free time slot."
                            : "Every time slot overlaps with an exam of a course that shares students with it."
                    });
                }
            }

            result.Assignments.Sort((a, b) =>
            {
                int d = a.Slot.ExamDate.CompareTo(b.Slot.ExamDate);
                if (d != 0) return d;
                d = a.Slot.StartTime.CompareTo(b.Slot.StartTime);
                return d != 0 ? d : string.CompareOrdinal(a.Course.CourseID, b.Course.CourseID);
            });

            return result;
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
            CourseInfo course, TimeSlotInfo slot,
            Dictionary<string, HashSet<string>> conflicts,
            Dictionary<string, ExamAssignment> assignedByCourse)
        {
            foreach (var otherId in conflicts[course.CourseID])
            {
                if (assignedByCourse.TryGetValue(otherId, out var other)
                    && other.Slot.OverlapsWith(slot))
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

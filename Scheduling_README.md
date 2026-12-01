# Scheduling module

Code: `ExamSchedulingSystem/Scheduling/` — SQL: `Database/Scheduling.sql` (optional sample schedule; `Setup.sql` already creates the tables).

| File | Job |
|---|---|
| `SchedulingModels.cs` | Plain data classes (courses, rooms, slots, exams) |
| `ExamSchedulerAlgorithm.cs` | Greedy algorithm, no SQL inside |
| `SchedulingRepository.cs` | `SqlDataReader` reads, transactional save, `DataTable` reads |
| `SchedulingService.cs` | What `TimetableForm` calls |

## Flow (Timetable page)
- **Page opens:** shows the most recent saved schedule, if there is one.
- **Generate:** `Generate()` -> `Save(result)` -> `GetScheduleDetails(scheduleId)` -> grid.
  - No enrollments, or no courses/rooms/time slots: message, nothing is saved.
  - Nothing could be scheduled: message with each course and its reason, nothing is saved.
  - Some courses left out: the schedule is saved and the message lists them.

## Rules enforced
- No student has two exams in overlapping slots (derived from Enrollments).
- No room is used twice in overlapping slots.
- Room capacity covers the enrolled students (an exam may use several rooms).
- One exam per course per schedule.
- An exam can need several back-to-back slots (`CourseInfo.SlotsNeeded`): same day, next slot starts exactly when the previous ends (`MaxGapBetweenSlots` allows a gap), same rooms for all of them.
- Schedule + exams + allocations are saved in one transaction (Commit / Rollback).

## Known limits
- The database has no column for "slots needed", so every course gets 1 slot unless `Generate(slotsNeededByCourse)` is given a `CourseID -> slots` dictionary.
- Greedy algorithm: it may leave courses unscheduled even if a perfect solution exists.

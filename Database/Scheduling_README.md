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

## Timetable page: progress, cancel, synchronization
- **Progress bar + Cancel:** `SchedulingService.Generate/Save` report `GenerationProgress` (0-100 %, message); the form shows it in a bar and a status text. Cancellation stops generation or rolls back an in-progress save if observed before commit.
- **One Generate at a time:** a static `SemaphoreSlim(1,1)` gate in `TimetableForm`; a second click is ignored, and the button is disabled while running.
- **Thread safety:** the work runs in `Task.Run`; progress goes through `Progress<T>` created on the UI thread, and every UI update goes through `OnUiThread` (checks `InvokeRequired`).
- **Saved timetable:** the page loads the latest saved schedule when it opens, and again after each Generate.
- **Demo:** the sample data is tiny, so Generate finishes in milliseconds. Set `DemoDelayMs` in `TimetableForm.cs` (e.g. 150) to see the bar and test Cancel; keep it 0 otherwise.

## One ScheduleID for the grid, the chart and the Conflicts page
- `ScheduleContext.CurrentScheduleId` holds the schedule shown in the Timetable grid (set by `TimetableForm.ApplySchedule` after Generate and when the page opens).
- The **Busiest exam days** chart (`GetExamsPerDay`) and the **Conflicts** page (`GetConflicts`, using `ScheduleConflictFinder`) read that same ID from the database. If nothing has been shown yet, they use the latest saved schedule.
- The Conflicts page is created once and then only hidden/shown, so it reloads every time it becomes visible.
- A schedule made by the algorithm has no student conflicts by design, so the Conflicts page normally shows 0 rows.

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

## Remote timetable

The TCP server uses `SchedulingService.GetLatestScheduleId()` and `GetScheduleDetails()` to read the latest saved schedule. It combines consecutive slots per exam and room, matching the timetable grid. Remote clients cannot modify schedules. See [TCP setup](../README.md#tcp-networking).

# Exam Scheduling System

**CS312 | Modern Development Tools | Group 10**

## Project description

A C# Windows Forms desktop application for generating university exam timetables from student enrollments, courses, rooms and available time slots stored in SQL Server.

## Problem definition

Manual exam scheduling requires checking many student registrations, room capacities and overlapping time slots. This can result in conflicting exams, double-booked rooms and insufficient seating.

## Project objectives

- Automate timetable generation while avoiding overlapping student exams and room bookings.
- Allocate sufficient room capacity for enrolled students.
- Identify courses that cannot be scheduled and report the reasons.
- Store generated schedules in the database and provide statistics and conflict reports.
- Keep the interface responsive during database operations and timetable generation.

## Target users and main actors

- Exam scheduling administrators: primary operators who generate and review timetables.
- University management: intended beneficiaries who review schedules and statistics.
- Students: intended beneficiaries of conflict-free exam timetables.

The current application is an administrative desktop tool, not a separate student portal or role-based authentication system.

## Main functional requirements and modules

| Module | Implemented functionality |
| --- | --- |
| Dashboard | Database totals, timetable preview and conflict count. |
| Courses | Read course records, search by code or name and filter by subject. |
| Students | Load students and enrollments, search by ID or name and display enrollment statistics. |
| Resources | Browse rooms and time slots; filter by search text, capacity or exam date. |
| Timetable | Generate, save and reload schedules; show progress, support cancellation and report unscheduled courses. |
| Conflicts and charts | Inspect conflicts and busiest exam days for the selected saved schedule. |

Course and resource records are browsed through read-only grids; sample input data is supplied by SQL scripts rather than full CRUD screens.

## Technical architecture and technologies

- C#, .NET 8, Windows Forms and Visual Studio 2022.
- SQL Server and ADO.NET (`Microsoft.Data.SqlClient`), with a shared connection factory in `Database.cs`.
- `DataTable`, `DataView` and `DataGridView` for database-backed views, search and filtering.
- Windows Forms event handlers, responsive layouts and custom GDI+ charts (`SummaryChart.cs`).
- Separate forms, repositories, scheduling models, service and greedy scheduling algorithm in [ExamSchedulingSystem/Scheduling](ExamSchedulingSystem/Scheduling).
- Transactional saving of the schedule, exams and room allocations; commit on success and rollback on failure or cancellation before commit.
- Exception handling for database and generation operations, with status messages and control-state restoration.

The greedy algorithm checks student and room overlap and room capacity. It can leave courses unscheduled even when another arrangement might exist.

## Requirements

- Windows, Visual Studio 2022 with the **.NET desktop development** workload, and the .NET 8 SDK.
- A running SQL Server instance and a tool for executing SQL scripts, such as SQL Server Management Studio (SSMS).

## Set up the database

Connect to your SQL Server instance in SSMS using Windows Authentication. Run these scripts from the repository in order.

1. [Database/Setup.sql](Database/Setup.sql) creates `ExamSchedulingSystemDB` and its tables.
2. [Database/Courses.sql](Database/Courses.sql) adds sample courses.
3. [Database/Resources.sql](Database/Resources.sql) adds sample rooms and exam time slots.
4. [Database/Students.sql](Database/Students.sql) adds sample students and enrollments.

The app defaults to the `localhost` SQL Server instance using Windows Authentication. If you use SQL Server Express with the `SQLEXPRESS` instance name, run the following in PowerShell from the repository root. Close any existing Visual Studio window for the solution first so the new process inherits the environment variable.

```powershell
$env:EXAM_SCHEDULING_CONNECTION_STRING = 'Server=localhost\SQLEXPRESS;Database=ExamSchedulingSystemDB;Integrated Security=True;Encrypt=True;TrustServerCertificate=True;Connect Timeout=5'
Start-Process .\ExamSchedulingSystem.sln
```

For another instance, set `Server` to its address or instance name. See the [database setup notes](Database/README.md) for more details.

## Build and run

1. Open [ExamSchedulingSystem.sln](ExamSchedulingSystem.sln) in Visual Studio and let NuGet restore the project dependencies.
2. Select **Build → Build Solution**, then press **F5** to run `ExamSchedulingSystem`.
3. Click the sign-in button to open the dashboard. The current sign-in screen is for demonstration and does not validate credentials.
4. Open **Timetable** and click **Generate**. The grid displays the saved schedule, and the app reports any unscheduled courses. Use **View Conflicts** to check the timetable.

## Multithreading and asynchronous programming

- **Background generation.** The Timetable form uses `Task.Run` to generate the timetable, save it, and load the resulting view while the UI thread remains available.
- **Progress and UI updates.** `Progress<GenerationProgress>` reports actual processing stages to the progress bar and status label. The form uses `InvokeRequired` and `BeginInvoke` when dispatching updates from another thread.
- **Cancellation and synchronization.** The **Cancel** button requests cooperative cancellation. If cancellation is observed before the database transaction commits, the save rolls back. A `SemaphoreSlim` allows one generation at a time, and the form restores its controls when the operation ends.
- **Asynchronous database reads.** The Dashboard, Courses, Resources, and Students pages use asynchronous SQL reads. The Resources page cancels the previous load when a new one starts.

See the [scheduling module notes](Database/Scheduling_README.md) for the algorithm, transaction, and progress details.

## TCP networking

The TCP client/server module is pending. This version has no TCP server to start, client to connect, or application TCP address and port to configure. The database connection above is used for SQL Server.

# Exam Scheduling System

CS312 course project for generating university exam timetables. The C# Windows Forms app reads courses, student enrollments, rooms, and time slots from SQL Server. It checks for student and room conflicts, saves the generated timetable, and reports any courses it could not schedule.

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

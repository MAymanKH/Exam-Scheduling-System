# Exam Scheduling System

**CS312 | Modern Development Tools | Group 10**

## Description and problem definition

A Windows Forms application that automates university exam scheduling using courses, student enrollments, rooms and time slots stored in SQL Server. It reduces the manual effort needed to avoid overlapping exams, room conflicts and insufficient seating.

## Objectives and target users

- Generate, validate, save and retrieve exam timetables.
- Report conflicts, unscheduled courses and scheduling statistics.
- Allow remote timetable viewing while keeping the interface responsive.

Exam administrators generate and review schedules, university management reviews statistics, and students can view timetables remotely.

## Main functional requirements and modules

| Module | Features |
| --- | --- |
| Dashboard | Statistics and timetable preview |
| Courses | Course browsing, search and subject filtering |
| Students | Student and enrollment lookup, search and charts |
| Resources | Room and time slot browsing, capacity and date filtering |
| Timetable | Automatic generation, validation, transactional saving and loading |
| Conflicts | Conflict detection and schedule reports |
| Remote timetable | TCP server and read-only client viewer |

## Technologies and architecture

C#, .NET 8, Windows Forms, Visual Studio 2022, SQL Server, ADO.NET, GDI+, DataGridView, TCP and JSON.

Forms handle GUI events; repositories handle SQL queries; the scheduling service and algorithm handle timetable generation. Schedule writes use database transactions with commit and rollback. Input checks and exception handling cover scheduling, database and connection errors.

## Database setup

Start SQL Server and connect using SSMS with Windows Authentication. Execute these scripts in order:

1. [Setup.sql](Database/Setup.sql)
2. [Courses.sql](Database/Courses.sql)
3. [Resources.sql](Database/Resources.sql)
4. [Students.sql](Database/Students.sql)

The default connection uses `localhost` and the `ExamSchedulingSystemDB` database. For SQL Server Express or another instance, close Visual Studio and run the following from the repository root in PowerShell, adjusting the server name as needed:

```powershell
$env:EXAM_SCHEDULING_CONNECTION_STRING = 'Server=localhost\SQLEXPRESS;Database=ExamSchedulingSystemDB;Integrated Security=True;Encrypt=True;TrustServerCertificate=True;Connect Timeout=5'
Start-Process .\ExamSchedulingSystem.sln
```

## Build and run

1. Install Visual Studio 2022 with the .NET desktop development workload and .NET 8 SDK on Windows.
2. Open [ExamSchedulingSystem.sln](ExamSchedulingSystem.sln), restore NuGet packages and build the solution.
3. Press F5, click **Log in** (demonstration login), then open **Timetable** and click **Generate**.

## Multithreading and asynchronous programming

- `Task.Run` executes scheduling and database saves off the UI thread.
- `Progress<T>` and `BeginInvoke` support thread-safe progress updates.
- `CancellationToken` supports cancellation; `SemaphoreSlim` prevents concurrent generation.
- Asynchronous SQL reads and TCP operations keep the UI responsive.

## TCP networking

The server uses `TcpListener` and the client uses `TcpClient` to retrieve the latest saved timetable. Requests and length-prefixed JSON responses are exchanged asynchronously, with up to eight concurrent clients and connection error handling.

### Server startup

1. Generate a timetable and open **Remote timetable** in the sidebar.
2. Set the bind IP to `127.0.0.1` for local testing, or the host's LAN IP (use `ipconfig`) for remote access.
3. Set the port to `5000`, click **Start server** and keep the application open.

Allow inbound TCP port 5000 on the host's private-network firewall if necessary.

### Client connection

1. Launch another application instance or run it on a second Windows computer with the .NET 8 Desktop Runtime. SQL Server is not required on the client.
2. Select **View remote timetable** on the login screen.
3. Enter the server IP and matching port, then click **Fetch timetable**.

Use `127.0.0.1:5000` for local testing. Use synthetic data on trusted private networks only; the demo TCP protocol is unencrypted and unauthenticated.

## Additional documentation

- [Database setup](Database/README.md)
- [Scheduling module](Database/Scheduling_README.md)

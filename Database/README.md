# SQL Server setup

1. Connect to your local SQL Server instance in SQL Server Management Studio and run `Setup.sql`. It creates `ExamSchedulingSystemDB` and the eight agreed tables. You can rerun it without clearing existing rows.
2. Run `Courses.sql`, `Resources.sql`, then `Students.sql` to add sample courses, rooms, exam slots, students, and enrollments.
3. Start the WinForms project. It defaults to the local default instance (`localhost`) with Windows Authentication. For a named instance or another server, set `EXAM_SCHEDULING_CONNECTION_STRING` before starting the app or Visual Studio. For example, for local SQL Server Express in PowerShell:

   ```powershell
   $env:EXAM_SCHEDULING_CONNECTION_STRING = 'Server=localhost\SQLEXPRESS;Database=ExamSchedulingSystemDB;Integrated Security=True;Encrypt=True;TrustServerCertificate=True;Connect Timeout=5'
   dotnet run --project ExamSchedulingSystem
   ```

   Use a trusted SQL Server certificate for a shared server and keep credentials out of the repository.

Module code can use `using var connection = Database.CreateConnection();`, then open the connection with `Open()` or `OpenAsync()`. Each module owns its seed data and queries.

The dashboard reads totals and enrollments from the database and uses the most recently created schedule for the timetable preview and conflict count. It counts each overlapping exam pair once per enrolled student, even when an exam uses multiple rooms. Click **Dashboard** to refresh after data changes.

Only the TCP host requires SQL Server. The remote timetable viewer retrieves saved schedules over TCP without direct database access. See the [networking instructions](../README.md#tcp-networking).

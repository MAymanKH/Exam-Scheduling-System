# Scheduling module

Owner: Scheduling. Tables: `Schedules`, `Exams`, `ExamAllocations`.

## Structure
```
Scheduling/
├─ Database/Scheduling_Schema.sql        tables + sample schedule
├─ Models/SchedulingModels.cs            plain data classes
├─ Algorithm/ExamSchedulerAlgorithm.cs   greedy algorithm (no SQL inside)
├─ Data/SchedulingRepository.cs          SqlDataReader, transaction, DataTable
└─ Services/SchedulingService.cs         what the form calls
```

## Setup
1. Run the teammates' scripts first (Students, Courses, Enrollments, Rooms, TimeSlots).
2. Run `Database/Scheduling_Schema.sql`.
3. `dotnet add package Microsoft.Data.SqlClient` (if not already added).
4. Copy the folders into the project. If your root namespace is not `ExamSchedulingSystem`, replace it.
   The code uses implicit usings (.NET 6+) and nullable annotations.

## Using it from the form
The repository takes a connection factory so it works with whatever the shared
connection class looks like. Adjust the lambda to the real class/method name:

```csharp
private readonly SchedulingService _scheduling =
    new SchedulingService(new SchedulingRepository(() => DbConnection.GetConnection()));

private void btnGenerate_Click(object sender, EventArgs e)
{
    try
    {
        var result = _scheduling.Generate();
        if (result.Assignments.Count == 0)
        {
            MessageBox.Show("No exam could be scheduled.");
            return;
        }

        int scheduleId = _scheduling.Save(result);              // transaction inside
        dgvSchedule.DataSource = _scheduling.GetScheduleDetails(scheduleId);

        if (!result.IsComplete)
        {
            var msg = string.Join(Environment.NewLine,
                result.Unscheduled.Select(u => $"{u.Course.CourseID}: {u.Reason}"));
            MessageBox.Show("Some courses could not be scheduled:" + Environment.NewLine + msg);
        }
    }
    catch (Microsoft.Data.SqlClient.SqlException ex)
    {
        MessageBox.Show("Database error: " + ex.Message);
    }
    catch (InvalidOperationException ex)
    {
        MessageBox.Show(ex.Message);
    }
}
```

## Rules enforced by the algorithm
- No student has two exams in overlapping slots (derived from Enrollments).
- No room is used twice in overlapping slots.
- Room capacity covers the enrolled students (an exam may use several rooms).
- One exam per course per schedule.
- Schedule + exams + allocations are saved in one transaction (Commit / Rollback).

## Known limits
- Greedy algorithm: it may leave some courses unscheduled even when a perfect solution exists. Unscheduled courses are reported with a reason.
- Not tested against a real database yet — run the SQL script and click Generate with the real teammates' data before merging.

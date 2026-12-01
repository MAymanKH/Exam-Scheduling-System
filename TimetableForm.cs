using System.Data;
using System.Drawing;
using System.Windows.Forms;
using ExamSchedulingSystem.Scheduling.Data;
using ExamSchedulingSystem.Scheduling.Models;
using ExamSchedulingSystem.Scheduling.Services;
using Microsoft.Data.SqlClient;

namespace ExamSchedulingSystem
{
    // The design (colors, positions, controls) is in TimetableForm.Designer.cs.
    // Open this form in the Visual Studio Designer to edit it with the mouse.
    // This file is only for the CODE.
    public partial class TimetableForm : Form
    {
        internal event EventHandler? ViewConflictsRequested;

        public TimetableForm()
        {
            InitializeComponent();
            AppStyle.Apply(this);
            lblTitle.Font = AppStyle.Heading;
            Padding = new Padding(ResponsiveLayout.Pixels(this, ResponsiveLayout.PageTitleLeft), Padding.Top, Padding.Right, Padding.Bottom);
            lblTitle.Location = new Point(0, ResponsiveLayout.Pixels(this, ResponsiveLayout.PageTitleTop) - Padding.Top);
            // Show the most recent saved schedule (if any) when the page opens.
            Load += async (_, _) => await ShowLatestScheduleAsync();
            MinimumSize = new Size(400, 500);
            var chart = SummaryChart.Days();
            chart.Dock = DockStyle.Top;
            Controls.Add(chart);
            Controls.SetChildIndex(chart, 2);
            void SizeChart() => chart.Height = Math.Clamp(ClientSize.Height / 4, 116, 186);
            Resize += (_, _) => SizeChart();
            SizeChart();
            void ArrangeHeader()
            {
                int gap = ResponsiveLayout.Pixels(this, 12);
                bool narrow = pnlHeader.Width < ResponsiveLayout.Pixels(this, 600);
                int actionTop = narrow ? lblTitle.Bottom + gap : gap;
                pnlHeader.Height = actionTop + btnGenerate.Height + gap;
                int width = Math.Min(ResponsiveLayout.Pixels(this, 170), (pnlHeader.Width - gap) / 2);
                btnGenerate.SetBounds(pnlHeader.Width - width, actionTop, width, btnGenerate.Height);
                btnViewConflicts.SetBounds(btnGenerate.Left - gap - width, actionTop, width, btnViewConflicts.Height);
            }
            pnlHeader.Resize += (_, _) => ArrangeHeader();
            ArrangeHeader();
            // These 3 lines are here (not in the Designer) so the Designer
            // still shows a normal form that you can edit.
            // At runtime they make the form sit INSIDE frmMain's panel.
            TopLevel = false;
            FormBorderStyle = FormBorderStyle.None;
            Dock = DockStyle.Fill;
        }

        // Click on "Generate": read data from SQL Server, run the algorithm,
        // save the result (transaction) and show the saved timetable in the grid.
        private async void btnGenerate_Click(object sender, System.EventArgs e)
        {
            btnGenerate.Enabled = false;
            UseWaitCursor = true;
            try
            {
                var service = CreateService();

                // 1) Generate (reads courses, rooms, time slots and enrollments from the database).
                var result = await Task.Run(() => service.Generate());

                // 2) Nothing could be scheduled -> show the reasons and do NOT save an empty schedule.
                if (result.Assignments.Count == 0)
                {
                    ShowUnscheduled(result, "No exam could be scheduled. No schedule was saved.");
                    return;
                }

                // 3) Save, then load the saved rows of the new schedule and show them.
                int scheduleId = await Task.Run(() => service.Save(result));
                var details = await Task.Run(() => service.GetScheduleDetails(scheduleId));
                ShowTimetable(details);

                // 4) Some courses were left out -> tell the user why.
                if (result.Unscheduled.Count > 0)
                    ShowUnscheduled(result, "Schedule saved, but some courses could not be scheduled.");
            }
            catch (SqlException ex)
            {
                MessageBox.Show(this, "Database error: " + ex.Message, "Generate",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (InvalidOperationException ex)
            {
                MessageBox.Show(this, ex.Message, "Generate",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            finally
            {
                UseWaitCursor = false;
                btnGenerate.Enabled = true;
            }
        }

        private static SchedulingService CreateService()
            => new SchedulingService(new SchedulingRepository(Database.CreateConnection));

        private async Task ShowLatestScheduleAsync()
        {
            try
            {
                var service = CreateService();
                var details = await Task.Run(() =>
                {
                    int? scheduleId = service.GetLatestScheduleId();
                    return scheduleId == null ? null : service.GetScheduleDetails(scheduleId.Value);
                });

                if (details != null && !IsDisposed)
                    ShowTimetable(details);
            }
            catch (SqlException)
            {
                // Database unavailable: leave the grid empty (the Dashboard page already reports this).
            }
        }

        // One grid row per exam and room. An exam that uses several back-to-back slots
        // is shown as a single row from the start of its first slot to the end of its last.
        private void ShowTimetable(DataTable details)
        {
            dgvTimetable.Rows.Clear();

            var exams = details.Rows.Cast<DataRow>()
                .GroupBy(row => (ExamId: (int)row["ExamID"], Room: (string)row["RoomName"]));

            foreach (var exam in exams)
            {
                var first = exam.First();
                var start = exam.Min(row => (TimeSpan)row["StartTime"]);
                var end = exam.Max(row => (TimeSpan)row["EndTime"]);

                dgvTimetable.Rows.Add(
                    first["CourseName"],
                    ((DateTime)first["ExamDate"]).ToString("dd MMM yyyy"),
                    start.ToString(@"hh\:mm"),
                    end.ToString(@"hh\:mm"),
                    first["RoomName"],
                    first["Students"]);
            }
        }

        private void ShowUnscheduled(ScheduleGenerationResult result, string title)
        {
            var lines = result.Unscheduled.Select(u => $"{u.Course.CourseName}: {u.Reason}");
            MessageBox.Show(this, title + Environment.NewLine + Environment.NewLine
                    + string.Join(Environment.NewLine, lines),
                "Generate", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

    }
}

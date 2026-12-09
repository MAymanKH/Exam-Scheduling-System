using System.Data;
using ExamSchedulingSystem.Scheduling.Data;
using ExamSchedulingSystem.Scheduling.Models;
using ExamSchedulingSystem.Scheduling.Services;
using Microsoft.Data.SqlClient;

namespace ExamSchedulingSystem
{
    public sealed class ConflictsForm : Form
    {
        // Pages are created once and then only hidden/shown, so the data is reloaded every time the page is shown.
        private int _refreshVersion;

        public ConflictsForm()
        {
            Text = "Conflicts";
            Name = "ConflictsForm";
            BackColor = Color.FromArgb(17, 24, 39);
            ForeColor = Color.White;
            AutoScaleMode = AutoScaleMode.Dpi;
            ClientSize = new Size(1000, 640);
            Padding = new Padding(24);
            var title = new Label { Text = "Conflict report", AutoSize = true, Margin = new Padding(0, 0, 0, 12) };
            var byCourse = new SummaryChart("Affected students by course", Array.Empty<(string Label, int Value)>())
                { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 8, 0) };
            var byDay = new SummaryChart("Conflicting exam pairs by day", Array.Empty<(string Label, int Value)>())
                { Dock = DockStyle.Fill, Margin = new Padding(8, 0, 0, 0) };
            var charts = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Margin = new Padding(0, 0, 0, 12) };
            charts.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            charts.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            charts.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            charts.Controls.Add(byCourse, 0, 0);
            charts.Controls.Add(byDay, 1, 0);
            var table = new DataTable();
            foreach (string column in new[] { "Student ID", "Student name", "Date", "Course 1", "Time 1", "Resource 1", "Course 2", "Time 2", "Resource 2" })
                table.Columns.Add(column);
            var grid = new DataGridView
            {
                Name = "dgvConflicts", Dock = DockStyle.Fill, ReadOnly = true,
                AllowUserToAddRows = false, AllowUserToDeleteRows = false,
                RowHeadersVisible = false, SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.AllCells,
                DataSource = table, Margin = Padding.Empty
            };
            var card = new Panel
            {
                Name = "pnlGridCard", Dock = DockStyle.Fill, Padding = new Padding(16),
                BackColor = Color.FromArgb(30, 41, 59), Margin = Padding.Empty
            };
            card.Controls.Add(grid);
            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3 };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 198));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            layout.Controls.Add(title, 0, 0);
            layout.Controls.Add(charts, 0, 1);
            layout.Controls.Add(card, 0, 2);
            Controls.Add(layout);
            AppStyle.Apply(this);
            title.Font = AppStyle.Heading;
            void ArrangeCharts()
            {
                bool narrow = charts.Width < ResponsiveLayout.Pixels(this, 700);
                charts.SetCellPosition(byDay, narrow ? new TableLayoutPanelCellPosition(0, 1) : new TableLayoutPanelCellPosition(1, 0));
                charts.ColumnCount = narrow ? 1 : 2;
                charts.RowCount = narrow ? 2 : 1;
                charts.ColumnStyles[0].Width = narrow ? 100 : 50;
                charts.RowStyles.Clear();
                charts.RowStyles.Add(new RowStyle(SizeType.Percent, narrow ? 50 : 100));
                if (narrow) charts.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
                byCourse.Margin = narrow ? new Padding(0, 0, 0, 6) : new Padding(0, 0, 8, 0);
                byDay.Margin = narrow ? new Padding(0, 6, 0, 0) : new Padding(8, 0, 0, 0);
                layout.RowStyles[1].Height = ResponsiveLayout.Pixels(this, narrow ? 272 : 198);
            }
            charts.SizeChanged += (_, _) => ArrangeCharts();
            ArrangeCharts();

            // Show the conflicts of the SAME schedule the Timetable page shows in its grid.
            void Apply(int? scheduleId, List<StudentConflict> conflicts)
            {
                title.Text = scheduleId == null
                    ? "Conflict report · no saved schedule"
                    : $"Conflict report · Schedule #{scheduleId}";

                byCourse.SetValues(conflicts
                    .SelectMany(c => new[] { (Course: c.First.CourseName, c.StudentId), (Course: c.Second.CourseName, c.StudentId) })
                    .GroupBy(c => c.Course).Select(g => (g.Key, g.Select(c => c.StudentId).Distinct().Count()))
                    .OrderByDescending(c => c.Item2).ThenBy(c => c.Key));
                byDay.SetValues(conflicts
                    .GroupBy(c => c.Date.Date).OrderBy(g => g.Key)
                    .Select(g => (g.Key.ToString("dd MMM"), g.Count())));

                table.BeginLoadData();
                table.Rows.Clear();
                foreach (var c in conflicts)
                    table.Rows.Add(c.StudentId, c.StudentName, c.Date.ToString("dd MMM yyyy"),
                        c.First.CourseName, $"{c.First.FirstSlot.Start:hh\\:mm} – {c.First.LastSlot.End:hh\\:mm}", string.Join(", ", c.First.Rooms),
                        c.Second.CourseName, $"{c.Second.FirstSlot.Start:hh\\:mm} – {c.Second.LastSlot.End:hh\\:mm}", string.Join(", ", c.Second.Rooms));
                table.EndLoadData();
            }

            async Task RefreshAsync()
            {
                int version = ++_refreshVersion;   // ignore the result if the page was refreshed again meanwhile
                try
                {
                    var service = new SchedulingService(new SchedulingRepository(Database.CreateConnection));
                    var data = await Task.Run(() =>
                    {
                        int? scheduleId = ScheduleContext.CurrentScheduleId ?? service.GetLatestScheduleId();
                        var conflicts = scheduleId == null ? new List<StudentConflict>() : service.GetConflicts(scheduleId.Value);
                        return (ScheduleId: scheduleId, Conflicts: conflicts);
                    });

                    if (version == _refreshVersion && !IsDisposed)
                        Apply(data.ScheduleId, data.Conflicts);
                }
                catch (SqlException)
                {
                    if (version == _refreshVersion && !IsDisposed)
                        title.Text = "Conflict report · database unavailable";
                }
                catch (Exception ex)
                {
                    if (version == _refreshVersion && !IsDisposed)
                        title.Text = "Conflict report · error: " + ex.Message;
                }
            }

            VisibleChanged += async (_, _) =>
            {
                if (Visible) await RefreshAsync();
            };
        }
    }
}

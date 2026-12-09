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

        // Only one Generate may run at a time in the whole application (also protects the database
        // from two schedules being saved at once).
        private static readonly SemaphoreSlim GenerateGate = new(1, 1);

        // Set e.g. to 150 to see the progress bar and test "Cancel" with the small sample data.
        private const int DemoDelayMs = 0;

        private CancellationTokenSource? _generateCts;
        private SummaryChart? _daysChart;
        private readonly Panel pnlProgress = new();
        private readonly ProgressBar pbGenerate = new();
        private readonly Label lblProgress = new();
        private readonly Button btnCancel = new();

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
            // Filled from the database for the schedule shown in the grid (see ApplySchedule).
            var chart = _daysChart = new SummaryChart("Busiest exam days", Array.Empty<(string Label, int Value)>());
            chart.Dock = DockStyle.Top;
            Controls.Add(chart);
            Controls.SetChildIndex(chart, 2);
            void SizeChart() => chart.Height = Math.Clamp(ClientSize.Height / 4, 116, 186);
            Resize += (_, _) => SizeChart();
            SizeChart();
            InitProgressUi();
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
            // If the page is closed while a Generate is running, stop it.
            Disposed += (_, _) => _generateCts?.Cancel();
        }

        // Progress bar + status text + Cancel button (created in code, shown only while Generate runs).
        private void InitProgressUi()
        {
            pnlProgress.Dock = DockStyle.Top;
            pnlProgress.Height = ResponsiveLayout.Pixels(this, 44);
            pnlProgress.Padding = new Padding(0, ResponsiveLayout.Pixels(this, 6), 0, ResponsiveLayout.Pixels(this, 6));
            pnlProgress.Visible = false;

            pbGenerate.Dock = DockStyle.Fill;
            pbGenerate.Minimum = 0;
            pbGenerate.Maximum = 100;

            lblProgress.Dock = DockStyle.Left;
            lblProgress.Width = ResponsiveLayout.Pixels(this, 300);
            lblProgress.TextAlign = ContentAlignment.MiddleLeft;
            lblProgress.ForeColor = Color.White;
            lblProgress.Font = AppStyle.Body;
            lblProgress.Padding = new Padding(0, 0, ResponsiveLayout.Pixels(this, 12), 0);

            btnCancel.Name = "btnCancel";
            btnCancel.Text = "Cancel";
            btnCancel.Dock = DockStyle.Right;
            btnCancel.Width = ResponsiveLayout.Pixels(this, 110);
            btnCancel.BackColor = Color.FromArgb(220, 38, 38);
            btnCancel.ForeColor = Color.White;
            btnCancel.Font = AppStyle.Action;
            btnCancel.FlatStyle = FlatStyle.Flat;
            btnCancel.FlatAppearance.BorderSize = 0;
            btnCancel.Cursor = Cursors.Hand;
            btnCancel.Click += btnCancel_Click;

            // Docking order: Fill first, then Left, then Right.
            pnlProgress.Controls.Add(pbGenerate);
            pnlProgress.Controls.Add(lblProgress);
            pnlProgress.Controls.Add(btnCancel);

            // Just under the header, above the chart.
            Controls.Add(pnlProgress);
            Controls.SetChildIndex(pnlProgress, 3);
        }

        // Click on "Generate": read data from SQL Server, run the algorithm (background thread),
        // save the result (transaction) and show the saved timetable in the grid.
        // The progress bar shows the steps and "Cancel" stops it (nothing is saved if cancelled).
        private async void btnGenerate_Click(object? sender, EventArgs e)
        {
            // Synchronization: if another Generate is already running, do nothing.
            if (!await GenerateGate.WaitAsync(0))
                return;

            var cts = new CancellationTokenSource();
            _generateCts = cts;
            var token = cts.Token;
            SetBusy(true);

            try
            {
                var service = CreateService();
                service.DemoDelayMs = DemoDelayMs;

                // Created here, on the UI thread: Report() calls from the background thread are
                // automatically marshalled back to the UI thread.
                var progress = new Progress<GenerationProgress>(ReportProgress);

                // 1) Generate (reads courses, rooms, time slots and enrollments from the database).
                var result = await Task.Run(() => service.Generate(null, progress, token), token);

                // 2) Nothing could be scheduled -> show the reasons and do NOT save an empty schedule.
                if (result.Assignments.Count == 0)
                {
                    ShowUnscheduled(result, "No exam could be scheduled. No schedule was saved.");
                    return;
                }

                // 3) Save, then load the saved rows of the new schedule and show them.
                int scheduleId = await Task.Run(() => service.Save(result, progress, token), token);
                var view = await Task.Run(() => LoadScheduleView(service, scheduleId));
                ApplySchedule(view);

                // 4) Some courses were left out -> tell the user why.
                if (result.Unscheduled.Count > 0)
                    ShowUnscheduled(result, "Schedule saved, but some courses could not be scheduled.");
            }
            catch (OperationCanceledException)
            {
                ShowMessage("Generation was cancelled. Nothing was saved.", MessageBoxIcon.Information);
            }
            catch (SqlException ex)
            {
                ShowMessage("Database error: " + ex.Message, MessageBoxIcon.Error);
            }
            catch (InvalidOperationException ex)
            {
                ShowMessage(ex.Message, MessageBoxIcon.Warning);
            }
            catch (Exception ex)
            {
                ShowMessage("Unexpected error: " + ex.Message, MessageBoxIcon.Error);
            }
            finally
            {
                _generateCts = null;
                cts.Dispose();
                SetBusy(false);
                GenerateGate.Release();
            }
        }

        private void btnCancel_Click(object? sender, EventArgs e)
        {
            btnCancel.Enabled = false;
            lblProgress.Text = "Cancelling...";
            _generateCts?.Cancel();
        }

        // ---- Thread-safe GUI helpers: every UI update goes through OnUiThread ----

        private void OnUiThread(Action action)
        {
            if (IsDisposed) return;
            if (InvokeRequired)
            {
                if (IsHandleCreated) BeginInvoke(action);
            }
            else
            {
                action();
            }
        }

        private void SetBusy(bool busy) => OnUiThread(() =>
        {
            btnGenerate.Enabled = !busy;
            btnCancel.Enabled = busy;
            pnlProgress.Visible = busy;
            if (busy)
            {
                pbGenerate.Value = 0;
                lblProgress.Text = "Starting...";
            }
        });

        private void ReportProgress(GenerationProgress p) => OnUiThread(() =>
        {
            if (_generateCts?.IsCancellationRequested == true) return;   // keep the "Cancelling..." text
            pbGenerate.Value = Math.Clamp(p.Percent, 0, 100);
            lblProgress.Text = p.Message;
        });

        private void ShowMessage(string text, MessageBoxIcon icon) => OnUiThread(() =>
            MessageBox.Show(this, text, "Generate", MessageBoxButtons.OK, icon));

        private static SchedulingService CreateService()
            => new SchedulingService(new SchedulingRepository(Database.CreateConnection));

        // Everything the page shows for one saved schedule, read from the database.
        private sealed record ScheduleView(int ScheduleId, DataTable Details, List<(DateTime Date, int Exams)> ExamsPerDay);

        private static ScheduleView LoadScheduleView(SchedulingService service, int scheduleId)
            => new(scheduleId, service.GetScheduleDetails(scheduleId), service.GetExamsPerDay(scheduleId));

        // The grid, the chart and the Conflicts page all use this same ScheduleID.
        private void ApplySchedule(ScheduleView view)
        {
            if (InvokeRequired)
            {
                OnUiThread(() => ApplySchedule(view));
                return;
            }

            ScheduleContext.CurrentScheduleId = view.ScheduleId;
            ShowTimetable(view.Details);
            _daysChart?.SetTitle($"Busiest exam days · Schedule #{view.ScheduleId}");
            _daysChart?.SetValues(view.ExamsPerDay
                .OrderByDescending(d => d.Exams).ThenBy(d => d.Date)
                .Take(5).Select(d => (d.Date.ToString("dd MMM"), d.Exams)));
        }

        private async Task ShowLatestScheduleAsync()
        {
            try
            {
                var service = CreateService();
                var view = await Task.Run(() =>
                {
                    int? scheduleId = service.GetLatestScheduleId();
                    return scheduleId == null ? null : LoadScheduleView(service, scheduleId.Value);
                });

                if (view != null && !IsDisposed)
                    ApplySchedule(view);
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
            if (InvokeRequired)
            {
                OnUiThread(() => ShowTimetable(details));
                return;
            }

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
            ShowMessage(title + Environment.NewLine + Environment.NewLine + string.Join(Environment.NewLine, lines),
                MessageBoxIcon.Information);
        }

    }
}

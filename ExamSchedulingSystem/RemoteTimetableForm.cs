using System.Net;
using System.Net.Sockets;
using System.Text.Json;
using ExamSchedulingSystem.Networking;

namespace ExamSchedulingSystem
{
    internal sealed class RemoteTimetableForm : Form
    {
        private readonly TextBox txtBind = new() { Text = "127.0.0.1", Width = 145 };
        private readonly NumericUpDown serverPort = new() { Minimum = 1, Maximum = 65535, Value = 5000, Width = 80 };
        private readonly Button btnStart = new() { Text = "Start server", Width = 125 };
        private readonly Button btnStop = new() { Text = "Stop server", Width = 125, Enabled = false };
        private readonly Label lblServer = new() { Text = "Server stopped.", AutoSize = true };
        private readonly TextBox txtHost = new() { Text = "127.0.0.1", Width = 145 };
        private readonly NumericUpDown clientPort = new() { Minimum = 1, Maximum = 65535, Value = 5000, Width = 80 };
        private readonly Button btnFetch = new() { Text = "Fetch timetable", Width = 155 };
        private readonly Label lblClient = new() { Text = "Enter the server IP and port.", AutoSize = true };
        private readonly DataGridView grid = new()
        {
            Dock = DockStyle.Fill, ReadOnly = true, AllowUserToAddRows = false,
            AllowUserToDeleteRows = false, RowHeadersVisible = false,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
        };
        private CancellationTokenSource? serverCancellation;
        private CancellationTokenSource? fetchCancellation;

        internal RemoteTimetableForm(bool allowHosting = false)
        {
            Text = "Remote timetable";
            BackColor = Color.FromArgb(17, 24, 39);
            ForeColor = Color.White;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(850, 600);
            MinimumSize = new Size(400, 400);

            var layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill, ColumnCount = 1, Padding = new Padding(24), AutoScroll = true
            };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            var title = new Label { Text = "Remote timetable", AutoSize = true };
            AddRow(layout, title);

            if (allowHosting)
            {
                AddRow(layout, new Label { Text = "Share the latest saved timetable (trusted network only)", AutoSize = true });
                AddRow(layout, MakeBar(new Label { Text = "Bind IP", AutoSize = true }, txtBind,
                    new Label { Text = "Port", AutoSize = true }, serverPort, btnStart, btnStop));
                AddRow(layout, lblServer);
                btnStart.Click += async (_, _) => await StartServerAsync();
                btnStop.Click += (_, _) =>
                {
                    btnStop.Enabled = false;
                    lblServer.Text = "Stopping server...";
                    serverCancellation?.Cancel();
                };
            }

            AddRow(layout, new Label { Text = "Connect to a timetable server", AutoSize = true });
            AddRow(layout, MakeBar(new Label { Text = "Server IP / host", AutoSize = true }, txtHost,
                new Label { Text = "Port", AutoSize = true }, clientPort, btnFetch));
            AddRow(layout, lblClient);
            foreach (string column in new[] { "Course", "Date", "Start", "End", "Room", "Students" })
                grid.Columns.Add(column, column);

            int gridRow = layout.RowCount++;
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            layout.Controls.Add(grid, 0, gridRow);
            Controls.Add(layout);
            AppStyle.Apply(this);
            title.Font = AppStyle.Heading;

            btnFetch.Click += async (_, _) => await FetchAsync();
            Disposed += (_, _) =>
            {
                serverCancellation?.Cancel();
                fetchCancellation?.Cancel();
            };
        }

        private static void AddRow(TableLayoutPanel layout, Control control)
        {
            int row = layout.RowCount++;
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            control.Dock = DockStyle.Fill;
            layout.Controls.Add(control, 0, row);
        }

        private static FlowLayoutPanel MakeBar(params Control[] controls)
        {
            var bar = new FlowLayoutPanel { AutoSize = true, WrapContents = true };
            bar.Controls.AddRange(controls);
            return bar;
        }

        private async Task StartServerAsync()
        {
            if (serverCancellation != null) return;
            if (!IPAddress.TryParse(txtBind.Text.Trim(), out var address))
            {
                lblServer.Text = "Enter a valid local IP address.";
                return;
            }

            var cancellation = new CancellationTokenSource();
            serverCancellation = cancellation;
            btnStart.Enabled = txtBind.Enabled = serverPort.Enabled = false;
            btnStop.Enabled = true;
            try
            {
                int port = (int)serverPort.Value;
                Task running = ScheduleServer.RunAsync(address, port, cancellation.Token);
                lblServer.Text = $"Listening on {address}:{port}";
                await running;
                if (!IsDisposed) lblServer.Text = "Server stopped.";
            }
            catch (SocketException ex)
            {
                if (!IsDisposed) lblServer.Text = "Could not run server: " + ex.Message;
            }
            catch (Exception ex)
            {
                if (!IsDisposed) lblServer.Text = "Server error: " + ex.Message;
            }
            finally
            {
                serverCancellation = null;
                cancellation.Dispose();
                if (!IsDisposed)
                {
                    btnStart.Enabled = txtBind.Enabled = serverPort.Enabled = true;
                    btnStop.Enabled = false;
                }
            }
        }

        private async Task FetchAsync()
        {
            string host = txtHost.Text.Trim();
            if (host.Length == 0)
            {
                lblClient.Text = "Enter the server IP or host name.";
                return;
            }
            if (fetchCancellation != null) return;

            var cancellation = new CancellationTokenSource();
            fetchCancellation = cancellation;
            btnFetch.Enabled = false;
            lblClient.Text = "Connecting...";
            grid.Rows.Clear();
            try
            {
                var response = await ScheduleClient.FetchAsync(host, (int)clientPort.Value, cancellation.Token);
                if (IsDisposed) return;
                if (response.Error != null)
                {
                    lblClient.Text = response.Error;
                    return;
                }

                foreach (var exam in response.Rows)
                    grid.Rows.Add(exam.Course, exam.Date, exam.Start, exam.End, exam.Room, exam.Students);
                lblClient.Text = response.ScheduleId == null
                    ? "No saved timetable on the server."
                    : $"Schedule #{response.ScheduleId} received ({response.Rows.Length} rows).";
            }
            catch (OperationCanceledException)
            {
                if (!IsDisposed) lblClient.Text = "Connection timed out or was cancelled.";
            }
            catch (Exception ex)
            {
                if (!IsDisposed) lblClient.Text = "Could not fetch timetable: " + ex.Message;
            }
            finally
            {
                fetchCancellation = null;
                cancellation.Dispose();
                if (!IsDisposed) btnFetch.Enabled = true;
            }
        }
    }
}

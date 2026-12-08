using System.Data;
using ExamSchedulingSystem;
using Microsoft.Data.SqlClient;

namespace Resource_Form
{
    public partial class ResourcesForm : Form
    {
        private readonly ComboBox cmbResourceType = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 115 };
        private readonly TextBox txtSearch = new() { PlaceholderText = "Search", Width = 105 };
        private readonly ComboBox cmbCapacity = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 115 };
        private readonly DateTimePicker dtpExamDate = new() { ShowCheckBox = true, Format = DateTimePickerFormat.Short, Width = 125 };
        private DataTable? resources;
        private CancellationTokenSource? resourceLoad;

        public ResourcesForm()
        {
            InitializeComponent();
            dataGridView1.ReadOnly = true;
            dataGridView1.AllowUserToAddRows = false;
            dataGridView1.AllowUserToDeleteRows = false;

            cmbResourceType.Items.AddRange(["Rooms", "Time Slots"]);
            cmbResourceType.SelectedIndex = 0;
            cmbCapacity.Items.AddRange(["Any capacity", "1 - 50", "51 - 100", "101+"]);
            cmbCapacity.SelectedIndex = 0;
            dtpExamDate.Checked = false;
            dtpExamDate.Visible = false;
            var filters = new FlowLayoutPanel { AutoSize = true };
            filters.Controls.AddRange([cmbResourceType, txtSearch, cmbCapacity, dtpExamDate]);

            AppStyle.Apply(this);
            lblDataTitle.Font = AppStyle.Heading;
            button1.Width = 190;
            ResponsiveLayout.Import(this, lblDataTitle, label1, null, button1, pnlData,
                chart: null, filters: filters);

            cmbResourceType.SelectedIndexChanged += async (_, _) => await LoadResourcesAsync();
            txtSearch.TextChanged += (_, _) => ApplyFilters();
            cmbCapacity.SelectedIndexChanged += (_, _) => ApplyFilters();
            dtpExamDate.ValueChanged += (_, _) => ApplyFilters();
            Shown += async (_, _) => await LoadResourcesAsync();
            Disposed += (_, _) => resourceLoad?.Cancel();
        }

        private async Task LoadResourcesAsync()
        {
            using var load = new CancellationTokenSource();
            var previousLoad = resourceLoad;
            resourceLoad = load;
            previousLoad?.Cancel();
            var cancellationToken = load.Token;

            bool showRooms = cmbResourceType.SelectedIndex == 0;
            cmbCapacity.Visible = showRooms;
            dtpExamDate.Visible = !showRooms;
            resources = null;
            dataGridView1.DataSource = null;
            label1.Text = "Loading resources...";
            try
            {
                await using var connection = Database.CreateConnection();
                string query = showRooms
                    ? "SELECT RoomID, RoomName, Capacity FROM dbo.Rooms ORDER BY RoomName;"
                    : "SELECT SlotID, ExamDate, StartTime, EndTime FROM dbo.TimeSlots ORDER BY ExamDate, StartTime;";
                var data = new DataTable();
                await connection.OpenAsync(cancellationToken);
                await using var command = new SqlCommand(query, connection);
                await using var reader = await command.ExecuteReaderAsync(cancellationToken);
                for (int column = 0; column < reader.FieldCount; column++)
                    data.Columns.Add(reader.GetName(column), reader.GetFieldType(column));

                var values = new object[reader.FieldCount];
                while (await reader.ReadAsync(cancellationToken))
                {
                    reader.GetValues(values);
                    data.Rows.Add(values);
                }

                if (load.IsCancellationRequested || IsDisposed)
                    return;

                resources = data;
                label1.Text = "Data source: SQL Server database";
                ApplyFilters();
            }
            catch (OperationCanceledException) when (load.IsCancellationRequested)
            {
            }
            catch (Exception ex) when (ex is SqlException or ArgumentException)
            {
                if (!load.IsCancellationRequested && !IsDisposed)
                    label1.Text = "Could not load resources from the database.";
            }
            finally
            {
                if (resourceLoad == load)
                    resourceLoad = null;
            }
        }

        private void ApplyFilters()
        {
            if (resources == null)
                return;

            var filtered = resources.Clone();
            string search = txtSearch.Text.Trim();
            bool showRooms = cmbResourceType.SelectedIndex == 0;
            foreach (DataRow row in resources.Rows)
            {
                if (!row.ItemArray.Any(value => Convert.ToString(value)?.Contains(search, StringComparison.OrdinalIgnoreCase) == true))
                    continue;

                if (showRooms)
                {
                    int capacity = row.Field<int>("Capacity");
                    bool matches = cmbCapacity.SelectedIndex switch
                    {
                        1 => capacity <= 50,
                        2 => capacity is >= 51 and <= 100,
                        3 => capacity > 100,
                        _ => true
                    };
                    if (!matches)
                        continue;
                }
                else if (dtpExamDate.Checked && row.Field<DateTime>("ExamDate").Date != dtpExamDate.Value.Date)
                {
                    continue;
                }

                filtered.ImportRow(row);
            }

            dataGridView1.DataSource = filtered;
            if (!showRooms)
                dataGridView1.Columns["ExamDate"].DefaultCellStyle.Format = "dd MMM yyyy";
        }

        private async void button1_Click(object? sender, EventArgs e) => await LoadResourcesAsync();
    }
}

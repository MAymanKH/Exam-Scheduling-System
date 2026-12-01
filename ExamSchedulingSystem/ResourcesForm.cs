
using System;
using System.Data;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using ExcelDataReader;

namespace Resource_Form
{
    public partial class ResourcesForm : Form
    {
        private DataTable originalData;
        private CancellationTokenSource loadCts;
        private int loadVersion = 0;

        public ResourcesForm()
        {
            InitializeComponent();

            System.Text.Encoding.RegisterProvider(
                System.Text.CodePagesEncodingProvider.Instance);

            // Resource Type
            cmbResourceType.Items.Clear();
            cmbResourceType.Items.Add("Rooms");
            cmbResourceType.Items.Add("Time Slots");
            cmbResourceType.DropDownStyle =
                ComboBoxStyle.DropDownList;

            // Capacity Filter
            cmbCapacityFilter.Items.Clear();
            cmbCapacityFilter.Items.Add("All");
            cmbCapacityFilter.Items.Add("1 - 50");
            cmbCapacityFilter.Items.Add("51 - 100");
            cmbCapacityFilter.Items.Add("100+");
            cmbCapacityFilter.DropDownStyle =
                ComboBoxStyle.DropDownList;
            cmbCapacityFilter.SelectedIndex = 0;

            // Date Filter
            dtpDateFilter.ShowCheckBox = true;
            dtpDateFilter.Checked = false;

            // Events
            cmbResourceType.SelectedIndexChanged +=
                cmbResourceType_SelectedIndexChanged;

            txtSearch.TextChanged +=
                txtSearch_TextChanged;

            cmbCapacityFilter.SelectedIndexChanged +=
                cmbCapacityFilter_SelectedIndexChanged;

            dtpDateFilter.ValueChanged +=
                dtpDateFilter_ValueChanged;

            FormClosing += ResourcesForm_FormClosing;

            // Initial loading
            cmbResourceType.SelectedIndex = 0;
        }

        // Change resource type
        private async void cmbResourceType_SelectedIndexChanged(
            object sender, EventArgs e)
        {
            bool showRooms = cmbResourceType.SelectedIndex == 0;

            cmbCapacityFilter.Visible = showRooms;
            dtpDateFilter.Visible = !showRooms;

            await LoadResourceDataAsync();
        }

        // Async database loading
        private async Task LoadResourceDataAsync()
        {
            int currentVersion = ++loadVersion;

            // Cancel previous loading if it is still running
            loadCts?.Cancel();
            loadCts?.Dispose();

            loadCts = new CancellationTokenSource();
            CancellationToken token = loadCts.Token;

            try
            {
                DataTable table = new DataTable();

                using (var con =
                    ExamSchedulingSystem.DatabaseConnection.GetConnection())
                {
                    string query;

                    if (cmbResourceType.SelectedIndex == 0)
                    {
                        query = @"SELECT RoomID, RoomName, Capacity
                                  FROM Rooms";
                    }
                    else
                    {
                        query = @"SELECT SlotID, SlotDate, StartTime, EndTime
                                  FROM TimeSlots";
                    }

                    await con.OpenAsync(token);

                    using (var command = con.CreateCommand())
                    {
                        command.CommandText = query;

                        using (var reader =
                            await command.ExecuteReaderAsync(token))
                        {
                            // Create DataTable columns
                            for (int i = 0; i < reader.FieldCount; i++)
                            {
                                table.Columns.Add(
                                    reader.GetName(i),
                                    reader.GetFieldType(i));
                            }

                            // Read rows asynchronously
                            while (await reader.ReadAsync(token))
                            {
                                token.ThrowIfCancellationRequested();

                                DataRow row = table.NewRow();

                                for (int i = 0; i < reader.FieldCount; i++)
                                {
                                    row[i] = reader.GetValue(i);
                                }

                                table.Rows.Add(row);
                            }
                        }
                    }
                }

                // Ignore old results if another load started
                if (currentVersion != loadVersion)
                    return;

                originalData = table;

                PrepareSearchColumn();
                ApplyFilters();
            }
            catch (OperationCanceledException)
            {
                // Previous loading was cancelled
            }
            catch (Exception ex)
            {
                if (currentVersion == loadVersion)
                {
                    MessageBox.Show(
                        "Error loading resources: " + ex.Message,
                        "Database Error",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Error);
                }
            }
        }

        // Prepare searchable text
        private void PrepareSearchColumn()
        {
            if (originalData == null)
                return;

            if (!originalData.Columns.Contains("SearchText"))
            {
                originalData.Columns.Add(
                    "SearchText", typeof(string));
            }

            foreach (DataRow row in originalData.Rows)
            {
                string searchText = "";

                foreach (DataColumn column in originalData.Columns)
                {
                    if (column.ColumnName != "SearchText")
                    {
                        searchText +=
                            Convert.ToString(row[column]) + " ";
                    }
                }

                row["SearchText"] = searchText;
            }
        }

        // Search and filtering
        private void ApplyFilters()
        {
            if (originalData == null)
                return;

            DataTable filteredData = originalData.Clone();

            string search = txtSearch.Text.Trim();

            foreach (DataRow row in originalData.Rows)
            {
                // Search
                bool matchesSearch =
                    Convert.ToString(row["SearchText"])
                    .IndexOf(
                        search,
                        StringComparison.OrdinalIgnoreCase) >= 0;

                bool matchesCapacity = true;
                bool matchesDate = true;

                // Capacity filter
                if (cmbResourceType.SelectedIndex == 0 &&
                    originalData.Columns.Contains("Capacity") &&
                    cmbCapacityFilter.SelectedIndex > 0)
                {
                    int capacity =
                        Convert.ToInt32(row["Capacity"]);

                    switch (cmbCapacityFilter.SelectedIndex)
                    {
                        case 1:
                            matchesCapacity =
                                capacity >= 1 && capacity <= 50;
                            break;

                        case 2:
                            matchesCapacity =
                                capacity >= 51 && capacity <= 100;
                            break;

                        case 3:
                            matchesCapacity = capacity > 100;
                            break;
                    }
                }

                // Date filter
                if (cmbResourceType.SelectedIndex == 1 &&
                    originalData.Columns.Contains("SlotDate") &&
                    dtpDateFilter.Checked)
                {
                    DateTime slotDate =
                        Convert.ToDateTime(row["SlotDate"]);

                    matchesDate =
                        slotDate.Date == dtpDateFilter.Value.Date;
                }

                if (matchesSearch &&
                    matchesCapacity &&
                    matchesDate)
                {
                    filteredData.ImportRow(row);
                }
            }

            dataGridView1.DataSource = filteredData;

            if (dataGridView1.Columns.Contains("SearchText"))
            {
                dataGridView1.Columns["SearchText"].Visible = false;
            }
        }

        // Search event
        private void txtSearch_TextChanged(
            object sender, EventArgs e)
        {
            ApplyFilters();
        }

        // Capacity event
        private void cmbCapacityFilter_SelectedIndexChanged(
            object sender, EventArgs e)
        {
            ApplyFilters();
        }

        // Date event
        private void dtpDateFilter_ValueChanged(
            object sender, EventArgs e)
        {
            ApplyFilters();
        }

        // Excel Import
        private void button1_Click(object sender, EventArgs e)
        {
            using (OpenFileDialog openFileDialog =
                new OpenFileDialog()
                {
                    Filter = "Excel Files|*.xls;*.xlsx"
                })
            {
                if (openFileDialog.ShowDialog() == DialogResult.OK)
                {
                    textBox1.Text = openFileDialog.FileName;

                    try
                    {
                        using (var stream = File.Open(
                            openFileDialog.FileName,
                            FileMode.Open,
                            FileAccess.Read))
                        {
                            using (var reader =
                                ExcelReaderFactory.CreateReader(stream))
                            {
                                var result = reader.AsDataSet(
                                    new ExcelDataSetConfiguration()
                                    {
                                        ConfigureDataTable = (_) =>
                                            new ExcelDataTableConfiguration()
                                            {
                                                UseHeaderRow = true
                                            }
                                    });

                                originalData = result.Tables[0].Copy();

                                PrepareSearchColumn();
                                ApplyFilters();
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show(
                            " √ﬂœ „‰ ≈€·«ﬁ „·› «·≈ﬂ”Ì· ≈–« ﬂ«‰ „› ÊÕ«.\n"
                            + ex.Message,
                            "Œÿ√ ›Ì «·› Õ",
                            MessageBoxButtons.OK,
                            MessageBoxIcon.Error);
                    }
                }
            }
        }

        private void ResourcesForm_FormClosing(
            object sender, FormClosingEventArgs e)
        {
            loadCts?.Cancel();
        }

        private void dataGridView1_CellContentClick_1(
            object sender, DataGridViewCellEventArgs e)
        {
        }

        private void textBox1_TextChanged(
            object sender, EventArgs e)
        {
        }

        private void Form1_Load(
            object sender, EventArgs e)
        {
        }
    }
}

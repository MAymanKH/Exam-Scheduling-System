
using System;
using System.Data;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using ExcelDataReader;

namespace Resource_Form
{
    public partial class ResourcesForm : Form
    {
        private DataTable originalData;

        public ResourcesForm()
        {
            InitializeComponent();

            System.Text.Encoding.RegisterProvider(
                System.Text.CodePagesEncodingProvider.Instance);

            // recource type 
            cmbResourceType.Items.Clear();
            cmbResourceType.Items.Add("Rooms");
            cmbResourceType.Items.Add("Time Slots");
            cmbResourceType.DropDownStyle = ComboBoxStyle.DropDownList;

            // capacty filteration
            cmbCapacityFilter.Items.Clear();
            cmbCapacityFilter.Items.Add("All");
            cmbCapacityFilter.Items.Add("1 - 50");
            cmbCapacityFilter.Items.Add("51 - 100");
            cmbCapacityFilter.Items.Add("100+");
            cmbCapacityFilter.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbCapacityFilter.SelectedIndex = 0;

            // Make date selection optional
            dtpDateFilter.ShowCheckBox = true;
            dtpDateFilter.Checked = false;

            // Make date selection optional
            cmbResourceType.SelectedIndexChanged +=
                cmbResourceType_SelectedIndexChanged;

            txtSearch.TextChanged +=
                txtSearch_TextChanged;

            cmbCapacityFilter.SelectedIndexChanged +=
                cmbCapacityFilter_SelectedIndexChanged;

            dtpDateFilter.ValueChanged +=
                dtpDateFilter_ValueChanged;

            // Starting by showcasing the rooms
            cmbResourceType.SelectedIndex = 0;
        }

        // Changing the data type
        private void cmbResourceType_SelectedIndexChanged(
            object sender, EventArgs e)
        {
            bool showRooms = cmbResourceType.SelectedIndex == 0;

            cmbCapacityFilter.Visible = showRooms;
            dtpDateFilter.Visible = !showRooms;

            LoadResourceData();
        }

        // Loading data from the database
        private void LoadResourceData()
        {
            try
            {
                using (var con =
                    ExamSchedulingSystem.DatabaseConnection.GetConnection())
                {
                    string query;

                    if (cmbResourceType.SelectedIndex == 0)
                    {
                        query = "SELECT RoomID, RoomName, Capacity FROM Rooms";
                    }
                    else
                    {
                        query = @"SELECT SlotID, SlotDate, StartTime, EndTime
                                FROM TimeSlots";
                    }

                    using (var adapter =
                        new Microsoft.Data.SqlClient.SqlDataAdapter(query, con))
                    {
                        originalData = new DataTable();
                        adapter.Fill(originalData);
                    }
                }

                PrepareSearchColumn();
                ApplyFilters();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Error loading data: " + ex.Message);
            }
        }

        // Preparing the search column
        private void PrepareSearchColumn()
        {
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

        // Search and filtering application
        private void ApplyFilters()
        {
            if (originalData == null)
                return;

            DataTable filteredData = originalData.Clone();

            string search = txtSearch.Text.Trim();

            foreach (DataRow row in originalData.Rows)
            {
                bool matchesSearch =
                    Convert.ToString(row["SearchText"])
                    .IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0;

                bool matchesCapacity = true;
                bool matchesDate = true;

                // Capacitance filter
                if (cmbResourceType.SelectedIndex == 0 &&
                    cmbCapacityFilter.SelectedIndex > 0)
                {
                    int capacity = Convert.ToInt32(row["Capacity"]);

                    switch (cmbCapacityFilter.SelectedIndex)
                    {
                        case 1:
                            matchesCapacity = capacity >= 1 && capacity <= 50;
                            break;

                        case 2:
                            matchesCapacity = capacity >= 51 && capacity <= 100;
                            break;

                        case 3:
                            matchesCapacity = capacity > 100;
                            break;
                    }
                }

                // Date filter
                if (cmbResourceType.SelectedIndex == 1 &&
                    dtpDateFilter.Checked)
                {
                    DateTime examDate = Convert.ToDateTime(row["SlotDate"]);

                    matchesDate =
                        examDate.Date == dtpDateFilter.Value.Date;
                }

                if (matchesSearch && matchesCapacity && matchesDate)
                {
                    filteredData.ImportRow(row);
                }
            }

            dataGridView1.DataSource = filteredData;

            // Hide search column
            if (dataGridView1.Columns.Contains("SearchText"))
            {
                dataGridView1.Columns["SearchText"].Visible = false;
            }
        }

        //Searching while writing
        private void txtSearch_TextChanged(object sender, EventArgs e)
        {
            ApplyFilters();
        }

        // Replacing the capacitor filter
        private void cmbCapacityFilter_SelectedIndexChanged(
            object sender, EventArgs e)
        {
            ApplyFilters();
        }

        // Changing History
        private void dtpDateFilter_ValueChanged(
            object sender, EventArgs e)
        {
            ApplyFilters();
        }

        // Import an Excel file
        private void button1_Click(object sender, EventArgs e)
        {
            using (OpenFileDialog openFileDialog = new OpenFileDialog()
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

        private void dataGridView1_CellContentClick_1(
            object sender, DataGridViewCellEventArgs e)
        {
        }

        private void textBox1_TextChanged(object sender, EventArgs e)
        {
        }

        private void Form1_Load(object sender, EventArgs e)
        {
        }
    }
}

using System.Data;
using ExamSchedulingSystem;
using ExcelDataReader;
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

        public ResourcesForm()
        {
            InitializeComponent();
            System.Text.Encoding.RegisterProvider(System.Text.CodePagesEncodingProvider.Instance);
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
            ResponsiveLayout.Import(this, lblDataTitle, label1, textBox1, button1, pnlData,
                chart: null, filters: filters);

            cmbResourceType.SelectedIndexChanged += (_, _) => LoadResources();
            txtSearch.TextChanged += (_, _) => ApplyFilters();
            cmbCapacity.SelectedIndexChanged += (_, _) => ApplyFilters();
            dtpExamDate.ValueChanged += (_, _) => ApplyFilters();
            Shown += (_, _) => LoadResources();
        }

        private void LoadResources()
        {
            bool showRooms = cmbResourceType.SelectedIndex == 0;
            cmbCapacity.Visible = showRooms;
            dtpExamDate.Visible = !showRooms;
            try
            {
                using var connection = Database.CreateConnection();
                string query = showRooms
                    ? "SELECT RoomID, RoomName, Capacity FROM dbo.Rooms ORDER BY RoomName;"
                    : "SELECT SlotID, ExamDate, StartTime, EndTime FROM dbo.TimeSlots ORDER BY ExamDate, StartTime;";
                using var adapter = new SqlDataAdapter(query, connection);
                var data = new DataTable();
                adapter.Fill(data);
                resources = data;
                label1.Text = "Data source";
                ApplyFilters();
            }
            catch (Exception ex) when (ex is SqlException or ArgumentException)
            {
                resources = null;
                dataGridView1.DataSource = null;
                label1.Text = "Could not load resources from the database.";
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

        private void button1_Click(object? sender, EventArgs e)
        {
            using var dialog = new OpenFileDialog { Filter = "Excel Files|*.xls;*.xlsx" };
            if (dialog.ShowDialog() != DialogResult.OK)
                return;

            textBox1.Text = dialog.FileName;
            try
            {
                using var stream = File.Open(dialog.FileName, FileMode.Open, FileAccess.Read);
                using var reader = ExcelReaderFactory.CreateReader(stream);
                var result = reader.AsDataSet(new ExcelDataSetConfiguration
                {
                    ConfigureDataTable = _ => new ExcelDataTableConfiguration { UseHeaderRow = true }
                });
                dataGridView1.DataSource = result.Tables[0];
                resources = null;
            }
            catch (Exception ex)
            {
                MessageBox.Show("تعذر فتح ملف الإكسيل.\n" + ex.Message);
            }
        }
    }
}

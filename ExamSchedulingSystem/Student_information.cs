using System.Data;
using System.Text;
using System.Linq;
using System.Windows.Forms;
using ExcelDataReader;

namespace ExamSchedulingSystem
{
    public partial class Student_information : Form
    {
        private readonly StudentRepository studentRepository = new();
        private DataTable studentsTable = new();
        private readonly SummaryChart enrollmentChart;
        private bool isLoading;

        public Student_information()
        {
            InitializeComponent();
            Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);

            enrollmentChart = new SummaryChart("Most enrolled courses", Array.Empty<(string Label, int Value)>());
            AppStyle.Apply(this);
            lblDataTitle.Font = AppStyle.Heading;
            button1.Width = 190;

            ResponsiveLayout.Import(this, lblDataTitle, label1, textBox1, button1,
                pnlData, enrollmentChart, CreateSearchFilters());

            Shown += async (_, _) => await LoadStudentsAsync();
            txtSearch.TextChanged += (_, _) => ApplyStudentSearch();
        }

        private async Task LoadStudentsAsync()
        {
            if (isLoading) return;
            isLoading = true;
            button1.Enabled = false;
            btnSearch.Enabled = false;
            Cursor = Cursors.WaitCursor;
            try
            {
                studentsTable = await studentRepository.GetAllStudentsAsync();
                ApplyStudentSearch();
                label1.Text = "Data source: SQL Server database";
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error loading students:\n" + ex.Message, "Database Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                isLoading = false;
                button1.Enabled = true;
                btnSearch.Enabled = true;
                Cursor = Cursors.Default;
            }
        }

        private FlowLayoutPanel CreateSearchFilters()
        {
            txtSearch.Text = string.Empty;
            txtSearch.Width = 320;
            btnSearch.Width = 110;
            btnSearch.Height = txtSearch.Height + 2;
            var filters = new FlowLayoutPanel
            {
                AutoSize = true,
                WrapContents = false,
                FlowDirection = FlowDirection.LeftToRight,
                Margin = Padding.Empty,
                Padding = Padding.Empty
            };
            filters.Controls.AddRange(new Control[] { txtSearch, btnSearch });
            return filters;
        }

        private void ApplyStudentSearch()
        {
            try
            {
                string search = txtSearch.Text.Trim().Replace("'", "''");
                DataView view = studentsTable.DefaultView;
                view.RowFilter = string.IsNullOrWhiteSpace(search)
                    ? string.Empty
                    : $"CONVERT([Student ID], 'System.String') LIKE '%{search}%' OR [Student Name] LIKE '%{search}%'";
                dataGridView1.DataSource = view;
                lblDataTitle.Text = $"Students ({view.Count})";
                UpdateEnrollmentChart(view);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error filtering students:\n" + ex.Message, "Search Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void UpdateEnrollmentChart(DataView view)
        {
            var counts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            foreach (DataRowView student in view)
            {
                string courses = Convert.ToString(student["Courses"]) ?? string.Empty;
                foreach (string course in courses.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                {
                    counts[course] = counts.GetValueOrDefault(course) + 1;
                }
            }
            enrollmentChart.SetValues(counts.OrderByDescending(x => x.Value).ThenBy(x => x.Key)
                .Take(5).Select(x => (x.Key, x.Value)));
        }

        private void btnSearch_Click(object sender, EventArgs e) => ApplyStudentSearch();

        private async void button1_Click_1(object? sender, EventArgs e)
        {
            using var dialog = new OpenFileDialog
            {
                Title = "Import students",
                Filter = "Student files (*.csv;*.xls;*.xlsx)|*.csv;*.xls;*.xlsx|CSV files (*.csv)|*.csv|Excel files (*.xls;*.xlsx)|*.xls;*.xlsx",
                CheckFileExists = true
            };
            if (dialog.ShowDialog() != DialogResult.OK) return;

            textBox1.Text = dialog.FileName;
            button1.Enabled = false;
            Cursor = Cursors.WaitCursor;
            try
            {
                List<StudentImportRow> validRows;
                List<StudentImportIssue> issues;
                if (Path.GetExtension(dialog.FileName).Equals(".csv", StringComparison.OrdinalIgnoreCase))
                    (validRows, issues) = ReadCsv(dialog.FileName);
                else
                    (validRows, issues) = ReadExcel(dialog.FileName);

                if (validRows.Count > 0)
                {
                    StudentImportResult result = await studentRepository.ImportStudentsAsync(validRows);
                    issues.AddRange(result.Issues);
                    await LoadStudentsAsync();
                    string report = $"Imported: {result.Imported}\nRejected: {issues.Count}";
                    if (issues.Count > 0)
                    {
                        report += "\n\nFirst issues:\n" + string.Join("\n", issues.Take(15).Select(x => $"Row {x.RowNumber} (ID: {x.StudentID}): {x.Reason}"));
                        if (issues.Count > 15) report += $"\n...and {issues.Count - 15} more.";
                    }
                    MessageBox.Show(report, "Import result", MessageBoxButtons.OK,
                        issues.Count == 0 ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
                }
                else
                {
                    MessageBox.Show("No valid student rows were found.\n" + string.Join("\n", issues.Take(15).Select(x => $"Row {x.RowNumber}: {x.Reason}")),
                        "Import result", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Import failed:\n" + ex.Message, "Import Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                button1.Enabled = true;
                Cursor = Cursors.Default;
            }
        }

        private static (List<StudentImportRow> Valid, List<StudentImportIssue> Issues) ReadExcel(string path)
        {
            using var stream = File.Open(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            using var reader = ExcelReaderFactory.CreateReader(stream);
            var data = reader.AsDataSet(new ExcelDataSetConfiguration
            {
                ConfigureDataTable = _ => new ExcelDataTableConfiguration { UseHeaderRow = true }
            });
            if (data.Tables.Count == 0) throw new InvalidDataException("The Excel file has no worksheets.");
            return ValidateRows(data.Tables[0]);
        }

        private static (List<StudentImportRow> Valid, List<StudentImportIssue> Issues) ReadCsv(string path)
        {
            var table = new DataTable();
            using var parser = new Microsoft.VisualBasic.FileIO.TextFieldParser(path, Encoding.UTF8)
            {
                TextFieldType = Microsoft.VisualBasic.FileIO.FieldType.Delimited,
                HasFieldsEnclosedInQuotes = true,
                TrimWhiteSpace = false
            };
            parser.SetDelimiters(",");
            if (parser.EndOfData) throw new InvalidDataException("The CSV file is empty.");
            string[] headers = parser.ReadFields() ?? throw new InvalidDataException("CSV headers are missing.");
            foreach (string header in headers) table.Columns.Add(header.Trim());
            int rowNumber = 1;
            while (!parser.EndOfData)
            {
                rowNumber++;
                string[] fields;
                try { fields = parser.ReadFields() ?? Array.Empty<string>(); }
                catch (Microsoft.VisualBasic.FileIO.MalformedLineException)
                {
                    table.Rows.Add(table.Columns.Cast<DataColumn>().Select(_ => (object)string.Empty).ToArray());
                    continue;
                }
                var values = table.Columns.Cast<DataColumn>().Select((_, i) => (object)(i < fields.Length ? fields[i] : string.Empty)).ToArray();
                table.Rows.Add(values);
            }
            return ValidateRows(table);
        }

        private static (List<StudentImportRow> Valid, List<StudentImportIssue> Issues) ValidateRows(DataTable table)
        {
            var valid = new List<StudentImportRow>();
            var issues = new List<StudentImportIssue>();
            var columns = table.Columns.Cast<DataColumn>().ToDictionary(c => c.ColumnName.Trim(), c => c,
                StringComparer.OrdinalIgnoreCase);
            if (!columns.TryGetValue("StudentID", out DataColumn? idColumn) ||
                !columns.TryGetValue("StudentName", out DataColumn? nameColumn))
                throw new InvalidDataException("Required headers are StudentID and StudentName.");

            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < table.Rows.Count; i++)
            {
                DataRow row = table.Rows[i];
                int rowNumber = i + 2;
                string id = Convert.ToString(row[idColumn])?.Trim() ?? string.Empty;
                string name = Convert.ToString(row[nameColumn])?.Trim() ?? string.Empty;
                if (id.Length == 0) { issues.Add(new(rowNumber, id, "StudentID is required.")); continue; }
                if (id.Length > 20) { issues.Add(new(rowNumber, id, "StudentID must be 20 characters or fewer.")); continue; }
                if (name.Length == 0) { issues.Add(new(rowNumber, id, "StudentName is required.")); continue; }
                if (name.Length > 150) { issues.Add(new(rowNumber, id, "StudentName must be 150 characters or fewer.")); continue; }
                if (!seen.Add(id)) { issues.Add(new(rowNumber, id, "Duplicate StudentID inside the import file.")); continue; }
                valid.Add(new StudentImportRow(id, name, rowNumber));
            }
            return (valid, issues);
        }
    }
}

using System;
using System.Data;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace ExamSchedulingSystem
{
    public partial class Student_information : Form
    {
        private readonly StudentRepository studentRepository = new StudentRepository();
        private DataTable studentsTable = new DataTable();
        private readonly SummaryChart enrollmentChart;
        private bool isLoadingStudents;

        public Student_information()
        {
            InitializeComponent();
            enrollmentChart = new SummaryChart(
                "Most enrolled courses",
                Array.Empty<(string Label, int Value)>());
            AppStyle.Apply(this);
            lblDataTitle.Font = AppStyle.Heading;
            button1.Width = 190;
            ResponsiveLayout.Import(
                this,
                lblDataTitle,
                label1,
                null,
                button1,
                pnlData,
                enrollmentChart,
                CreateSearchFilters());
            Shown += async (_, _) => await LoadStudentsAsync();
        }

        private async Task LoadStudentsAsync()
        {
            if (isLoadingStudents || IsDisposed)
                return;

            isLoadingStudents = true;
            button1.Enabled = false;
            Cursor = Cursors.WaitCursor;

            try
            {
                // Load into a local table first. The visible grid is updated only
                // after the asynchronous database read has completed successfully.
                DataTable loadedStudents = await studentRepository.GetAllStudentsAsync();
                if (IsDisposed)
                    return;

                studentsTable = loadedStudents;
                label1.Text = "Data source: SQL Server database";
                dataGridView1.DataSource = studentsTable.DefaultView;
                UpdateStudentCount(studentsTable.DefaultView);
                UpdateEnrollmentChart(studentsTable.DefaultView);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Unable to load students from the database:\n" + ex.Message,
                    "Database Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            finally
            {
                isLoadingStudents = false;
                if (!IsDisposed)
                {
                    button1.Enabled = true;
                    Cursor = Cursors.Default;
                }
            }
        }

        private async void button1_Click_1(object? sender, EventArgs e)
        {
            await LoadStudentsAsync();
        }

        private void btnSearch_Click(object sender, EventArgs e)
        {
            ApplyStudentSearch();
        }

        private void txtSearch_TextChanged(object sender, EventArgs e)
        {
            ApplyStudentSearch();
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
            if (studentsTable.Columns.Count == 0)
                return;

            string searchText = txtSearch.Text.Trim().Replace("'", "''");
            DataView view = studentsTable.DefaultView;

            view.RowFilter = string.IsNullOrWhiteSpace(searchText)
                ? string.Empty
                : $"CONVERT([Student ID], 'System.String') LIKE '%{searchText}%' " +
                  $"OR [Student Name] LIKE '%{searchText}%'";

            dataGridView1.DataSource = view;
            UpdateStudentCount(view);
            UpdateEnrollmentChart(view);
        }

        private void UpdateStudentCount(DataView view)
        {
            lblDataTitle.Text = $"Students ({view.Count})";
        }

        private void UpdateEnrollmentChart(DataView view)
        {
            // Keep the existing chart component in this project and refresh it
            // from the currently visible student rows.
            var courseCounts = new System.Collections.Generic.Dictionary<string, int>(
                StringComparer.OrdinalIgnoreCase);

            foreach (DataRowView student in view)
            {
                string courses = Convert.ToString(student["Courses"]) ?? string.Empty;
                foreach (string course in courses.Split(
                    ',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                {
                    if (courseCounts.ContainsKey(course))
                        courseCounts[course]++;
                    else
                        courseCounts[course] = 1;
                }
            }

            enrollmentChart.SetValues(
                System.Linq.Enumerable.Select(
                    System.Linq.Enumerable.Take(
                        System.Linq.Enumerable.ThenBy(
                            System.Linq.Enumerable.OrderByDescending(courseCounts, item => item.Value),
                            item => item.Key), 5),
                    item => (item.Key, item.Value)));
        }
    }
}

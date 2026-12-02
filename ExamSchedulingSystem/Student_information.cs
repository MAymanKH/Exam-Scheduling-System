using System;
using System.Data;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;

namespace ExamSchedulingSystem
{
    public partial class Student_information : Form
    {
        private StudentRepository studentRepository =
            new StudentRepository();

        private DataTable studentsTable = new DataTable();

        private readonly SummaryChart enrollmentChart;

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
                textBox1,
                button1,
                pnlData,
                enrollmentChart,
                CreateSearchFilters()
            );

            LoadStudents();
        }

        // Load students from SQL Server
        private void LoadStudents()
        {
            try
            {
                studentsTable = studentRepository.GetAllStudents();

                dataGridView1.DataSource = studentsTable.DefaultView;

                UpdateStudentCount();

                UpdateEnrollmentChart(studentsTable.DefaultView);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Error loading students:\n" + ex.Message,
                    "Database Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error
                );
            }
        }

        // Update chart using the same data displayed in the table
        private void UpdateEnrollmentChart(DataView view)
        {
            var courseCounts =
                new Dictionary<string, int>(
                    StringComparer.OrdinalIgnoreCase);

            foreach (DataRowView student in view)
            {
                string courses =
                    Convert.ToString(student["Courses"]) ?? string.Empty;

                foreach (string course in courses.Split(
                    ',',
                    StringSplitOptions.RemoveEmptyEntries |
                    StringSplitOptions.TrimEntries))
                {
                    if (courseCounts.ContainsKey(course))
                    {
                        courseCounts[course]++;
                    }
                    else
                    {
                        courseCounts[course] = 1;
                    }
                }
            }

            enrollmentChart.SetValues(
                courseCounts
                    .OrderByDescending(item => item.Value)
                    .ThenBy(item => item.Key)
                    .Take(5)
                    .Select(item => (item.Key, item.Value))
            );
        }

        // Search box and button in one row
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

            filters.Controls.AddRange(
                new Control[] { txtSearch, btnSearch });

            return filters;
        }

        // Refresh students
        private void RefreshStudents()
        {
            textBox1.Clear();

            txtSearch.Clear();

            LoadStudents();
        }

        // Update total students count
        private void UpdateStudentCount()
        {
            int totalStudents = studentsTable.Rows.Count;

            lblDataTitle.Text = $"Students ({totalStudents})";
        }

        // Search by Student ID or Student Name
        private void SearchStudents()
        {
            try
            {
                string searchText = txtSearch.Text.Trim();

                DataView view = studentsTable.DefaultView;

                if (string.IsNullOrEmpty(searchText))
                {
                    view.RowFilter = "";
                }
                else
                {
                    string escapedText =
                        searchText.Replace("'", "''");

                    view.RowFilter =
                        $"[Student ID] LIKE '%{escapedText}%' " +
                        $"OR [Student Name] LIKE '%{escapedText}%'";
                }

                dataGridView1.DataSource = view;

                UpdateEnrollmentChart(view);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Error searching students:\n" + ex.Message,
                    "Search Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error
                );
            }
        }

        // Search button event
        private void btnSearch_Click(object sender, EventArgs e)
        {
            SearchStudents();
        }

        // Import / Refresh button event
        private void button1_Click_1(object? sender, EventArgs e)
        {
            RefreshStudents();
        }
    }
}
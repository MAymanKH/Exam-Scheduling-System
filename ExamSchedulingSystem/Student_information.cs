using System;
using System.Data;
using System.Windows.Forms;

namespace ExamSchedulingSystem
{
    public partial class Student_information : Form
    {
        private StudentRepository studentRepository =
            new StudentRepository();

        private DataTable studentsTable = new DataTable();

        public Student_information()
        {
            InitializeComponent();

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
                SummaryChart.Enrollment()
            );

            LoadStudents();
        }

        // Load students from SQL Server
        private void LoadStudents()
        {
            try
            {
                studentsTable = studentRepository.GetAllStudents();

                dataGridView1.DataSource = studentsTable;

                UpdateStudentCount();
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

        // Refresh students
        private void RefreshStudents()
        {
            textBox1.Clear();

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
                        $"Convert([Student ID], 'System.String') LIKE '%{escapedText}%' " +
                        $"OR [Student Name] LIKE '%{escapedText}%'";
                }

                dataGridView1.DataSource = view;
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
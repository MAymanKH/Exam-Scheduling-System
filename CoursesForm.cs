using Microsoft.Data.SqlClient;

namespace ExamSchedulingSystem
{
    public sealed class CoursesForm : Form
    {
        private readonly TextBox txtSearch = new() { PlaceholderText = "Course code or name", Width = 250 };
        private readonly ComboBox cmbSubject = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 100 };
        private readonly Label lblStatus = new() { AutoSize = true };
        private readonly DataGridView dgvCourses = new()
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            RowHeadersVisible = false,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
        };

        public CoursesForm()
        {
            Text = "Courses";
            BackColor = Color.FromArgb(17, 24, 39);
            ForeColor = Color.White;
            var title = new Label { Text = "Courses", AutoSize = true };
            var btnSearch = new Button { Text = "Search", Width = 90 };
            cmbSubject.Items.AddRange(["All", "CS", "MATH", "IS", "AI"]);
            cmbSubject.SelectedIndex = 0;

            var filters = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true };
            filters.Controls.AddRange([txtSearch, cmbSubject, btnSearch]);
            var layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, Padding = new Padding(24)
            };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            layout.Controls.Add(title, 0, 0);
            layout.Controls.Add(filters, 0, 1);
            layout.Controls.Add(lblStatus, 0, 2);
            layout.Controls.Add(dgvCourses, 0, 3);
            Controls.Add(layout);

            AppStyle.Apply(this);
            title.Font = AppStyle.Heading;
            AcceptButton = btnSearch;
            btnSearch.Click += async (_, _) => await LoadCoursesAsync();
            cmbSubject.SelectedIndexChanged += async (_, _) => await LoadCoursesAsync();
            Shown += async (_, _) => await LoadCoursesAsync();
        }


        private async Task LoadCoursesAsync()
        {
            try
            {
                lblStatus.Text = "Loading courses...";

                var subject = cmbSubject.SelectedIndex > 0
                    ? cmbSubject.Text
                    : string.Empty;

                var courses = await CoursesDatabase.GetCoursesAsync(
                    txtSearch.Text,
                    subject
                );

                dgvCourses.DataSource = courses;

                dgvCourses.Columns["CourseID"].HeaderText = "Course code";
                dgvCourses.Columns["CourseName"].HeaderText = "Course name";
                dgvCourses.Columns["CourseName"].FillWeight = 200;

                lblStatus.Text = courses.Rows.Count == 0
                    ? "No courses found."
                    : string.Empty;
            }
            catch (SqlException ex)
            {
                dgvCourses.DataSource = null;
                MessageBox.Show(
                    ex.Message,
                    "Database Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error
                );
            }
            catch (Exception ex)
            {
                dgvCourses.DataSource = null;
                lblStatus.Text = "Error: " + ex.Message;
            }
        }

    }
}

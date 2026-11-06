namespace Resource_Form
{
    partial class ResourcesForm
    {
        /// <summary>
        ///  Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        ///  Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        /// <summary>
        ///  Required method for Designer support - do not modify
        ///  the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            dataGridView1 = new DataGridView();
            button1 = new Button();
            textBox1 = new TextBox();
            label1 = new Label();
            cmbResourceType = new ComboBox();
            txtSearch = new TextBox();
            lblSearch = new Label();
            cmbCapacityFilter = new ComboBox();
            dtpDateFilter = new DateTimePicker();
            label2 = new Label();
            Label3 = new Label();
            ((System.ComponentModel.ISupportInitialize)dataGridView1).BeginInit();
            SuspendLayout();
            // 
            // dataGridView1
            // 
            dataGridView1.BackgroundColor = Color.FromArgb(17, 24, 39);
            dataGridView1.BorderStyle = BorderStyle.None;
            dataGridView1.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            dataGridView1.Location = new Point(12, 388);
            dataGridView1.Name = "dataGridView1";
            dataGridView1.RowHeadersWidth = 51;
            dataGridView1.Size = new Size(1102, 314);
            dataGridView1.TabIndex = 0;
            dataGridView1.CellContentClick += dataGridView1_CellContentClick_1;
            // 
            // button1
            // 
            button1.AutoSize = true;
            button1.BackColor = Color.FromArgb(79, 70, 229);
            button1.FlatAppearance.BorderSize = 0;
            button1.FlatStyle = FlatStyle.Flat;
            button1.Font = new Font("Segoe UI", 10.8F, FontStyle.Bold, GraphicsUnit.Point, 0);
            button1.ForeColor = Color.White;
            button1.Location = new Point(664, 42);
            button1.Name = "button1";
            button1.Size = new Size(242, 52);
            button1.TabIndex = 1;
            button1.Text = "Import your recource file";
            button1.UseVisualStyleBackColor = false;
            button1.Click += button1_Click;
            // 
            // textBox1
            // 
            textBox1.Location = new Point(68, 57);
            textBox1.Name = "textBox1";
            textBox1.Size = new Size(560, 27);
            textBox1.TabIndex = 2;
            textBox1.TextChanged += textBox1_TextChanged;
            // 
            // label1
            // 
            label1.AutoSize = true;
            label1.Font = new Font("Segoe UI", 12F, FontStyle.Bold, GraphicsUnit.Point, 0);
            label1.ForeColor = SystemColors.ButtonFace;
            label1.Location = new Point(68, 9);
            label1.Name = "label1";
            label1.Size = new Size(148, 28);
            label1.TabIndex = 3;
            label1.Text = "Recource path";
            // 
            // cmbResourceType
            // 
            cmbResourceType.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbResourceType.Font = new Font("Segoe UI", 10F);
            cmbResourceType.FormattingEnabled = true;
            cmbResourceType.Location = new Point(68, 143);
            cmbResourceType.Name = "cmbResourceType";
            cmbResourceType.Size = new Size(256, 31);
            cmbResourceType.TabIndex = 4;
            // 
            // txtSearch
            // 
            txtSearch.Location = new Point(68, 231);
            txtSearch.Name = "txtSearch";
            txtSearch.Size = new Size(350, 27);
            txtSearch.TabIndex = 5;
            // 
            // lblSearch
            // 
            lblSearch.AutoSize = true;
            lblSearch.BackColor = Color.FromArgb(17, 24, 39);
            lblSearch.Font = new Font("Segoe UI", 12F, FontStyle.Bold);
            lblSearch.ForeColor = SystemColors.ButtonHighlight;
            lblSearch.Location = new Point(68, 200);
            lblSearch.Name = "lblSearch";
            lblSearch.Size = new Size(75, 28);
            lblSearch.TabIndex = 6;
            lblSearch.Text = "Search";
            // 
            // cmbCapacityFilter
            // 
            cmbCapacityFilter.FormattingEnabled = true;
            cmbCapacityFilter.Location = new Point(68, 310);
            cmbCapacityFilter.Name = "cmbCapacityFilter";
            cmbCapacityFilter.Size = new Size(151, 28);
            cmbCapacityFilter.TabIndex = 7;
            // 
            // dtpDateFilter
            // 
            dtpDateFilter.Location = new Point(68, 311);
            dtpDateFilter.Name = "dtpDateFilter";
            dtpDateFilter.Size = new Size(250, 27);
            dtpDateFilter.TabIndex = 8;
            // 
            // label2
            // 
            label2.AutoSize = true;
            label2.Font = new Font("Segoe UI", 12F, FontStyle.Bold);
            label2.ForeColor = SystemColors.ButtonFace;
            label2.Location = new Point(68, 273);
            label2.Name = "label2";
            label2.Size = new Size(61, 28);
            label2.TabIndex = 9;
            label2.Text = "Filter";
            // 
            // Label3
            // 
            Label3.AutoSize = true;
            Label3.Font = new Font("Segoe UI", 12F, FontStyle.Bold);
            Label3.ForeColor = SystemColors.ButtonFace;
            Label3.Location = new Point(68, 112);
            Label3.Name = "Label3";
            Label3.Size = new Size(149, 28);
            Label3.TabIndex = 10;
            Label3.Text = "Resource Type";
            // 
            // ResourcesForm
            // 
            AutoScaleDimensions = new SizeF(8F, 20F);
            AutoScaleMode = AutoScaleMode.Font;
            AutoScroll = true;
            BackColor = Color.FromArgb(17, 24, 39);
            ClientSize = new Size(1126, 695);
            Controls.Add(Label3);
            Controls.Add(label2);
            Controls.Add(dtpDateFilter);
            Controls.Add(cmbCapacityFilter);
            Controls.Add(lblSearch);
            Controls.Add(txtSearch);
            Controls.Add(cmbResourceType);
            Controls.Add(label1);
            Controls.Add(textBox1);
            Controls.Add(button1);
            Controls.Add(dataGridView1);
            Name = "ResourcesForm";
            Text = "Resources Management";
            Load += Form1_Load;
            ((System.ComponentModel.ISupportInitialize)dataGridView1).EndInit();
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion

        private DataGridView dataGridView1;
        private Button button1;
        private TextBox textBox1;
        private Label label1;
        private ComboBox cmbResourceType;
        private TextBox txtSearch;
        private Label lblSearch;
        private ComboBox cmbCapacityFilter;
        private DateTimePicker dtpDateFilter;
        private Label label2;
        private Label Label3;
    }
}

using System;
using System.ComponentModel;
using System.Windows.Forms;

namespace UHF_RRU18_Tagging
{
    public partial class CheckOut : Form
    {
        private IContainer components = null;

        private Panel panelLeft;
        private Panel panelRight;

        private Label label1;
        private TextBox textBox1;
        private Button btnValidate;

        private Label label2;
        private TextBox textBox2;

        private Label label3;
        private TextBox textBox3;

        private Button button1;

        // --- NEW LABELS ---
        private Label lblUserName;
        private Label lblUserStatus;
        // -------------------

        // --- NEW GRID COLUMNS ---
        private DataGridView dataGridView1;
        private DataGridViewCheckBoxColumn colSelect;
        private DataGridViewTextBoxColumn colSerial;
        private DataGridViewTextBoxColumn colBookID;
        private DataGridViewTextBoxColumn colTitle;
        private DataGridViewTextBoxColumn colDueDate;
        private DataGridViewImageColumn colStatus;
        // ------------------------

        

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null)) components.Dispose();
            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            this.components = new Container();

            this.panelLeft = new Panel();
            this.panelRight = new Panel();

            // User ID
            this.label1 = new Label();
            this.textBox1 = new TextBox();

            // Validate button
            this.btnValidate = new Button();

            // Book ID
            this.label2 = new Label();
            this.textBox2 = new TextBox();

            // Transaction Date
            this.label3 = new Label();
            this.textBox3 = new TextBox();

            // Check Out button
            this.button1 = new Button();

            // Right‐side labels
            this.lblUserName = new Label();
            this.lblUserStatus = new Label();

            // DataGridView + columns
            this.dataGridView1 = new DataGridView();
            this.colSelect = new DataGridViewCheckBoxColumn();
            this.colSerial = new DataGridViewTextBoxColumn();
            this.colBookID = new DataGridViewTextBoxColumn();
            this.colTitle = new DataGridViewTextBoxColumn();
            this.colDueDate = new DataGridViewTextBoxColumn();
            this.colStatus = new DataGridViewImageColumn();

            // ===== panelLeft =====
            this.panelLeft.SuspendLayout();
            this.panelLeft.Dock = DockStyle.Left;
            this.panelLeft.Size = new System.Drawing.Size(360, 600);
            this.panelLeft.Padding = new Padding(10);

            // label1 (User ID)
            this.label1.AutoSize = true;
            this.label1.Location = new System.Drawing.Point(10, 10);
            this.label1.Text = "User ID:";

            // textBox1
            this.textBox1.Location = new System.Drawing.Point(10, 30);
            this.textBox1.Size = new System.Drawing.Size(320, 22);
            this.textBox1.KeyPress += new KeyPressEventHandler(this.textBox1_KeyPress_1);

            // btnValidate
            this.btnValidate.Location = new System.Drawing.Point(10, 60);
            this.btnValidate.Size = new System.Drawing.Size(120, 25);
            this.btnValidate.Text = "Validate";
            this.btnValidate.Click += new EventHandler(this.btnValidate_Click);

            // label2 (Book ID)
            this.label2.AutoSize = true;
            this.label2.Location = new System.Drawing.Point(10, 95);
            this.label2.Text = "Book ID:";

            // textBox2
            this.textBox2.Location = new System.Drawing.Point(10, 115);
            this.textBox2.Size = new System.Drawing.Size(320, 22);

            // label3 (Transaction Date)
            this.label3.AutoSize = true;
            this.label3.Location = new System.Drawing.Point(10, 155);
            this.label3.Text = "Transaction Date:";

            // textBox3
            this.textBox3.Location = new System.Drawing.Point(10, 175);
            this.textBox3.Size = new System.Drawing.Size(320, 22);

            // button1 (Check Out)
            //// … inside InitializeComponent(), after you set Location/Size/Text …
            //this.button1.Enabled = false;
            //this.button1.Click += new EventHandler(this.button1_Click);

            //this.button1.Location = new System.Drawing.Point(10, 225);
            //this.button1.Size = new System.Drawing.Size(120, 40);
            //this.button1.Text = "Check Out";
            //this.button1.Click += new EventHandler(this.button1_Click);

            // instantiate earlier...
            this.button1 = new System.Windows.Forms.Button();

            // set up all properties…
            this.button1.Location = new System.Drawing.Point(10, 225);
            this.button1.Size = new System.Drawing.Size(120, 40);
            this.button1.Text = "Check Out";

            // start disabled
            this.button1.Enabled = false;

            // wire the click handler exactly once
            this.button1.Click += new System.EventHandler(this.button1_Click);

            // finally add it to your panel
            this.panelLeft.Controls.Add(this.button1);

            // add controls to panelLeft in visual order
            this.panelLeft.Controls.Add(this.label1);
            this.panelLeft.Controls.Add(this.textBox1);
            this.panelLeft.Controls.Add(this.btnValidate);
            this.panelLeft.Controls.Add(this.label2);
            this.panelLeft.Controls.Add(this.textBox2);
            this.panelLeft.Controls.Add(this.label3);
            this.panelLeft.Controls.Add(this.textBox3);
            this.panelLeft.Controls.Add(this.button1);

            // ===== panelRight =====
            this.panelRight.SuspendLayout();
            this.panelRight.Dock = DockStyle.Fill;
            this.panelRight.Padding = new Padding(10);

            // lblUserName
            this.lblUserName.AutoSize = true;
            this.lblUserName.Dock = DockStyle.Top;
            this.lblUserName.Text = "User Name: ";

            // lblUserStatus
            this.lblUserStatus.AutoSize = true;
            this.lblUserStatus.Dock = DockStyle.Top;
            this.lblUserStatus.ForeColor = System.Drawing.Color.Red;
            this.lblUserStatus.Text = "Status: Invalid";

            // dataGridView1
            this.dataGridView1.Dock = DockStyle.Fill;
            this.dataGridView1.AllowUserToAddRows = false;
            this.dataGridView1.AllowUserToDeleteRows = false;
            this.dataGridView1.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            this.dataGridView1.Columns.AddRange(new DataGridViewColumn[]
            {
                this.colSelect,
                this.colSerial,
                this.colBookID,
                this.colTitle,
                this.colDueDate,
                this.colStatus
            });

            // colSelect
            this.colSelect.HeaderText = "";
            this.colSelect.Width = 30;
            this.colSelect.FalseValue = false;
            this.colSelect.TrueValue = true;

            // colSerial
            this.colSerial.HeaderText = "Serial No.";
            this.colSerial.Width = 80;

            // colBookID
            this.colBookID.HeaderText = "Book ID";
            this.colBookID.Width = 150;

            // colTitle
            this.colTitle.HeaderText = "Title";
            this.colTitle.Width = 300;

            // colDueDate
            this.colDueDate.HeaderText = "Due Date";
            this.colDueDate.Width = 120;

            // colStatus
            this.colStatus.HeaderText = "Result";
            this.colStatus.ImageLayout = DataGridViewImageCellLayout.Zoom;
            this.colStatus.Width = 40;

            // add controls to panelRight
            this.panelRight.Controls.Add(this.dataGridView1);
            this.panelRight.Controls.Add(this.lblUserStatus);
            this.panelRight.Controls.Add(this.lblUserName);

            // ===== form itself =====
            this.ClientSize = new System.Drawing.Size(1000, 600);
            this.Controls.Add(this.panelRight);
            this.Controls.Add(this.panelLeft);
            this.Text = "Check Out";
            this.Load += new EventHandler(this.Checkout_Load);

            // resume layouts
            this.dataGridView1.EndEdit();
            this.panelLeft.ResumeLayout(false);
            this.panelLeft.PerformLayout();
            this.panelRight.ResumeLayout(false);
            this.panelRight.PerformLayout();
            this.ResumeLayout(false);
        }

        // You'll need to implement these event‐handlers in your code‐behind:
        //private void textBox1_KeyPress_1(object sender, KeyPressEventArgs e)
        //{
        //    // your existing logic...
        //}

        //private void btnValidate_Click(object sender, EventArgs e)
        //{
        //    // your user‐ID validation logic...
        //}

        //private void button1_Click(object sender, EventArgs e)
        //{
        //    // your check‐out logic...
        //}

        //private void Checkout_Load(object sender, EventArgs e)
        //{
        //    // any startup initialization...
        //}
    }
}

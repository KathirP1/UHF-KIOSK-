
namespace UHF_RRU18_Tagging
{
    partial class Checklist
    {
        /// <summary>
        /// Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        /// Clean up any resources being used.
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
        /// Required method for Designer support - do not modify
        /// the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            this.components = new System.ComponentModel.Container();
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(Checklist));
            this.panel1 = new System.Windows.Forms.Panel();
            this.ComboBox_EPC1 = new System.Windows.Forms.ComboBox();
            this.textBox2 = new System.Windows.Forms.TextBox();
            this.textBoxEPC = new System.Windows.Forms.TextBox();
            this.textBox_Target = new System.Windows.Forms.TextBox();
            this.ComboBox_EPC2 = new System.Windows.Forms.TextBox();
            this.button1 = new System.Windows.Forms.Button();
            this.ListView1_EPC = new System.Windows.Forms.ListView();
            this.listViewCol_Number = ((System.Windows.Forms.ColumnHeader)(new System.Windows.Forms.ColumnHeader()));
            this.listViewCol_ID = ((System.Windows.Forms.ColumnHeader)(new System.Windows.Forms.ColumnHeader()));
            this.listViewCol_Length = ((System.Windows.Forms.ColumnHeader)(new System.Windows.Forms.ColumnHeader()));
            this.listViewCol_Times = ((System.Windows.Forms.ColumnHeader)(new System.Windows.Forms.ColumnHeader()));
            this.timer1 = new System.Windows.Forms.Timer(this.components);
            this.button2 = new System.Windows.Forms.Button();
            this.ComboBox_baud = new System.Windows.Forms.ComboBox();
            this.button3 = new System.Windows.Forms.Button();
            this.button4 = new System.Windows.Forms.Button();
            this.panel1.SuspendLayout();
            this.SuspendLayout();
            // 
            // panel1
            // 
            this.panel1.BackColor = System.Drawing.Color.White;
            this.panel1.BackgroundImage = ((System.Drawing.Image)(resources.GetObject("panel1.BackgroundImage")));
            this.panel1.Controls.Add(this.button4);
            this.panel1.Controls.Add(this.button3);
            this.panel1.Controls.Add(this.ComboBox_baud);
            this.panel1.Controls.Add(this.button2);
            this.panel1.Controls.Add(this.ComboBox_EPC1);
            this.panel1.Controls.Add(this.textBox2);
            this.panel1.Controls.Add(this.textBoxEPC);
            this.panel1.Controls.Add(this.textBox_Target);
            this.panel1.Controls.Add(this.ComboBox_EPC2);
            this.panel1.Controls.Add(this.button1);
            this.panel1.Controls.Add(this.ListView1_EPC);
            this.panel1.Location = new System.Drawing.Point(21, 18);
            this.panel1.Name = "panel1";
            this.panel1.Size = new System.Drawing.Size(1186, 693);
            this.panel1.TabIndex = 0;
            // 
            // ComboBox_EPC1
            // 
            this.ComboBox_EPC1.FormattingEnabled = true;
            this.ComboBox_EPC1.Location = new System.Drawing.Point(1049, 23);
            this.ComboBox_EPC1.Name = "ComboBox_EPC1";
            this.ComboBox_EPC1.Size = new System.Drawing.Size(121, 24);
            this.ComboBox_EPC1.TabIndex = 10;
            // 
            // textBox2
            // 
            this.textBox2.Location = new System.Drawing.Point(934, 25);
            this.textBox2.Name = "textBox2";
            this.textBox2.Size = new System.Drawing.Size(100, 22);
            this.textBox2.TabIndex = 9;
            // 
            // textBoxEPC
            // 
            this.textBoxEPC.Location = new System.Drawing.Point(828, 25);
            this.textBoxEPC.Name = "textBoxEPC";
            this.textBoxEPC.Size = new System.Drawing.Size(100, 22);
            this.textBoxEPC.TabIndex = 8;
            // 
            // textBox_Target
            // 
            this.textBox_Target.Location = new System.Drawing.Point(706, 25);
            this.textBox_Target.Name = "textBox_Target";
            this.textBox_Target.Size = new System.Drawing.Size(100, 22);
            this.textBox_Target.TabIndex = 7;
            // 
            // ComboBox_EPC2
            // 
            this.ComboBox_EPC2.Location = new System.Drawing.Point(456, 27);
            this.ComboBox_EPC2.Name = "ComboBox_EPC2";
            this.ComboBox_EPC2.Size = new System.Drawing.Size(100, 22);
            this.ComboBox_EPC2.TabIndex = 5;
            // 
            // button1
            // 
            this.button1.Location = new System.Drawing.Point(110, 23);
            this.button1.Name = "button1";
            this.button1.Size = new System.Drawing.Size(75, 23);
            this.button1.TabIndex = 4;
            this.button1.Text = "button1";
            this.button1.UseVisualStyleBackColor = true;
            this.button1.Click += new System.EventHandler(this.button1_Click);
            // 
            // ListView1_EPC
            // 
            this.ListView1_EPC.AccessibleRole = System.Windows.Forms.AccessibleRole.IpAddress;
            this.ListView1_EPC.AutoArrange = false;
            this.ListView1_EPC.BackColor = System.Drawing.SystemColors.ButtonHighlight;
            this.ListView1_EPC.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.ListView1_EPC.Columns.AddRange(new System.Windows.Forms.ColumnHeader[] {
            this.listViewCol_Number,
            this.listViewCol_ID,
            this.listViewCol_Length,
            this.listViewCol_Times});
            this.ListView1_EPC.Dock = System.Windows.Forms.DockStyle.Bottom;
            this.ListView1_EPC.FullRowSelect = true;
            this.ListView1_EPC.GridLines = true;
            this.ListView1_EPC.HideSelection = false;
            this.ListView1_EPC.Location = new System.Drawing.Point(0, 81);
            this.ListView1_EPC.Margin = new System.Windows.Forms.Padding(4);
            this.ListView1_EPC.Name = "ListView1_EPC";
            this.ListView1_EPC.Size = new System.Drawing.Size(1186, 612);
            this.ListView1_EPC.TabIndex = 3;
            this.ListView1_EPC.UseCompatibleStateImageBehavior = false;
            this.ListView1_EPC.View = System.Windows.Forms.View.Details;
            // 
            // listViewCol_Number
            // 
            this.listViewCol_Number.Text = "No.";
            this.listViewCol_Number.Width = 40;
            // 
            // listViewCol_ID
            // 
            this.listViewCol_ID.Text = "Barcode";
            this.listViewCol_ID.Width = 150;
            // 
            // listViewCol_Length
            // 
            this.listViewCol_Length.Text = "Call Number";
            this.listViewCol_Length.Width = 200;
            // 
            // listViewCol_Times
            // 
            this.listViewCol_Times.Text = "Title";
            this.listViewCol_Times.Width = 350;
            // 
            // timer1
            // 
            this.timer1.Interval = 500;
            this.timer1.Tick += new System.EventHandler(this.timer1_Tick);
            // 
            // button2
            // 
            this.button2.Location = new System.Drawing.Point(15, 23);
            this.button2.Name = "button2";
            this.button2.Size = new System.Drawing.Size(75, 23);
            this.button2.TabIndex = 11;
            this.button2.Text = "button2";
            this.button2.UseVisualStyleBackColor = true;
            this.button2.Click += new System.EventHandler(this.button2_Click);
            // 
            // ComboBox_baud
            // 
            this.ComboBox_baud.FormattingEnabled = true;
            this.ComboBox_baud.Items.AddRange(new object[] {
            "9600bps",
            "19200bps",
            "38400bps",
            "57600bps",
            "115200bps"});
            this.ComboBox_baud.Location = new System.Drawing.Point(579, 25);
            this.ComboBox_baud.Name = "ComboBox_baud";
            this.ComboBox_baud.Size = new System.Drawing.Size(121, 24);
            this.ComboBox_baud.TabIndex = 12;
            // 
            // button3
            // 
            this.button3.Location = new System.Drawing.Point(361, 25);
            this.button3.Name = "button3";
            this.button3.Size = new System.Drawing.Size(75, 23);
            this.button3.TabIndex = 13;
            this.button3.Text = "Clear";
            this.button3.UseVisualStyleBackColor = true;
            this.button3.Click += new System.EventHandler(this.button3_Click);
            // 
            // button4
            // 
            this.button4.Location = new System.Drawing.Point(203, 23);
            this.button4.Name = "button4";
            this.button4.Size = new System.Drawing.Size(75, 23);
            this.button4.TabIndex = 14;
            this.button4.Text = "Stop";
            this.button4.UseVisualStyleBackColor = true;
            this.button4.Click += new System.EventHandler(this.button4_Click);
            // 
            // Checklist
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(8F, 16F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(1228, 724);
            this.Controls.Add(this.panel1);
            this.Name = "Checklist";
            this.Text = "Checklist";
            this.FormClosing += new System.Windows.Forms.FormClosingEventHandler(this.Checklist_FormClosing);
            this.panel1.ResumeLayout(false);
            this.panel1.PerformLayout();
            this.ResumeLayout(false);

        }

        #endregion

        private System.Windows.Forms.Panel panel1;
        private System.Windows.Forms.ListView ListView1_EPC;
        private System.Windows.Forms.ColumnHeader listViewCol_Number;
        private System.Windows.Forms.ColumnHeader listViewCol_ID;
        private System.Windows.Forms.ColumnHeader listViewCol_Length;
        private System.Windows.Forms.ColumnHeader listViewCol_Times;
        private System.Windows.Forms.Timer timer1;
        private System.Windows.Forms.Button button1;
        private System.Windows.Forms.TextBox ComboBox_EPC2;
        private System.Windows.Forms.TextBox textBox_Target;
        private System.Windows.Forms.TextBox textBoxEPC;
        private System.Windows.Forms.TextBox textBox2;
        private System.Windows.Forms.ComboBox ComboBox_EPC1;
        private System.Windows.Forms.Button button2;
        private System.Windows.Forms.ComboBox ComboBox_baud;
        private System.Windows.Forms.Button button3;
        private System.Windows.Forms.Button button4;
    }
}
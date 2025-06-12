namespace UHF_RRU18_Tagging
{
    partial class Report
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
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(Report));
            System.Windows.Forms.DataGridViewCellStyle dataGridViewCellStyle1 = new System.Windows.Forms.DataGridViewCellStyle();
            System.Windows.Forms.DataGridViewCellStyle dataGridViewCellStyle2 = new System.Windows.Forms.DataGridViewCellStyle();
            System.Windows.Forms.DataGridViewCellStyle dataGridViewCellStyle3 = new System.Windows.Forms.DataGridViewCellStyle();
            this.Label5 = new System.Windows.Forms.Label();
            this.Label4 = new System.Windows.Forms.Label();
            this.scandateFrom = new System.Windows.Forms.DateTimePicker();
            this.Button2 = new System.Windows.Forms.Button();
            this.scandateto = new System.Windows.Forms.DateTimePicker();
            this.Label8 = new System.Windows.Forms.Label();
            this.Button6 = new System.Windows.Forms.Button();
            this.Shelf = new System.Windows.Forms.ComboBox();
            this.DataGridView1 = new System.Windows.Forms.DataGridView();
            this.Itemcode = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.ItemTitle = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.ItemIDRF = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.Tag_DateTime = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.ItemID = new System.Windows.Forms.TextBox();
            this.ShelfAge = new System.Windows.Forms.TextBox();
            this.Button1 = new System.Windows.Forms.Button();
            this.label1 = new System.Windows.Forms.Label();
            this.label2 = new System.Windows.Forms.Label();
            this.label3 = new System.Windows.Forms.Label();
            ((System.ComponentModel.ISupportInitialize)(this.DataGridView1)).BeginInit();
            this.SuspendLayout();
            // 
            // Label5
            // 
            this.Label5.AutoSize = true;
            this.Label5.Font = new System.Drawing.Font("Microsoft Sans Serif", 7.8F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.Label5.Location = new System.Drawing.Point(427, 73);
            this.Label5.Name = "Label5";
            this.Label5.Size = new System.Drawing.Size(26, 16);
            this.Label5.TabIndex = 52;
            this.Label5.Text = "To";
            // 
            // Label4
            // 
            this.Label4.AutoSize = true;
            this.Label4.Font = new System.Drawing.Font("Microsoft Sans Serif", 7.8F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.Label4.Location = new System.Drawing.Point(29, 74);
            this.Label4.Name = "Label4";
            this.Label4.Size = new System.Drawing.Size(42, 16);
            this.Label4.TabIndex = 51;
            this.Label4.Text = "From";
            // 
            // scandateFrom
            // 
            this.scandateFrom.Location = new System.Drawing.Point(89, 72);
            this.scandateFrom.Name = "scandateFrom";
            this.scandateFrom.Size = new System.Drawing.Size(248, 22);
            this.scandateFrom.TabIndex = 50;
            // 
            // Button2
            // 
            this.Button2.BackgroundImage = ((System.Drawing.Image)(resources.GetObject("Button2.BackgroundImage")));
            this.Button2.BackgroundImageLayout = System.Windows.Forms.ImageLayout.Center;
            this.Button2.Location = new System.Drawing.Point(1087, 73);
            this.Button2.Name = "Button2";
            this.Button2.Size = new System.Drawing.Size(53, 36);
            this.Button2.TabIndex = 49;
            this.Button2.UseVisualStyleBackColor = true;
            this.Button2.Visible = false;
            // 
            // scandateto
            // 
            this.scandateto.Location = new System.Drawing.Point(487, 72);
            this.scandateto.Name = "scandateto";
            this.scandateto.Size = new System.Drawing.Size(248, 22);
            this.scandateto.TabIndex = 48;
            // 
            // Label8
            // 
            this.Label8.AutoSize = true;
            this.Label8.Font = new System.Drawing.Font("Microsoft Sans Serif", 16.2F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.Label8.ForeColor = System.Drawing.Color.DodgerBlue;
            this.Label8.Location = new System.Drawing.Point(338, 20);
            this.Label8.Name = "Label8";
            this.Label8.Size = new System.Drawing.Size(312, 32);
            this.Label8.TabIndex = 45;
            this.Label8.Text = "Tagging Detail Report";
            // 
            // Button6
            // 
            this.Button6.BackColor = System.Drawing.Color.White;
            this.Button6.BackgroundImageLayout = System.Windows.Forms.ImageLayout.Center;
            this.Button6.Cursor = System.Windows.Forms.Cursors.Hand;
            this.Button6.FlatAppearance.BorderSize = 3;
            this.Button6.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.Button6.Image = ((System.Drawing.Image)(resources.GetObject("Button6.Image")));
            this.Button6.Location = new System.Drawing.Point(1297, 64);
            this.Button6.Margin = new System.Windows.Forms.Padding(4);
            this.Button6.Name = "Button6";
            this.Button6.Size = new System.Drawing.Size(62, 45);
            this.Button6.TabIndex = 35;
            this.Button6.TextAlign = System.Drawing.ContentAlignment.BottomCenter;
            this.Button6.UseVisualStyleBackColor = false;
            this.Button6.Click += new System.EventHandler(this.Button6_Click);
            // 
            // Shelf
            // 
            this.Shelf.FormattingEnabled = true;
            this.Shelf.Items.AddRange(new object[] {
            "All",
            "A001",
            "A002"});
            this.Shelf.Location = new System.Drawing.Point(1214, 75);
            this.Shelf.Name = "Shelf";
            this.Shelf.Size = new System.Drawing.Size(22, 24);
            this.Shelf.TabIndex = 42;
            this.Shelf.Visible = false;
            // 
            // DataGridView1
            // 
            this.DataGridView1.AllowUserToAddRows = false;
            this.DataGridView1.AllowUserToDeleteRows = false;
            dataGridViewCellStyle1.BackColor = System.Drawing.Color.Azure;
            this.DataGridView1.AlternatingRowsDefaultCellStyle = dataGridViewCellStyle1;
            this.DataGridView1.BackgroundColor = System.Drawing.Color.White;
            this.DataGridView1.ColumnHeadersBorderStyle = System.Windows.Forms.DataGridViewHeaderBorderStyle.Single;
            dataGridViewCellStyle2.Alignment = System.Windows.Forms.DataGridViewContentAlignment.MiddleLeft;
            dataGridViewCellStyle2.BackColor = System.Drawing.SystemColors.Control;
            dataGridViewCellStyle2.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.2F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            dataGridViewCellStyle2.ForeColor = System.Drawing.SystemColors.WindowText;
            dataGridViewCellStyle2.SelectionBackColor = System.Drawing.SystemColors.Highlight;
            dataGridViewCellStyle2.SelectionForeColor = System.Drawing.SystemColors.HighlightText;
            dataGridViewCellStyle2.WrapMode = System.Windows.Forms.DataGridViewTriState.True;
            this.DataGridView1.ColumnHeadersDefaultCellStyle = dataGridViewCellStyle2;
            this.DataGridView1.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            this.DataGridView1.Columns.AddRange(new System.Windows.Forms.DataGridViewColumn[] {
            this.Itemcode,
            this.ItemTitle,
            this.ItemIDRF,
            this.Tag_DateTime});
            this.DataGridView1.GridColor = System.Drawing.Color.Gray;
            this.DataGridView1.Location = new System.Drawing.Point(12, 130);
            this.DataGridView1.Name = "DataGridView1";
            this.DataGridView1.RowHeadersBorderStyle = System.Windows.Forms.DataGridViewHeaderBorderStyle.Single;
            dataGridViewCellStyle3.Alignment = System.Windows.Forms.DataGridViewContentAlignment.MiddleLeft;
            dataGridViewCellStyle3.BackColor = System.Drawing.SystemColors.MenuHighlight;
            dataGridViewCellStyle3.Font = new System.Drawing.Font("Microsoft Sans Serif", 7.8F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            dataGridViewCellStyle3.ForeColor = System.Drawing.Color.White;
            dataGridViewCellStyle3.SelectionBackColor = System.Drawing.SystemColors.Highlight;
            dataGridViewCellStyle3.SelectionForeColor = System.Drawing.SystemColors.HighlightText;
            dataGridViewCellStyle3.WrapMode = System.Windows.Forms.DataGridViewTriState.True;
            this.DataGridView1.RowHeadersDefaultCellStyle = dataGridViewCellStyle3;
            this.DataGridView1.RowHeadersWidth = 51;
            this.DataGridView1.RowTemplate.Height = 24;
            this.DataGridView1.RowTemplate.ReadOnly = true;
            this.DataGridView1.Size = new System.Drawing.Size(1356, 716);
            this.DataGridView1.TabIndex = 41;
            // 
            // Itemcode
            // 
            this.Itemcode.DataPropertyName = "Itemcode";
            this.Itemcode.HeaderText = "Itemcode";
            this.Itemcode.MinimumWidth = 6;
            this.Itemcode.Name = "Itemcode";
            this.Itemcode.Width = 125;
            // 
            // ItemTitle
            // 
            this.ItemTitle.DataPropertyName = "ItemTitle";
            this.ItemTitle.HeaderText = "ItemTitle";
            this.ItemTitle.MinimumWidth = 6;
            this.ItemTitle.Name = "ItemTitle";
            this.ItemTitle.Width = 450;
            // 
            // ItemIDRF
            // 
            this.ItemIDRF.DataPropertyName = "ItemIDRF";
            this.ItemIDRF.HeaderText = "TID";
            this.ItemIDRF.MinimumWidth = 6;
            this.ItemIDRF.Name = "ItemIDRF";
            this.ItemIDRF.Width = 180;
            // 
            // Tag_DateTime
            // 
            this.Tag_DateTime.DataPropertyName = "Tag_DateTime";
            this.Tag_DateTime.HeaderText = "Tagging_DateTime";
            this.Tag_DateTime.MinimumWidth = 6;
            this.Tag_DateTime.Name = "Tag_DateTime";
            this.Tag_DateTime.Width = 125;
            // 
            // ItemID
            // 
            this.ItemID.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.ItemID.Location = new System.Drawing.Point(1182, 72);
            this.ItemID.Name = "ItemID";
            this.ItemID.Size = new System.Drawing.Size(26, 22);
            this.ItemID.TabIndex = 40;
            this.ItemID.Visible = false;
            // 
            // ShelfAge
            // 
            this.ShelfAge.Location = new System.Drawing.Point(1158, 90);
            this.ShelfAge.Name = "ShelfAge";
            this.ShelfAge.Size = new System.Drawing.Size(19, 22);
            this.ShelfAge.TabIndex = 39;
            this.ShelfAge.Visible = false;
            // 
            // Button1
            // 
            this.Button1.BackgroundImage = ((System.Drawing.Image)(resources.GetObject("Button1.BackgroundImage")));
            this.Button1.BackgroundImageLayout = System.Windows.Forms.ImageLayout.Zoom;
            this.Button1.Cursor = System.Windows.Forms.Cursors.Hand;
            this.Button1.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.Button1.Location = new System.Drawing.Point(767, 72);
            this.Button1.Name = "Button1";
            this.Button1.Size = new System.Drawing.Size(31, 27);
            this.Button1.TabIndex = 36;
            this.Button1.Text = "...";
            this.Button1.UseVisualStyleBackColor = true;
            this.Button1.Click += new System.EventHandler(this.Button1_Click);
            // 
            // label1
            // 
            this.label1.AutoSize = true;
            this.label1.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.2F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.label1.Location = new System.Drawing.Point(859, 72);
            this.label1.Name = "label1";
            this.label1.Size = new System.Drawing.Size(93, 20);
            this.label1.TabIndex = 53;
            this.label1.Text = "Total Item";
            // 
            // label2
            // 
            this.label2.AutoSize = true;
            this.label2.Font = new System.Drawing.Font("Microsoft Sans Serif", 12F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.label2.Location = new System.Drawing.Point(969, 69);
            this.label2.Name = "label2";
            this.label2.Size = new System.Drawing.Size(24, 25);
            this.label2.TabIndex = 54;
            this.label2.Text = "0";
            // 
            // label3
            // 
            this.label3.AutoSize = true;
            this.label3.Location = new System.Drawing.Point(69, 111);
            this.label3.Name = "label3";
            this.label3.Size = new System.Drawing.Size(77, 16);
            this.label3.TabIndex = 55;
            this.label3.Text = "Click to Sort";
            // 
            // Report
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(8F, 16F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(1402, 932);
            this.Controls.Add(this.label3);
            this.Controls.Add(this.label2);
            this.Controls.Add(this.label1);
            this.Controls.Add(this.Label5);
            this.Controls.Add(this.Label4);
            this.Controls.Add(this.scandateFrom);
            this.Controls.Add(this.Button2);
            this.Controls.Add(this.scandateto);
            this.Controls.Add(this.Label8);
            this.Controls.Add(this.Button6);
            this.Controls.Add(this.Shelf);
            this.Controls.Add(this.DataGridView1);
            this.Controls.Add(this.ItemID);
            this.Controls.Add(this.ShelfAge);
            this.Controls.Add(this.Button1);
            this.Name = "Report";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            this.Text = "Report";
            ((System.ComponentModel.ISupportInitialize)(this.DataGridView1)).EndInit();
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        #endregion

        internal System.Windows.Forms.Label Label5;
        internal System.Windows.Forms.Label Label4;
        internal System.Windows.Forms.DateTimePicker scandateFrom;
        internal System.Windows.Forms.Button Button2;
        internal System.Windows.Forms.DateTimePicker scandateto;
        internal System.Windows.Forms.Label Label8;
        internal System.Windows.Forms.Button Button6;
        internal System.Windows.Forms.ComboBox Shelf;
        internal System.Windows.Forms.DataGridView DataGridView1;
        internal System.Windows.Forms.TextBox ItemID;
        internal System.Windows.Forms.TextBox ShelfAge;
        internal System.Windows.Forms.Button Button1;
        private System.Windows.Forms.Label label1;
        private System.Windows.Forms.Label label2;
        private System.Windows.Forms.DataGridViewTextBoxColumn Itemcode;
        private System.Windows.Forms.DataGridViewTextBoxColumn ItemTitle;
        private System.Windows.Forms.DataGridViewTextBoxColumn ItemIDRF;
        private System.Windows.Forms.DataGridViewTextBoxColumn Tag_DateTime;
        private System.Windows.Forms.Label label3;
    }
}
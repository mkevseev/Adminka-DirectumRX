namespace Админка_RX
{
    partial class ChangePropertyForm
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
            this.Таблица = new System.Windows.Forms.DataGridView();
            this.Изменить = new System.Windows.Forms.Button();
            this.toolStrip1 = new System.Windows.Forms.ToolStrip();
            this.toolStripLabel1 = new System.Windows.Forms.ToolStripLabel();
            this.Типы = new System.Windows.Forms.ToolStripComboBox();
            this.toolStripSeparator2 = new System.Windows.Forms.ToolStripSeparator();
            this.ИДЗаписи = new System.Windows.Forms.Label();
            this.label1 = new System.Windows.Forms.Label();
            ((System.ComponentModel.ISupportInitialize)(this.Таблица)).BeginInit();
            this.toolStrip1.SuspendLayout();
            this.SuspendLayout();
            // 
            // Таблица
            // 
            this.Таблица.AllowUserToAddRows = false;
            this.Таблица.AllowUserToDeleteRows = false;
            this.Таблица.Anchor = ((System.Windows.Forms.AnchorStyles)((((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom) 
            | System.Windows.Forms.AnchorStyles.Left) 
            | System.Windows.Forms.AnchorStyles.Right)));
            this.Таблица.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            this.Таблица.Location = new System.Drawing.Point(1, 25);
            this.Таблица.Name = "Таблица";
            this.Таблица.ReadOnly = true;
            this.Таблица.Size = new System.Drawing.Size(795, 574);
            this.Таблица.TabIndex = 0;
            this.Таблица.CellValueChanged += new System.Windows.Forms.DataGridViewCellEventHandler(this.Таблица_CellValueChanged);
            this.Таблица.MouseDown += new System.Windows.Forms.MouseEventHandler(this.Таблица_MouseDown);
            // 
            // Изменить
            // 
            this.Изменить.Anchor = System.Windows.Forms.AnchorStyles.Bottom;
            this.Изменить.Location = new System.Drawing.Point(321, 608);
            this.Изменить.Name = "Изменить";
            this.Изменить.Size = new System.Drawing.Size(153, 23);
            this.Изменить.TabIndex = 4;
            this.Изменить.Text = "Сохранить все изменения";
            this.Изменить.UseVisualStyleBackColor = true;
            this.Изменить.Click += new System.EventHandler(this.Изменить_Click);
            // 
            // toolStrip1
            // 
            this.toolStrip1.Items.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.toolStripLabel1,
            this.Типы,
            this.toolStripSeparator2});
            this.toolStrip1.Location = new System.Drawing.Point(0, 0);
            this.toolStrip1.Name = "toolStrip1";
            this.toolStrip1.Size = new System.Drawing.Size(796, 25);
            this.toolStrip1.TabIndex = 5;
            this.toolStrip1.Text = "toolStrip1";
            // 
            // toolStripLabel1
            // 
            this.toolStripLabel1.Name = "toolStripLabel1";
            this.toolStripLabel1.Size = new System.Drawing.Size(31, 22);
            this.toolStripLabel1.Text = "Тип:";
            // 
            // Типы
            // 
            this.Типы.Name = "Типы";
            this.Типы.Size = new System.Drawing.Size(121, 25);
            this.Типы.TextChanged += new System.EventHandler(this.Типы_TextChanged);
            // 
            // toolStripSeparator2
            // 
            this.toolStripSeparator2.Name = "toolStripSeparator2";
            this.toolStripSeparator2.Size = new System.Drawing.Size(6, 25);
            // 
            // ИДЗаписи
            // 
            this.ИДЗаписи.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left)));
            this.ИДЗаписи.AutoSize = true;
            this.ИДЗаписи.Location = new System.Drawing.Point(31, 613);
            this.ИДЗаписи.Name = "ИДЗаписи";
            this.ИДЗаписи.Size = new System.Drawing.Size(19, 13);
            this.ИДЗаписи.TabIndex = 2;
            this.ИДЗаписи.Text = "ид";
            // 
            // label1
            // 
            this.label1.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left)));
            this.label1.AutoSize = true;
            this.label1.Location = new System.Drawing.Point(7, 613);
            this.label1.Name = "label1";
            this.label1.Size = new System.Drawing.Size(27, 13);
            this.label1.TabIndex = 3;
            this.label1.Text = "ИД:";
            // 
            // ChangePropertyForm
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(796, 640);
            this.Controls.Add(this.toolStrip1);
            this.Controls.Add(this.Изменить);
            this.Controls.Add(this.label1);
            this.Controls.Add(this.ИДЗаписи);
            this.Controls.Add(this.Таблица);
            this.Name = "ChangePropertyForm";
            this.Text = "Изменение реквизитов";
            this.Load += new System.EventHandler(this.ChangePropertyForm_Load);
            ((System.ComponentModel.ISupportInitialize)(this.Таблица)).EndInit();
            this.toolStrip1.ResumeLayout(false);
            this.toolStrip1.PerformLayout();
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        #endregion

        private System.Windows.Forms.DataGridView Таблица;
        private System.Windows.Forms.Button Изменить;
        private System.Windows.Forms.ToolStrip toolStrip1;
        private System.Windows.Forms.ToolStripLabel toolStripLabel1;
        public System.Windows.Forms.Label ИДЗаписи;
        private System.Windows.Forms.Label label1;
        private System.Windows.Forms.ToolStripSeparator toolStripSeparator2;
        public System.Windows.Forms.ToolStripComboBox Типы;
    }
}
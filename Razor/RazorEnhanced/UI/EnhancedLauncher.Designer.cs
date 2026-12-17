namespace RazorEnhanced.UI
{
    partial class EnhancedLauncher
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
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(EnhancedLauncher));
            this.label1 = new System.Windows.Forms.Label();
            this.groupBox1 = new System.Windows.Forms.GroupBox();
            this.removeShard = new System.Windows.Forms.Button();
            this.addShard = new System.Windows.Forms.Button();
            this.shardlistCombobox = new System.Windows.Forms.ComboBox();
            this.groupBox2 = new System.Windows.Forms.GroupBox();
            this.cuoPathClick = new System.Windows.Forms.Button();
            this.cuoClientLabel = new System.Windows.Forms.Label();
            this.label4 = new System.Windows.Forms.Label();
            this.osiEnc = new System.Windows.Forms.CheckBox();
            this.patchEnc = new System.Windows.Forms.CheckBox();
            this.portLabel = new System.Windows.Forms.TextBox();
            this.label7 = new System.Windows.Forms.Label();
            this.hostLabel = new System.Windows.Forms.TextBox();
            this.label6 = new System.Windows.Forms.Label();
            this.button1 = new System.Windows.Forms.Button();
            this.clientFolderLabel = new System.Windows.Forms.Label();
            this.label5 = new System.Windows.Forms.Label();
            this.quit = new System.Windows.Forms.Button();
            this.launch = new System.Windows.Forms.Button();
            this.m_Tip = new System.Windows.Forms.ToolTip(this.components);
            this.groupBox1.SuspendLayout();
            this.groupBox2.SuspendLayout();
            this.SuspendLayout();
            // 
            // label1
            // 
            this.label1.AutoSize = true;
            this.label1.Location = new System.Drawing.Point(7, 26);
            this.label1.Name = "label1";
            this.label1.Size = new System.Drawing.Size(39, 14);
            this.label1.TabIndex = 0;
            this.label1.Text = "Shard:";
            // 
            // groupBox1
            // 
            this.groupBox1.Controls.Add(this.removeShard);
            this.groupBox1.Controls.Add(this.addShard);
            this.groupBox1.Controls.Add(this.shardlistCombobox);
            this.groupBox1.Controls.Add(this.label1);
            this.groupBox1.Location = new System.Drawing.Point(12, 13);
            this.groupBox1.Name = "groupBox1";
            this.groupBox1.Size = new System.Drawing.Size(373, 55);
            this.groupBox1.TabIndex = 2;
            this.groupBox1.TabStop = false;
            this.groupBox1.Text = "Shard Selection";
            // 
            // removeShard
            // 
            this.removeShard.Location = new System.Drawing.Point(307, 20);
            this.removeShard.Name = "removeShard";
            this.removeShard.Size = new System.Drawing.Size(60, 23);
            this.removeShard.TabIndex = 3;
            this.removeShard.Text = "Remove";
            this.removeShard.UseVisualStyleBackColor = true;
            this.removeShard.Click += new System.EventHandler(this.RazorButton2_Click);
            // 
            // addShard
            // 
            this.addShard.Location = new System.Drawing.Point(242, 20);
            this.addShard.Name = "addShard";
            this.addShard.Size = new System.Drawing.Size(60, 23);
            this.addShard.TabIndex = 2;
            this.addShard.Text = "Add";
            this.addShard.UseVisualStyleBackColor = true;
            this.addShard.Click += new System.EventHandler(this.RazorButton1_Click);
            // 
            // shardlistCombobox
            // 
            this.shardlistCombobox.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.shardlistCombobox.FormattingEnabled = true;
            this.shardlistCombobox.Location = new System.Drawing.Point(51, 20);
            this.shardlistCombobox.Name = "shardlistCombobox";
            this.shardlistCombobox.Size = new System.Drawing.Size(185, 22);
            this.shardlistCombobox.TabIndex = 1;
            this.shardlistCombobox.SelectedIndexChanged += new System.EventHandler(this.ShardlistCombobox_SelectedIndexChanged);
            // 
            // groupBox2
            // 
            this.groupBox2.Controls.Add(this.cuoPathClick);
            this.groupBox2.Controls.Add(this.cuoClientLabel);
            this.groupBox2.Controls.Add(this.label4);
            this.groupBox2.Controls.Add(this.osiEnc);
            this.groupBox2.Controls.Add(this.patchEnc);
            this.groupBox2.Controls.Add(this.portLabel);
            this.groupBox2.Controls.Add(this.label7);
            this.groupBox2.Controls.Add(this.hostLabel);
            this.groupBox2.Controls.Add(this.label6);
            this.groupBox2.Controls.Add(this.button1);
            this.groupBox2.Controls.Add(this.clientFolderLabel);
            this.groupBox2.Controls.Add(this.label5);
            this.groupBox2.Location = new System.Drawing.Point(12, 74);
            this.groupBox2.Name = "groupBox2";
            this.groupBox2.Size = new System.Drawing.Size(373, 140);
            this.groupBox2.TabIndex = 3;
            this.groupBox2.TabStop = false;
            this.groupBox2.Text = "Shard Config";
            // 
            // cuoPathClick
            // 
            this.cuoPathClick.BackgroundImage = global::Assistant.Properties.Resources.document_open_7;
            this.cuoPathClick.BackgroundImageLayout = System.Windows.Forms.ImageLayout.Center;
            this.cuoPathClick.Location = new System.Drawing.Point(6, 49);
            this.cuoPathClick.Name = "cuoPathClick";
            this.cuoPathClick.Size = new System.Drawing.Size(20, 22);
            this.cuoPathClick.TabIndex = 30;
            this.cuoPathClick.UseVisualStyleBackColor = true;
            this.cuoPathClick.Click += new System.EventHandler(this.CuoClient_Click);
            // 
            // cuoClientLabel
            // 
            this.cuoClientLabel.ForeColor = System.Drawing.Color.SteelBlue;
            this.cuoClientLabel.Location = new System.Drawing.Point(118, 53);
            this.cuoClientLabel.Name = "cuoClientLabel";
            this.cuoClientLabel.Size = new System.Drawing.Size(249, 14);
            this.cuoClientLabel.TabIndex = 32;
            this.cuoClientLabel.Text = "Not Set";
            this.cuoClientLabel.Click += new System.EventHandler(this.CuoClient_Click);
            // 
            // label4
            // 
            this.label4.AutoSize = true;
            this.label4.Location = new System.Drawing.Point(32, 53);
            this.label4.Name = "label4";
            this.label4.Size = new System.Drawing.Size(61, 14);
            this.label4.TabIndex = 31;
            this.label4.Text = "ClassicUO:";
            // 
            // osiEnc
            // 
            this.osiEnc.Location = new System.Drawing.Point(217, 109);
            this.osiEnc.Name = "osiEnc";
            this.osiEnc.Size = new System.Drawing.Size(140, 24);
            this.osiEnc.TabIndex = 51;
            this.osiEnc.Text = "Use OSI Encryption";
            this.osiEnc.CheckedChanged += new System.EventHandler(this.OsiEnc_CheckedChanged);
            // 
            // patchEnc
            // 
            this.patchEnc.BackColor = System.Drawing.SystemColors.Control;
            this.patchEnc.Location = new System.Drawing.Point(15, 108);
            this.patchEnc.Name = "patchEnc";
            this.patchEnc.Size = new System.Drawing.Size(140, 24);
            this.patchEnc.TabIndex = 50;
            this.patchEnc.Text = "Patch client encryption";
            this.patchEnc.UseVisualStyleBackColor = false;
            this.patchEnc.CheckedChanged += new System.EventHandler(this.PatchEncy_CheckedChanged);
            // 
            // portLabel
            // 
            this.portLabel.Anchor = ((System.Windows.Forms.AnchorStyles)((((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom) 
            | System.Windows.Forms.AnchorStyles.Left) 
            | System.Windows.Forms.AnchorStyles.Right)));
            this.portLabel.BackColor = System.Drawing.Color.White;
            this.portLabel.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.portLabel.Location = new System.Drawing.Point(333, 83);
            this.portLabel.Name = "portLabel";
            this.portLabel.Size = new System.Drawing.Size(35, 20);
            this.portLabel.TabIndex = 43;
            this.portLabel.Text = "2593";
            this.portLabel.Leave += new System.EventHandler(this.ServerportT_TextChanged);
            // 
            // label7
            // 
            this.label7.AutoSize = true;
            this.label7.Location = new System.Drawing.Point(299, 83);
            this.label7.Name = "label7";
            this.label7.Size = new System.Drawing.Size(29, 14);
            this.label7.TabIndex = 42;
            this.label7.Text = "Port:";
            // 
            // hostLabel
            // 
            this.hostLabel.Anchor = ((System.Windows.Forms.AnchorStyles)((((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom) 
            | System.Windows.Forms.AnchorStyles.Left) 
            | System.Windows.Forms.AnchorStyles.Right)));
            this.hostLabel.BackColor = System.Drawing.Color.White;
            this.hostLabel.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.hostLabel.Location = new System.Drawing.Point(95, 83);
            this.hostLabel.Name = "hostLabel";
            this.hostLabel.Size = new System.Drawing.Size(200, 20);
            this.hostLabel.TabIndex = 41;
            this.hostLabel.Leave += new System.EventHandler(this.ServeraddressT_TextChanged);
            // 
            // label6
            // 
            this.label6.AutoSize = true;
            this.label6.Location = new System.Drawing.Point(7, 85);
            this.label6.Name = "label6";
            this.label6.Size = new System.Drawing.Size(87, 14);
            this.label6.TabIndex = 40;
            this.label6.Text = "Server Address:";
            // 
            // button1
            // 
            this.button1.BackgroundImage = global::Assistant.Properties.Resources.document_open_7;
            this.button1.BackgroundImageLayout = System.Windows.Forms.ImageLayout.Center;
            this.button1.Location = new System.Drawing.Point(6, 20);
            this.button1.Name = "button1";
            this.button1.Size = new System.Drawing.Size(20, 22);
            this.button1.TabIndex = 20;
            this.button1.UseVisualStyleBackColor = true;
            this.button1.Click += new System.EventHandler(this.Button1_Click);
            // 
            // clientFolderLabel
            // 
            this.clientFolderLabel.ForeColor = System.Drawing.Color.SteelBlue;
            this.clientFolderLabel.Location = new System.Drawing.Point(118, 24);
            this.clientFolderLabel.Name = "clientFolderLabel";
            this.clientFolderLabel.Size = new System.Drawing.Size(249, 14);
            this.clientFolderLabel.TabIndex = 22;
            this.clientFolderLabel.Text = "Not Set";
            this.clientFolderLabel.Click += new System.EventHandler(this.Button1_Click);
            // 
            // label5
            // 
            this.label5.AutoSize = true;
            this.label5.Location = new System.Drawing.Point(32, 24);
            this.label5.Name = "label5";
            this.label5.Size = new System.Drawing.Size(61, 14);
            this.label5.TabIndex = 21;
            this.label5.Text = "UO Folder:";
            // 
            // quit
            // 
            this.quit.DialogResult = System.Windows.Forms.DialogResult.Cancel;
            this.quit.Location = new System.Drawing.Point(295, 224);
            this.quit.Name = "quit";
            this.quit.Size = new System.Drawing.Size(84, 23);
            this.quit.TabIndex = 103;
            this.quit.Text = "Exit";
            this.quit.Click += new System.EventHandler(this.Quit_Click);
            // 
            // launch
            // 
            this.launch.DialogResult = System.Windows.Forms.DialogResult.OK;
            this.launch.Enabled = false;
            this.launch.Location = new System.Drawing.Point(27, 224);
            this.launch.Name = "launch";
            this.launch.Size = new System.Drawing.Size(140, 23);
            this.launch.TabIndex = 100;
            this.launch.Text = "Launch ClassicUO";
            this.launch.Click += new System.EventHandler(this.Launch_Click);
            // 
            // EnhancedLauncher
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 14F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(397, 259);
            this.Controls.Add(this.quit);
            this.Controls.Add(this.launch);
            this.Controls.Add(this.groupBox2);
            this.Controls.Add(this.groupBox1);
            this.Font = new System.Drawing.Font("Arial", 8F);
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog;
            this.Icon = ((System.Drawing.Icon)(resources.GetObject("$this.Icon")));
            this.Name = "EnhancedLauncher";
            this.Text = "Razor Enhanced Launcher";
            this.Load += new System.EventHandler(this.EnhancedLauncher_Load);
            this.groupBox1.ResumeLayout(false);
            this.groupBox1.PerformLayout();
            this.groupBox2.ResumeLayout(false);
            this.groupBox2.PerformLayout();
            this.ResumeLayout(false);

        }

        #endregion
        internal System.Windows.Forms.ToolTip m_Tip;
        private System.Windows.Forms.Label label1;
        private System.Windows.Forms.GroupBox groupBox1;
        private System.Windows.Forms.Button removeShard;
        private System.Windows.Forms.Button addShard;
        private System.Windows.Forms.Label clientFolderLabel;
        private System.Windows.Forms.Label label5;
        private System.Windows.Forms.TextBox portLabel;
        private System.Windows.Forms.Label label7;
        private System.Windows.Forms.TextBox hostLabel;
        private System.Windows.Forms.Label label6;
        private System.Windows.Forms.CheckBox osiEnc;
        private System.Windows.Forms.CheckBox patchEnc;
        private System.Windows.Forms.Button quit;
        private System.Windows.Forms.Button launch;
        private System.Windows.Forms.GroupBox groupBox2;
        public System.Windows.Forms.ComboBox shardlistCombobox;
        private System.Windows.Forms.Button cuoPathClick;
        private System.Windows.Forms.Label cuoClientLabel;
        private System.Windows.Forms.Label label4;
        private System.Windows.Forms.Button button1;
    }
}

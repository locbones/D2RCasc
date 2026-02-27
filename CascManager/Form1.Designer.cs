namespace CascManager
{
    partial class Form1
    {
        private System.ComponentModel.IContainer components = null;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
                _storage?.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        private void InitializeComponent()
        {
            panelTop = new Panel();
            btnOpen = new Button();
            btnBrowse = new Button();
            txtStoragePath = new TextBox();
            lblStorage = new Label();
            splitMain = new SplitContainer();
            treeFiles = new TreeView();
            panelDetails = new Panel();
            lblSettings = new Label();
            panelSettings = new Panel();
            chkDarkMode = new CheckBox();
            chkAutoLoadLastPath = new CheckBox();
            chkResumeFromLastPath = new CheckBox();
            panelDivider = new Panel();
            lblDetailsHeader = new Label();
            btnExtractChecked = new Button();
            btnExtractAll = new Button();
            lblDetails = new Label();
            txtFilter = new TextBox();
            lblFilter = new Label();
            statusStrip = new StatusStrip();
            statusLabel = new ToolStripStatusLabel();
            panelTop.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)splitMain).BeginInit();
            splitMain.Panel1.SuspendLayout();
            splitMain.Panel2.SuspendLayout();
            splitMain.SuspendLayout();
            panelDetails.SuspendLayout();
            panelSettings.SuspendLayout();
            statusStrip.SuspendLayout();
            SuspendLayout();
            //
            // panelTop
            //
            panelTop.BackColor = Color.FromArgb(250, 250, 252);
            panelTop.Controls.Add(btnOpen);
            panelTop.Controls.Add(btnBrowse);
            panelTop.Controls.Add(txtStoragePath);
            panelTop.Controls.Add(lblStorage);
            panelTop.Dock = DockStyle.Top;
            panelTop.Padding = new Padding(12, 10, 12, 10);
            panelTop.Size = new Size(984, 52);
            panelTop.TabIndex = 0;
            //
            // lblStorage
            //
            lblStorage.AutoSize = true;
            lblStorage.Location = new Point(12, 16);
            lblStorage.Name = "lblStorage";
            lblStorage.Size = new Size(78, 15);
            lblStorage.TabIndex = 0;
            lblStorage.Text = "CASC storage:";
            //
            // txtStoragePath
            //
            txtStoragePath.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            txtStoragePath.Location = new Point(96, 13);
            txtStoragePath.Name = "txtStoragePath";
            txtStoragePath.PlaceholderText = "e.g. C:\\Program Files (x86)\\Diablo II Resurrected";
            txtStoragePath.Size = new Size(668, 23);
            txtStoragePath.TabIndex = 1;
            txtStoragePath.Text = "C:\\Program Files (x86)\\Diablo II Resurrected";
            //
            // btnBrowse
            //
            btnBrowse.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnBrowse.FlatStyle = FlatStyle.Flat;
            btnBrowse.Location = new Point(770, 12);
            btnBrowse.Name = "btnBrowse";
            btnBrowse.Size = new Size(92, 26);
            btnBrowse.TabIndex = 2;
            btnBrowse.Text = "Browse...";
            btnBrowse.UseVisualStyleBackColor = true;
            btnBrowse.Click += BtnBrowse_Click;
            //
            // btnOpen
            //
            btnOpen.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnOpen.FlatStyle = FlatStyle.Flat;
            btnOpen.Location = new Point(868, 12);
            btnOpen.Name = "btnOpen";
            btnOpen.Size = new Size(104, 26);
            btnOpen.TabIndex = 3;
            btnOpen.Text = "Open storage";
            btnOpen.UseVisualStyleBackColor = true;
            btnOpen.Click += BtnOpen_Click;
            //
            // splitMain
            //
            splitMain.Dock = DockStyle.Fill;
            splitMain.FixedPanel = FixedPanel.Panel2;
            splitMain.Location = new Point(0, 52);
            splitMain.Name = "splitMain";
            //
            // splitMain.Panel1
            //
            splitMain.Panel1.Controls.Add(txtFilter);
            splitMain.Panel1.Controls.Add(lblFilter);
            splitMain.Panel1.Controls.Add(treeFiles);
            splitMain.Panel1.Padding = new Padding(8);
            //
            // splitMain.Panel2
            //
            splitMain.Panel2.Controls.Add(panelDetails);
            splitMain.Panel2.Padding = new Padding(8);
            splitMain.Panel2MinSize = 180;
            splitMain.Size = new Size(984, 389);
            splitMain.SplitterDistance = 720;
            splitMain.TabIndex = 1;
            //
            // lblFilter
            //
            lblFilter.AutoSize = true;
            lblFilter.Location = new Point(8, 8);
            lblFilter.Name = "lblFilter";
            lblFilter.Size = new Size(34, 15);
            lblFilter.TabIndex = 0;
            lblFilter.Text = "Filter:";
            //
            // txtFilter
            //
            txtFilter.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            txtFilter.Location = new Point(48, 5);
            txtFilter.Name = "txtFilter";
            txtFilter.PlaceholderText = ".txt or .json or hand_axe.sprite -- etc";
            txtFilter.Size = new Size(664, 23);
            txtFilter.TabIndex = 1;
            txtFilter.TextChanged += TxtFilter_TextChanged;
            //
            // treeFiles
            //
            treeFiles.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            treeFiles.BorderStyle = BorderStyle.None;
            treeFiles.FullRowSelect = true;
            treeFiles.HideSelection = false;
            treeFiles.Location = new Point(8, 34);
            treeFiles.Name = "treeFiles";
            treeFiles.Size = new Size(704, 347);
            treeFiles.TabIndex = 2;
            treeFiles.ShowLines = true;
            treeFiles.ShowRootLines = true;
            treeFiles.AfterSelect += TreeFiles_AfterSelect;
            treeFiles.DoubleClick += TreeFiles_DoubleClick;
            treeFiles.MouseDown += TreeFiles_MouseDown;
            treeFiles.MouseMove += TreeFiles_MouseMove;
            treeFiles.MouseUp += TreeFiles_MouseUp;
            //
            // panelDetails
            //
            panelDetails.Controls.Add(lblDetails);
            panelDetails.Controls.Add(lblDetailsHeader);
            panelDetails.Controls.Add(panelDivider);
            panelDetails.Controls.Add(panelSettings);
            panelDetails.Controls.Add(btnExtractAll);
            panelDetails.Controls.Add(btnExtractChecked);
            panelDetails.Dock = DockStyle.Fill;
            panelDetails.Location = new Point(8, 8);
            panelDetails.Name = "panelDetails";
            panelDetails.Size = new Size(248, 373);
            panelDetails.TabIndex = 0;
            //
            // panelSettings
            //
            panelSettings.Controls.Add(lblSettings);
            panelSettings.Controls.Add(chkDarkMode);
            panelSettings.Controls.Add(chkAutoLoadLastPath);
            panelSettings.Controls.Add(chkResumeFromLastPath);
            panelSettings.Dock = DockStyle.Top;
            panelSettings.Location = new Point(0, 0);
            panelSettings.Name = "panelSettings";
            panelSettings.Padding = new Padding(0, 0, 0, 8);
            panelSettings.Size = new Size(248, 118);
            panelSettings.TabIndex = 5;
            //
            // lblSettings
            //
            lblSettings.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            lblSettings.Location = new Point(0, 0);
            lblSettings.Name = "lblSettings";
            lblSettings.Size = new Size(248, 22);
            lblSettings.TabIndex = 4;
            lblSettings.Text = "Settings";
            //
            // chkAutoLoadLastPath
            //
            chkAutoLoadLastPath.AutoSize = true;
            chkAutoLoadLastPath.Location = new Point(0, 24);
            chkAutoLoadLastPath.Name = "chkAutoLoadLastPath";
            chkAutoLoadLastPath.Size = new Size(248, 19);
            chkAutoLoadLastPath.TabIndex = 0;
            chkAutoLoadLastPath.Text = "Auto-load last CASC directory";
            chkAutoLoadLastPath.UseVisualStyleBackColor = true;
            chkAutoLoadLastPath.CheckedChanged += Settings_CheckedChanged;
            //
            // chkResumeFromLastPath
            //
            chkResumeFromLastPath.AutoSize = true;
            chkResumeFromLastPath.Location = new Point(0, 48);
            chkResumeFromLastPath.Name = "chkResumeFromLastPath";
            chkResumeFromLastPath.Size = new Size(248, 19);
            chkResumeFromLastPath.TabIndex = 1;
            chkResumeFromLastPath.Text = "Resume last CASC session";
            chkResumeFromLastPath.UseVisualStyleBackColor = true;
            chkResumeFromLastPath.CheckedChanged += Settings_CheckedChanged;
            //
            // chkDarkMode
            //
            chkDarkMode.AutoSize = true;
            chkDarkMode.Location = new Point(0, 72);
            chkDarkMode.Name = "chkDarkMode";
            chkDarkMode.Size = new Size(248, 19);
            chkDarkMode.TabIndex = 2;
            chkDarkMode.Text = "Dark mode";
            chkDarkMode.UseVisualStyleBackColor = true;
            chkDarkMode.CheckedChanged += Settings_CheckedChanged;
            //
            // panelDivider
            //
            panelDivider.BackColor = SystemColors.ControlDark;
            panelDivider.Dock = DockStyle.Top;
            panelDivider.Location = new Point(0, 118);
            panelDivider.Name = "panelDivider";
            panelDivider.Size = new Size(248, 2);
            panelDivider.TabIndex = 6;
            //
            // lblDetailsHeader
            //
            lblDetailsHeader.Dock = DockStyle.Top;
            lblDetailsHeader.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            lblDetailsHeader.Location = new Point(0, 24);
            lblDetailsHeader.Padding = new Padding(0, 5, 0, 0);
            lblDetailsHeader.Name = "lblDetailsHeader";
            lblDetailsHeader.Size = new Size(248, 22);
            lblDetailsHeader.TabIndex = 7;
            lblDetailsHeader.Text = "Details";
            //
            // lblDetails
            //
            lblDetails.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            lblDetails.Location = new Point(0, 144);
            lblDetails.Name = "lblDetails";
            lblDetails.Size = new Size(248, 120);
            lblDetails.TabIndex = 0;
            lblDetails.Text = "Select a file to view details and extract.";
            lblDetails.AutoSize = false;
            //
            // btnExtractChecked
            //
            btnExtractChecked.Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            btnExtractChecked.Enabled = false;
            btnExtractChecked.FlatStyle = FlatStyle.Flat;
            btnExtractChecked.Location = new Point(0, 306);
            btnExtractChecked.Name = "btnExtractChecked";
            btnExtractChecked.Size = new Size(248, 32);
            btnExtractChecked.TabIndex = 2;
            btnExtractChecked.Text = "Extract selected folder(s) or file(s)";
            btnExtractChecked.UseVisualStyleBackColor = true;
            btnExtractChecked.Click += BtnExtractChecked_Click;
            //
            // btnExtractAll
            //
            btnExtractAll.Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            btnExtractAll.Enabled = false;
            btnExtractAll.FlatStyle = FlatStyle.Flat;
            btnExtractAll.Location = new Point(0, 274);
            btnExtractAll.Name = "btnExtractAll";
            btnExtractAll.Size = new Size(248, 32);
            btnExtractAll.TabIndex = 3;
            btnExtractAll.Text = "Extract all available CASC files";
            btnExtractAll.UseVisualStyleBackColor = true;
            btnExtractAll.Click += BtnExtractAll_Click;
            //
            // statusStrip
            //
            statusStrip.Items.AddRange(new ToolStripItem[] { statusLabel });
            statusStrip.Location = new Point(0, 441);
            statusStrip.Name = "statusStrip";
            statusStrip.Size = new Size(984, 22);
            statusStrip.TabIndex = 2;
            //
            // statusLabel
            //
            statusLabel.Name = "statusLabel";
            statusLabel.Size = new Size(968, 17);
            statusLabel.Spring = true;
            statusLabel.Text = "Ready.";
            statusLabel.TextAlign = ContentAlignment.MiddleLeft;
            //
            // Form1
            //
            AutoScaleDimensions = new SizeF(7F, 15F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(984, 463);
            Controls.Add(splitMain);
            Controls.Add(panelTop);
            Controls.Add(statusStrip);
            MinimumSize = new Size(700, 400);
            Name = "Form1";
            StartPosition = FormStartPosition.CenterScreen;
            Text = "D2RCasc v1.0";
            Font = new Font("Segoe UI", 9F, FontStyle.Regular);
            panelTop.ResumeLayout(false);
            panelTop.PerformLayout();
            splitMain.Panel1.ResumeLayout(false);
            splitMain.Panel1.PerformLayout();
            splitMain.Panel2.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)splitMain).EndInit();
            splitMain.ResumeLayout(false);
            panelDetails.ResumeLayout(false);
            panelSettings.ResumeLayout(false);
            panelSettings.PerformLayout();
            statusStrip.ResumeLayout(false);
            statusStrip.PerformLayout();
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion

        private Panel panelTop;
        private Label lblStorage;
        private TextBox txtStoragePath;
        private Button btnBrowse;
        private Button btnOpen;
        private SplitContainer splitMain;
        private TreeView treeFiles;
        private Panel panelDetails;
        private Label lblSettings;
        private Panel panelSettings;
        private CheckBox chkDarkMode;
        private CheckBox chkAutoLoadLastPath;
        private CheckBox chkResumeFromLastPath;
        private Panel panelDivider;
        private Label lblDetailsHeader;
        private Label lblDetails;
        private Button btnExtractChecked;
        private Button btnExtractAll;
        private TextBox txtFilter;
        private Label lblFilter;
        private StatusStrip statusStrip;
        private ToolStripStatusLabel statusLabel;
    }
}

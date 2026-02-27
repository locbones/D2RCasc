namespace CascManager
{
    public sealed class ExtractProgressForm : Form
    {
        private readonly ProgressBar _progressBar;
        private readonly Label _lblStatus;
        private readonly TextBox _txtCurrentFile;
        private readonly Button _btnCancel;

        public bool IsCancelled { get; private set; }

        public ExtractProgressForm(int totalFiles)
        {
            Text = "Extracting files";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterParent;
            Size = new Size(520, 230);
            Padding = new Padding(12);

            _lblStatus = new Label
            {
                AutoSize = true,
                Location = new Point(12, 12),
                Text = $"0 of {totalFiles:N0} files"
            };

            _progressBar = new ProgressBar
            {
                Location = new Point(12, 36),
                Size = new Size(480, 23),
                Minimum = 0,
                Maximum = totalFiles > 0 ? totalFiles : 1,
                Value = 0,
                Style = ProgressBarStyle.Continuous
            };

            var lblFile = new Label
            {
                AutoSize = true,
                Location = new Point(12, 68),
                Text = "Current file:"
            };

            _txtCurrentFile = new TextBox
            {
                Location = new Point(12, 86),
                Size = new Size(480, 70),
                Multiline = true,
                ReadOnly = true,
                ScrollBars = ScrollBars.None,
                WordWrap = true,
                BorderStyle = BorderStyle.FixedSingle,
                BackColor = SystemColors.Window,
                Font = new Font("Consolas", 8.25f)
            };

            _btnCancel = new Button
            {
                Text = "Cancel",
                Size = new Size(80, 26),
                Location = new Point(412, 168),
                Anchor = AnchorStyles.Bottom | AnchorStyles.Right
            };
            _btnCancel.Click += (_, _) =>
            {
                IsCancelled = true;
                _btnCancel.Enabled = false;
            };

            Controls.Add(_lblStatus);
            Controls.Add(_progressBar);
            Controls.Add(lblFile);
            Controls.Add(_txtCurrentFile);
            Controls.Add(_btnCancel);

            ApplyTheme(AppSettings.DarkMode);
        }

        private void ApplyTheme(bool dark)
        {
            Color backForm, backPanel, foreMain, foreMuted, barBack;

            if (dark)
            {
                backForm = Color.FromArgb(37, 37, 38);
                backPanel = Color.FromArgb(30, 30, 30);
                foreMain = Color.Gainsboro;
                foreMuted = Color.Silver;
                barBack = Color.FromArgb(63, 63, 70);
            }
            else
            {
                backForm = SystemColors.Control;
                backPanel = SystemColors.Window;
                foreMain = SystemColors.ControlText;
                foreMuted = SystemColors.GrayText;
                barBack = SystemColors.Control;
            }

            BackColor = backForm;
            _lblStatus.ForeColor = foreMain;
            _txtCurrentFile.BackColor = backPanel;
            _txtCurrentFile.ForeColor = foreMuted;

            _progressBar.BackColor = barBack;
            _btnCancel.BackColor = dark ? Color.FromArgb(63, 63, 70) : SystemColors.Control;
            _btnCancel.ForeColor = foreMain;
            _btnCancel.FlatStyle = FlatStyle.Flat;
            _btnCancel.FlatAppearance.BorderColor = dark ? Color.FromArgb(104, 104, 117) : SystemColors.ControlDark;
        }

        public void UpdateProgress(int completed, int total, string currentFilePath)
        {
            if (completed < 0) completed = 0;
            if (completed > _progressBar.Maximum) completed = _progressBar.Maximum;
            _progressBar.Value = completed;
            _lblStatus.Text = $"{completed:N0} of {total:N0} files";
            _txtCurrentFile.Text = currentFilePath ?? "";
            Application.DoEvents();
        }
    }
}

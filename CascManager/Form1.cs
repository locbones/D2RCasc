namespace CascManager
{
    public partial class Form1 : Form
    {
        private CascStorage? _storage;
        private List<CascFileEntry> _fileList = new();
        private List<CascFileEntry> _filteredList = new();
        private string _filter = "*";

        private readonly HashSet<TreeNode> _selectedNodes = new();
        private TreeNode? _anchorNode;
        private Point? _rubberBandStart;
        private Point _rubberBandEnd;
        private Rectangle? _lastRubberBandRect;
        private Rectangle? _lastReversibleFrame; // screen coords, for erasing
        private bool _ownerDrawAttached;
        private System.Windows.Forms.Timer? _rubberBandTimer;
        private System.Windows.Forms.Timer? _filterDebounceTimer;

        private const int ImageIndexFolder = 0;
        private const int ImageIndexFile = 1;

        public Form1()
        {
            InitializeComponent();
            treeFiles.ImageList = ShellIcons.CreateTreeImageList();
            // Reduce flicker when selecting multiple nodes and during rubber-band drag
            typeof(Control).InvokeMember("DoubleBuffered", System.Reflection.BindingFlags.SetProperty | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic, null, treeFiles, new object[] { true });
            _rubberBandTimer = new System.Windows.Forms.Timer { Interval = 80 };
            _rubberBandTimer.Tick += RubberBandTimer_Tick;
            _filterDebounceTimer = new System.Windows.Forms.Timer { Interval = 200 };
            _filterDebounceTimer.Tick += FilterDebounceTimer_Tick;
            Load += Form1_Load;
            Shown += Form1_Shown;
            FormClosing += Form1_FormClosing;
        }

        private void Form1_Load(object? sender, EventArgs e)
        {
            AppSettings.Load();
            if (AppSettings.AutoLoadLastPath && AppSettings.ResumeFromLastPath)
                AppSettings.ResumeFromLastPath = false;
            chkAutoLoadLastPath.Checked = AppSettings.AutoLoadLastPath;
            chkResumeFromLastPath.Checked = AppSettings.ResumeFromLastPath;
            chkDarkMode.Checked = AppSettings.DarkMode;
            if (AppSettings.AutoLoadLastPath && !string.IsNullOrEmpty(AppSettings.LastCascPath))
                txtStoragePath.Text = AppSettings.LastCascPath;
            ApplyTheme();
        }

        private void Form1_Shown(object? sender, EventArgs e)
        {
            bool shouldOpen = (AppSettings.AutoLoadLastPath || AppSettings.ResumeFromLastPath)
                && !string.IsNullOrEmpty(AppSettings.LastCascPath);
            if (shouldOpen)
                BeginInvoke(OpenStorageFromPath);
        }

        private void OpenStorageFromPath()
        {
            BtnOpen_Click(null, EventArgs.Empty);
        }

        private void Form1_FormClosing(object? sender, FormClosingEventArgs e)
        {
            AppSettings.AutoLoadLastPath = chkAutoLoadLastPath.Checked;
            AppSettings.ResumeFromLastPath = chkResumeFromLastPath.Checked;
            if (treeFiles.Nodes.Count > 0 && !string.IsNullOrEmpty(txtStoragePath.Text?.Trim()))
                SaveTreeState();
            AppSettings.Save();
        }

        private void Settings_CheckedChanged(object? sender, EventArgs e)
        {
            if (sender == chkAutoLoadLastPath && chkAutoLoadLastPath.Checked)
                chkResumeFromLastPath.Checked = false;
            else if (sender == chkResumeFromLastPath && chkResumeFromLastPath.Checked)
                chkAutoLoadLastPath.Checked = false;

            AppSettings.AutoLoadLastPath = chkAutoLoadLastPath.Checked;
            AppSettings.ResumeFromLastPath = chkResumeFromLastPath.Checked;

            // Only re-apply the theme when Dark mode actually changes.
            if (sender == chkDarkMode)
            {
                AppSettings.DarkMode = chkDarkMode.Checked;
                ApplyTheme();
            }

            AppSettings.Save();
        }

        private void ApplyTheme()
        {
            bool dark = AppSettings.DarkMode;

            Color backForm, backPanel, backTree, backTop, backStatus;
            Color foreMain, foreMuted, foreTree, foreStatus;
            Color buttonBack, buttonBorder;

            // Avoid excessive repaints while switching themes on a large tree.
            treeFiles.BeginUpdate();
            try
            {
            if (dark)
            {
                backForm = Color.FromArgb(30, 30, 30);
                backTop = Color.FromArgb(45, 45, 48);
                backPanel = Color.FromArgb(37, 37, 38);
                backTree = Color.FromArgb(30, 30, 30);
                backStatus = Color.FromArgb(45, 45, 48);

                foreMain = Color.Gainsboro;
                foreMuted = Color.Silver;
                foreTree = Color.Gainsboro;
                foreStatus = Color.Gainsboro;

                buttonBack = Color.FromArgb(63, 63, 70);
                buttonBorder = Color.FromArgb(104, 104, 117);
            }
            else
            {
                backForm = SystemColors.Control;
                backTop = Color.FromArgb(250, 250, 252);
                backPanel = SystemColors.Control;
                backTree = SystemColors.Window;
                backStatus = SystemColors.Control;

                foreMain = SystemColors.ControlText;
                foreMuted = SystemColors.ControlText;
                foreTree = SystemColors.WindowText;
                foreStatus = SystemColors.ControlText;

                buttonBack = SystemColors.Control;
                buttonBorder = SystemColors.ControlDark;
            }

            BackColor = backForm;
            panelTop.BackColor = backTop;
            splitMain.Panel1.BackColor = backPanel;
            splitMain.Panel2.BackColor = backPanel;
            panelDetails.BackColor = backPanel;
            panelSettings.BackColor = backPanel;

            treeFiles.BackColor = backTree;
            treeFiles.ForeColor = foreTree;

            lblStorage.ForeColor = foreMain;
            lblFilter.ForeColor = foreMain;
            lblSettings.ForeColor = foreMain;
            lblDetailsHeader.ForeColor = foreMain;
            lblDetails.ForeColor = foreMuted;
            chkAutoLoadLastPath.ForeColor = foreMain;
            chkResumeFromLastPath.ForeColor = foreMain;
            chkDarkMode.ForeColor = foreMain;

            txtStoragePath.BackColor = dark ? Color.FromArgb(45, 45, 48) : SystemColors.Window;
            txtStoragePath.ForeColor = foreMain;
            txtFilter.BackColor = dark ? Color.FromArgb(45, 45, 48) : SystemColors.Window;
            txtFilter.ForeColor = foreMain;

            void StyleButton(Button b)
            {
                b.BackColor = buttonBack;
                b.ForeColor = foreMain;
                b.FlatStyle = FlatStyle.Flat;
                b.FlatAppearance.BorderColor = buttonBorder;
            }

            StyleButton(btnBrowse);
            StyleButton(btnOpen);
            StyleButton(btnExtractAll);
            StyleButton(btnExtractChecked);

            statusStrip.BackColor = backStatus;
            statusLabel.ForeColor = foreStatus;
            }
            finally
            {
                treeFiles.EndUpdate();
            }
        }

        private void RubberBandTimer_Tick(object? sender, EventArgs e)
        {
            if (!_rubberBandStart.HasValue) return;
            var newRect = RubberBandRect();
            if (newRect.Width < 2 && newRect.Height < 2) return;
            if (_lastRubberBandRect.HasValue && _lastRubberBandRect.Value == newRect) return;
            var screenRect = treeFiles.RectangleToScreen(newRect);
            if (_lastReversibleFrame.HasValue)
                ControlPaint.DrawReversibleFrame(_lastReversibleFrame.Value, treeFiles.BackColor, FrameStyle.Dashed);
            ControlPaint.DrawReversibleFrame(screenRect, treeFiles.BackColor, FrameStyle.Dashed);
            _lastReversibleFrame = screenRect;
            _lastRubberBandRect = newRect;
        }

        private void BtnBrowse_Click(object? sender, EventArgs e)
        {
            using var dlg = new FolderBrowserDialog
            {
                Description = "Select CASC storage folder (e.g. Diablo II Resurrected game root)",
                UseDescriptionForTitle = true
            };
            if (!string.IsNullOrEmpty(txtStoragePath.Text) && Directory.Exists(txtStoragePath.Text))
                dlg.InitialDirectory = txtStoragePath.Text;
            if (dlg.ShowDialog() == DialogResult.OK)
            {
                txtStoragePath.Text = dlg.SelectedPath;
                AppSettings.LastCascPath = dlg.SelectedPath;
                AppSettings.Save();
            }
        }

        private async void BtnOpen_Click(object? sender, EventArgs e)
        {
            string path = txtStoragePath.Text?.Trim() ?? "";
            if (!string.IsNullOrEmpty(path) && treeFiles.Nodes.Count > 0)
                SaveTreeState();

            _storage?.Dispose();
            _storage = null;
            _fileList.Clear();
            _filteredList.Clear();
            treeFiles.Nodes.Clear();
            _selectedNodes.Clear();
            _anchorNode = null;
            _rubberBandStart = null;
            btnExtractAll.Enabled = false;
            btnExtractChecked.Enabled = false;

            if (string.IsNullOrEmpty(path))
            {
                statusLabel.Text = "Enter a storage path.";
                statusStrip.Refresh();
                return;
            }

            statusLabel.Text = "Opening storage...";
            Application.DoEvents();

            try
            {
                (_storage, uint lastErr) = CascStorage.OpenWithDiagnostics(path);
                if (_storage == null)
                {
                    string fullPath = Path.GetFullPath(path);
                    string dataPath = Path.Combine(fullPath, "Data");
                    string pathsTried = Directory.Exists(dataPath) ? $"{fullPath}; {dataPath}" : fullPath;
                    statusLabel.Text = lastErr == 0
                        ? "Failed to open storage. Tried: " + pathsTried
                        : $"Failed to open storage (Win32 error {lastErr})";
                    statusStrip.Refresh();
                    return;
                }

                statusLabel.Text = "Enumerating files...";
                btnOpen.Enabled = false;
                btnBrowse.Enabled = false;
                Application.DoEvents();

                CascStorage storage = _storage;
                const int maxFiles = 5_000_000;
                var progress = new Progress<int>(n => { statusLabel.Text = $"Enumerating files... {n:N0}"; Application.DoEvents(); });
                try
                {
                    _fileList = await Task.Run(() =>
                    {
                        var list = new List<CascFileEntry>();
                        int lastReport = 0;
                        foreach (var entry in storage.EnumerateFiles(null, null))
                        {
                            list.Add(entry);
                            if (list.Count >= lastReport + 5000)
                            {
                                lastReport = list.Count;
                                ((IProgress<int>)progress).Report(list.Count);
                            }
                            if (list.Count >= maxFiles) break;
                        }
                        return list;
                    }).ConfigureAwait(true);
                }
                finally
                {
                    btnOpen.Enabled = true;
                    btnBrowse.Enabled = true;
                }

                int totalFiles = _fileList.Count;
                int availableFiles = _fileList.Count(f => f.Available);
                int unavailableFiles = totalFiles - availableFiles;

                if (totalFiles >= maxFiles)
                {
                    statusLabel.Text =
                        $"Stopped at {maxFiles:N0} files (limit). Loaded {totalFiles:N0} files ({availableFiles:N0} available, {unavailableFiles:N0} unavailable).";
                }
                else
                {
                    statusLabel.Text =
                        $"Storage opened: {totalFiles:N0} files ({availableFiles:N0} available, {unavailableFiles:N0} unavailable).";
                }

                ApplyFilter();
                btnExtractAll.Enabled = true;
                AppSettings.LastCascPath = path;
                AppSettings.Save();
                if (AppSettings.ResumeFromLastPath)
                    RestoreTreeState(Path.GetFullPath(path));
            }
            catch (DllNotFoundException)
            {
                statusLabel.Text = "CascLib.dll not found. Build it from https://github.com/ladislav-zezula/CascLib and place it next to D2RCasc.exe.";
                statusStrip.Refresh();
            }
            catch (Exception ex)
            {
                statusLabel.Text = "Error: " + ex.Message;
                statusStrip.Refresh();
            }
        }

        /// <summary>Computes the filtered list (safe to run on a background thread).</summary>
        private static List<CascFileEntry> ComputeFilteredList(List<CascFileEntry> fileList, string filter)
        {
            if (string.IsNullOrEmpty(filter) || filter.Equals("*", StringComparison.Ordinal))
                return new List<CascFileEntry>(fileList);
            var parts = filter.Replace("*", "|*|", StringComparison.Ordinal).Split('|');
            return fileList.Where(f =>
            {
                // Ignore unavailable files when filtering.
                if (!f.Available) return false;

                string name = f.FileName;
                if (parts.Length == 1)
                    return name.Contains(filter, StringComparison.OrdinalIgnoreCase);
                if (filter.StartsWith('*') && filter.EndsWith('*'))
                    return name.Contains(filter.Trim('*'), StringComparison.OrdinalIgnoreCase);
                if (filter.StartsWith('*'))
                    return name.EndsWith(filter[1..], StringComparison.OrdinalIgnoreCase);
                if (filter.EndsWith('*'))
                    return name.StartsWith(filter.TrimEnd('*'), StringComparison.OrdinalIgnoreCase);
                return name.Contains(filter, StringComparison.OrdinalIgnoreCase);
            }).ToList();
        }

        private void ApplyFilter()
        {
            _filter = string.IsNullOrWhiteSpace(txtFilter.Text) ? "*" : txtFilter.Text.Trim();
            if (_filter == ".")
                _filter = "*";
            _filteredList = ComputeFilteredList(_fileList, _filter);
            BuildTree();
        }

        private void FilterDebounceTimer_Tick(object? sender, EventArgs e)
        {
            _filterDebounceTimer?.Stop();
            if (_fileList.Count == 0) return;
            ApplyFilterAsync();
        }

        private async void ApplyFilterAsync()
        {
            string filter = string.IsNullOrWhiteSpace(txtFilter.Text) ? "*" : txtFilter.Text.Trim();
            if (filter == ".") filter = "*";

            string previousStatus = statusLabel.Text ?? "";
            statusLabel.Text = "Filtering...";

            List<CascFileEntry> list = await Task.Run(() => ComputeFilteredList(_fileList, filter)).ConfigureAwait(true);

            string currentFilter = string.IsNullOrWhiteSpace(txtFilter.Text) ? "*" : txtFilter.Text.Trim();
            if (currentFilter == ".") currentFilter = "*";
            if (currentFilter != filter)
                return;

            _filter = filter;
            _filteredList = list;
            BuildTree();
            statusLabel.Text = _fileList.Count == 0 ? "" : $"Storage opened: {_fileList.Count:N0} files.";
        }

        private void BuildTree()
        {
            treeFiles.BeginUpdate();
            treeFiles.Nodes.Clear();

            // Strip "data:" prefix so paths show as "data/global/..." not "data:data/global/..."
            string StripDataPrefix(string p)
            {
                if (p.StartsWith("data:", StringComparison.OrdinalIgnoreCase))
                    p = p.Substring(5);
                return p.Replace('/', Path.DirectorySeparatorChar);
            }

            var folderStats = new Dictionary<string, (ulong size, int count)>(StringComparer.OrdinalIgnoreCase);
            foreach (var entry in _filteredList)
            {
                string displayPath = StripDataPrefix(entry.FileName);
                string[] parts = displayPath.Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
                if (parts.Length == 0 || string.IsNullOrEmpty(parts[^1])) continue;
                string prefix = "";
                for (int i = 0; i < parts.Length - 1; i++)
                {
                    if (string.IsNullOrEmpty(parts[i])) continue;
                    prefix = string.IsNullOrEmpty(prefix) ? parts[i] : prefix + Path.DirectorySeparatorChar + parts[i];
                    if (!folderStats.ContainsKey(prefix))
                        folderStats[prefix] = (0, 0);
                    var (s, c) = folderStats[prefix];
                    folderStats[prefix] = (s + entry.FileSize, c + 1);
                }
            }

            ulong rootSize = 0;
            int rootCount = 0;
            foreach (var entry in _filteredList)
            {
                rootSize += entry.FileSize;
                rootCount++;
            }

            var root = new TreeNode("CASC Local Storage")
            {
                Name = "",
                Tag = new FolderInfo("", rootSize, rootCount),
                ImageIndex = ImageIndexFolder,
                SelectedImageIndex = ImageIndexFolder
            };
            treeFiles.Nodes.Add(root);

            foreach (var entry in _filteredList)
            {
                string displayPath = StripDataPrefix(entry.FileName);
                string[] parts = displayPath.Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
                TreeNode parent = root;
                string prefix = "";

                for (int i = 0; i < parts.Length; i++)
                {
                    bool isFile = i == parts.Length - 1;
                    string segment = parts[i];
                    if (string.IsNullOrEmpty(segment)) continue;

                    prefix = string.IsNullOrEmpty(prefix) ? segment : prefix + Path.DirectorySeparatorChar + segment;

                    if (isFile)
                    {
                        var fileNode = new TreeNode(segment)
                        {
                            Name = entry.FileName,
                            Tag = entry,
                            ImageIndex = ImageIndexFile,
                            SelectedImageIndex = ImageIndexFile
                        };
                        if (!entry.Available)
                            fileNode.ForeColor = Color.Red;
                        int fileIdx = GetFileInsertIndex(parent.Nodes, segment);
                        parent.Nodes.Insert(fileIdx, fileNode);
                    }
                    else
                    {
                        TreeNode? folder = FindFolderNode(parent.Nodes, segment);
                        if (folder == null)
                        {
                            folderStats.TryGetValue(prefix, out var stats);
                            folder = new TreeNode(segment)
                            {
                                Name = prefix,
                                Tag = new FolderInfo(prefix, stats.size, stats.count),
                                ImageIndex = ImageIndexFolder,
                                SelectedImageIndex = ImageIndexFolder
                            };
                            int folderIdx = GetFolderInsertIndex(parent.Nodes, segment);
                            parent.Nodes.Insert(folderIdx, folder);
                        }
                        parent = folder;
                    }
                }
            }

            // For normal (unfiltered) view, just expand the root.
            // When a filter is active, auto-expand all folders so filtered files are visible.
            if (string.IsNullOrEmpty(_filter) || _filter == "*")
                root.Expand();
            else
                root.ExpandAll();

            // Mark folder nodes red if all files in that folder (recursively) are unavailable
            foreach (TreeNode node in root.Nodes)
                SetFolderColorIfAllUnavailable(node);
            if (!SubtreeHasAvailableFile(root))
                root.ForeColor = Color.Red;

            treeFiles.EndUpdate();
            // Attach OwnerDraw only after tree is built so the first paint uses default drawing (avoids hang).
            if (!_ownerDrawAttached)
            {
                treeFiles.DrawMode = TreeViewDrawMode.OwnerDrawText;
                treeFiles.DrawNode += TreeFiles_DrawNode;
                _ownerDrawAttached = true;
            }
            UpdateExtractSelectedButton();
        }

        private static void SetFolderColorIfAllUnavailable(TreeNode node)
        {
            if (node.Tag is FolderInfo)
            {
                foreach (TreeNode child in node.Nodes)
                    SetFolderColorIfAllUnavailable(child);
                if (!SubtreeHasAvailableFile(node))
                    node.ForeColor = Color.Red;
            }
        }

        private static bool SubtreeHasAvailableFile(TreeNode node)
        {
            if (node.Tag is CascFileEntry entry)
                return entry.Available;
            foreach (TreeNode child in node.Nodes)
                if (SubtreeHasAvailableFile(child))
                    return true;
            return false;
        }

        private static int GetFolderInsertIndex(TreeNodeCollection nodes, string segment)
        {
            int i = 0;
            foreach (TreeNode n in nodes)
            {
                if (n.Tag is CascFileEntry) break;
                if (n.Tag is FolderInfo)
                {
                    int c = string.Compare(segment, n.Text, StringComparison.OrdinalIgnoreCase);
                    if (c <= 0) return i;
                    i++;
                }
            }
            return i;
        }

        private static int GetFileInsertIndex(TreeNodeCollection nodes, string segment)
        {
            int i = 0;
            foreach (TreeNode n in nodes)
            {
                if (n.Tag is FolderInfo) { i++; continue; }
                if (n.Tag is CascFileEntry)
                {
                    if (string.Compare(segment, n.Text, StringComparison.OrdinalIgnoreCase) <= 0)
                        return i;
                    i++;
                }
            }
            return i;
        }

        private static TreeNode? FindFolderNode(TreeNodeCollection nodes, string segment)
        {
            foreach (TreeNode n in nodes)
            {
                if (n.Tag is FolderInfo && string.Equals(n.Text, segment, StringComparison.OrdinalIgnoreCase))
                    return n;
            }
            return null;
        }

        private void TxtFilter_TextChanged(object? sender, EventArgs e)
        {
            if (_fileList.Count == 0) return;
            _filterDebounceTimer?.Stop();
            _filterDebounceTimer?.Start();
        }

        private static string FormatSize(ulong bytes)
        {
            if (bytes < 1024) return $"{bytes} B";
            if (bytes < 1024 * 1024) return $"{bytes / 1024.0:F1} KB";
            if (bytes < 1024UL * 1024 * 1024) return $"{bytes / (1024.0 * 1024):F1} MB";
            return $"{bytes / (1024.0 * 1024 * 1024):F1} GB";
        }

        private void TreeFiles_AfterSelect(object? sender, TreeViewEventArgs e)
        {
            if (e.Node?.Tag is CascFileEntry entry)
            {
                string displayPath = entry.FileName.StartsWith("data:", StringComparison.OrdinalIgnoreCase) ? entry.FileName.Substring(5) : entry.FileName;
                lblDetails.Text = $"File: {displayPath}\r\nSize: {FormatSize(entry.FileSize)}\r\n{(entry.Available ? "Available in local storage." : "Not available in local storage.")}";
            }
            else if (e.Node?.Tag is FolderInfo folder)
            {
                lblDetails.Text = string.IsNullOrEmpty(folder.Path) ? "Storage root" : $"Folder: {folder.Path}";
                lblDetails.Text += $"\r\nSize: {FormatSize(folder.TotalSize)}\r\nFiles: {folder.FileCount:N0}";
            }
            else
            {
                lblDetails.Text = "Select a file to view details and extract.";
            }
        }

        private void TreeFiles_DrawNode(object? sender, DrawTreeNodeEventArgs e)
        {
            if (e.Node == null) { e.DrawDefault = true; return; }
            TreeNode n = e.Node;
            bool selected = _selectedNodes.Contains(n);
            Color bg = selected ? SystemColors.Highlight : (n.BackColor != Color.Empty ? n.BackColor : treeFiles.BackColor);
            Color fg = selected ? SystemColors.HighlightText : (n.ForeColor != Color.Empty ? n.ForeColor : treeFiles.ForeColor);
            // In OwnerDrawText the TreeView draws the icon; e.Bounds is the label area—draw text from Bounds.X to avoid a gap
            var textRect = new Rectangle(e.Bounds.X, e.Bounds.Y, Math.Max(e.Bounds.Width, treeFiles.ClientSize.Width - e.Bounds.X), e.Bounds.Height);
            using (var brush = new SolidBrush(bg))
                e.Graphics.FillRectangle(brush, textRect);
            TextRenderer.DrawText(e.Graphics, n.Text, treeFiles.Font, textRect, fg, bg, TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.NoPrefix);
            e.DrawDefault = false;
        }

        private void TreeFiles_MouseDown(object? sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            TreeNode? node = treeFiles.GetNodeAt(e.Location);
            if (Control.ModifierKeys == Keys.Control)
            {
                if (node != null)
                {
                    if (_selectedNodes.Contains(node)) _selectedNodes.Remove(node);
                    else _selectedNodes.Add(node);
                    _anchorNode = node;
                    treeFiles.SelectedNode = node;
                }
            }
            else if (Control.ModifierKeys == Keys.Shift)
            {
                if (node != null && _anchorNode != null)
                {
                    var range = GetNodesInRange(_anchorNode, node);
                    _selectedNodes.Clear();
                    foreach (var n in range) _selectedNodes.Add(n);
                    treeFiles.SelectedNode = node;
                }
                else if (node != null)
                {
                    _selectedNodes.Clear();
                    _selectedNodes.Add(node);
                    _anchorNode = node;
                    treeFiles.SelectedNode = node;
                }
            }
            else
            {
                _rubberBandStart = e.Location;
                _rubberBandEnd = e.Location;
                _lastRubberBandRect = null;
                _lastReversibleFrame = null;
                if (node != null)
                {
                    _selectedNodes.Clear();
                    _selectedNodes.Add(node);
                    _anchorNode = node;
                    treeFiles.SelectedNode = node;
                }
                else
                {
                    _selectedNodes.Clear();
                    treeFiles.SelectedNode = null;
                }
                _rubberBandTimer?.Start();
                RubberBandTimer_Tick(null, EventArgs.Empty); // draw first frame immediately
            }
            UpdateExtractSelectedButton();
            treeFiles.Invalidate();
        }

        private void TreeFiles_MouseMove(object? sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left || !_rubberBandStart.HasValue) return;
            _rubberBandEnd = e.Location;
            // Frame is redrawn only by the timer - no drawing here to avoid flicker
        }

        private Rectangle RubberBandRect()
        {
            int x1 = Math.Min(_rubberBandStart!.Value.X, _rubberBandEnd.X);
            int y1 = Math.Min(_rubberBandStart.Value.Y, _rubberBandEnd.Y);
            int x2 = Math.Max(_rubberBandStart.Value.X, _rubberBandEnd.X);
            int y2 = Math.Max(_rubberBandStart.Value.Y, _rubberBandEnd.Y);
            return new Rectangle(x1, y1, x2 - x1, y2 - y1);
        }

        private void TreeFiles_MouseUp(object? sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            if (_rubberBandStart.HasValue)
            {
                _rubberBandTimer?.Stop();
                if (_lastReversibleFrame.HasValue)
                {
                    ControlPaint.DrawReversibleFrame(_lastReversibleFrame.Value, treeFiles.BackColor, FrameStyle.Dashed);
                    _lastReversibleFrame = null;
                }
                int x1 = Math.Min(_rubberBandStart.Value.X, _rubberBandEnd.X);
                int y1 = Math.Min(_rubberBandStart.Value.Y, _rubberBandEnd.Y);
                int x2 = Math.Max(_rubberBandStart.Value.X, _rubberBandEnd.X);
                int y2 = Math.Max(_rubberBandStart.Value.Y, _rubberBandEnd.Y);
                if (Math.Abs(x2 - x1) > 2 || Math.Abs(y2 - y1) > 2)
                {
                    var rect = new Rectangle(x1, y1, x2 - x1, y2 - y1);
                    var inRect = new List<TreeNode>();
                    CollectNodesInRectangle(treeFiles.Nodes, rect, inRect);
                    _selectedNodes.Clear();
                    foreach (var n in inRect) _selectedNodes.Add(n);
                    if (inRect.Count > 0)
                        treeFiles.SelectedNode = inRect[^1];
                }
                _rubberBandStart = null;
                _lastRubberBandRect = null;
                treeFiles.Invalidate();
            }
            UpdateExtractSelectedButton();
        }

        private void CollectNodesInRectangle(TreeNodeCollection nodes, Rectangle rect, List<TreeNode> list)
        {
            foreach (TreeNode n in nodes)
            {
                if (n.Bounds.IntersectsWith(rect))
                    list.Add(n);
                CollectNodesInRectangle(n.Nodes, rect, list);
            }
        }

        private List<TreeNode> GetNodesInRange(TreeNode from, TreeNode to)
        {
            var flat = new List<TreeNode>();
            FlattenNodes(treeFiles.Nodes, flat);
            int i = flat.IndexOf(from);
            int j = flat.IndexOf(to);
            if (i < 0 || j < 0) return new List<TreeNode> { from };
            if (i > j) (i, j) = (j, i);
            var list = new List<TreeNode>();
            for (int k = i; k <= j; k++) list.Add(flat[k]);
            return list;
        }

        private static void FlattenNodes(TreeNodeCollection nodes, List<TreeNode> list)
        {
            foreach (TreeNode n in nodes)
            {
                list.Add(n);
                FlattenNodes(n.Nodes, list);
            }
        }

        private void UpdateExtractSelectedButton()
        {
            btnExtractChecked.Enabled = _selectedNodes.Count > 0;
        }

        private void SaveTreeState()
        {
            if (string.IsNullOrEmpty(AppSettings.LastCascPath)) return;
            try
            {
                AppSettings.ResumeStateForPath = Path.GetFullPath(AppSettings.LastCascPath);
                AppSettings.ExpandedFolderPaths.Clear();
                void CollectExpanded(TreeNodeCollection nodes)
                {
                    foreach (TreeNode n in nodes)
                    {
                        if (n.IsExpanded && n.Tag is FolderInfo fi)
                            AppSettings.ExpandedFolderPaths.Add(fi.Path);
                        if (n.Nodes.Count > 0)
                            CollectExpanded(n.Nodes);
                    }
                }
                CollectExpanded(treeFiles.Nodes);
                if (treeFiles.SelectedNode?.Tag is CascFileEntry entry)
                    AppSettings.LastSelectedPath = entry.FileName;
                else if (treeFiles.SelectedNode?.Tag is FolderInfo folder)
                    AppSettings.LastSelectedPath = folder.Path ?? "";
                else
                    AppSettings.LastSelectedPath = "";
            }
            catch { /* ignore */ }
        }

        private void RestoreTreeState(string currentStoragePath)
        {
            if (!AppSettings.ResumeFromLastPath) return;
            string normalizedCurrent = Path.GetFullPath(currentStoragePath);
            if (string.IsNullOrEmpty(AppSettings.ResumeStateForPath) ||
                !string.Equals(Path.GetFullPath(AppSettings.ResumeStateForPath), normalizedCurrent, StringComparison.OrdinalIgnoreCase))
                return;
            try
            {
                var pathToFolderNode = new Dictionary<string, TreeNode>(StringComparer.OrdinalIgnoreCase);
                void CollectFolders(TreeNodeCollection nodes)
                {
                    foreach (TreeNode n in nodes)
                    {
                        if (n.Tag is FolderInfo fi)
                            pathToFolderNode[fi.Path ?? ""] = n;
                        if (n.Nodes.Count > 0)
                            CollectFolders(n.Nodes);
                    }
                }
                CollectFolders(treeFiles.Nodes);
                foreach (var folderPath in AppSettings.ExpandedFolderPaths.OrderBy(p => p.Length))
                {
                    if (pathToFolderNode.TryGetValue(folderPath, out TreeNode? node))
                        node.Expand();
                }
                TreeNode? selectNode = null;
                void FindNode(TreeNodeCollection nodes)
                {
                    if (selectNode != null) return;
                    foreach (TreeNode n in nodes)
                    {
                        if (n.Tag is CascFileEntry e && string.Equals(e.FileName, AppSettings.LastSelectedPath, StringComparison.OrdinalIgnoreCase))
                        { selectNode = n; return; }
                        if (n.Tag is FolderInfo f && string.Equals(f.Path ?? "", AppSettings.LastSelectedPath ?? "", StringComparison.OrdinalIgnoreCase))
                        { selectNode = n; return; }
                        if (n.Nodes.Count > 0)
                            FindNode(n.Nodes);
                        if (selectNode != null) return;
                    }
                }
                FindNode(treeFiles.Nodes);
                if (selectNode != null)
                {
                    treeFiles.SelectedNode = selectNode;
                    selectNode.EnsureVisible();
                }
            }
            catch { /* ignore */ }
        }

        private void TreeFiles_DoubleClick(object? sender, EventArgs e)
        {
            if (_selectedNodes.Count > 0)
                BtnExtractChecked_Click(sender, e);
        }

        private static string GetDisplayPath(string fileName)
        {
            return fileName.StartsWith("data:", StringComparison.OrdinalIgnoreCase) ? fileName.Substring(5) : fileName;
        }

        private static void GetFileEntriesUnderNode(TreeNode node, List<(CascFileEntry entry, string relativePath)> list, string basePath)
        {
            if (node.Tag is CascFileEntry entry)
            {
                if (entry.Available)
                {
                    string rel = GetDisplayPath(entry.FileName).Replace('/', Path.DirectorySeparatorChar);
                    list.Add((entry, rel));
                }
                return;
            }
            string prefix = basePath;
            if (node.Tag is FolderInfo fi && !string.IsNullOrEmpty(fi.Path))
                prefix = string.IsNullOrEmpty(basePath) ? fi.Path : basePath + Path.DirectorySeparatorChar + fi.Path;
            foreach (TreeNode child in node.Nodes)
                GetFileEntriesUnderNode(child, list, prefix);
        }

        private void BtnExtractChecked_Click(object? sender, EventArgs e)
        {
            if (_storage == null) return;
            if (_selectedNodes.Count == 0)
            {
                statusLabel.Text = "Select one or more items (click, Ctrl+click, Shift+click, or drag).";
                return;
            }
            var files = new List<(CascFileEntry entry, string relativePath)>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var node in _selectedNodes)
            {
                var sub = new List<(CascFileEntry entry, string relativePath)>();
                GetFileEntriesUnderNode(node, sub, "");
                foreach (var (entry, rel) in sub)
                    if (seen.Add(entry.FileName)) files.Add((entry, rel));
            }
            if (files.Count == 0)
            {
                statusLabel.Text = "No available files in selected items.";
                return;
            }
            using var dlg = new FolderBrowserDialog { Description = "Choose folder to extract into", UseDescriptionForTitle = true };
            if (dlg.ShowDialog() != DialogResult.OK) return;
            ExtractFileList(files, dlg.SelectedPath);
        }

        private void BtnExtractAll_Click(object? sender, EventArgs e)
        {
            if (_storage == null) return;
            var files = _filteredList.Where(f => f.Available).Select(f => (f, GetDisplayPath(f.FileName).Replace('/', Path.DirectorySeparatorChar))).ToList();
            if (files.Count == 0)
            {
                statusLabel.Text = "No available files to extract.";
                return;
            }
            using var dlg = new FolderBrowserDialog { Description = "Choose folder to extract all files into", UseDescriptionForTitle = true };
            if (dlg.ShowDialog() != DialogResult.OK) return;
            ExtractFileList(files, dlg.SelectedPath);
        }

        private void ExtractFileList(List<(CascFileEntry entry, string relativePath)> files, string destDir)
        {
            int done = 0;
            int failed = 0;
            bool cancelled = false;
            statusLabel.Text = "Extracting...";
            using var progressForm = new ExtractProgressForm(files.Count);
            progressForm.Show(this);
            Application.DoEvents();
            try
            {
                foreach (var (entry, relativePath) in files)
                {
                    if (progressForm.IsCancelled)
                    {
                        cancelled = true;
                        break;
                    }

                    progressForm.UpdateProgress(done + failed, files.Count, relativePath);
                    string destPath = Path.Combine(destDir, relativePath);
                    string? destDirectory = Path.GetDirectoryName(destPath);
                    if (!string.IsNullOrEmpty(destDirectory))
                        Directory.CreateDirectory(destDirectory);

                    try
                    {
                        (bool ok, _) = _storage!.ExtractFile(entry.FileName, destPath, entry.FileSize, entry.EKey);
                        if (ok) done++; else failed++;
                    }
                    catch
                    {
                        // Per-file failure (e.g. access denied, unavailable) – count as failed and continue.
                        failed++;
                    }
                }
                progressForm.UpdateProgress(done + failed, files.Count, "");
                if (cancelled)
                    statusLabel.Text = failed == 0
                        ? $"Extraction cancelled after {done} files."
                        : $"Extraction cancelled after {done} files; {failed} failed.";
                else
                    statusLabel.Text = failed == 0 ? $"Extracted {done} files to {destDir}" : $"Extracted {done} files; {failed} failed.";
            }
            catch (Exception ex)
            {
                statusLabel.Text = "Error: " + ex.Message;
            }
            finally
            {
                progressForm.Close();
            }
        }
    }

    internal sealed record FolderInfo(string Path, ulong TotalSize, int FileCount);
}

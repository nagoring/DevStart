using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using DevStart.Core;

namespace DevStart.UI
{
    /// <summary>
    /// フォルダ（またはVSCodeの実行ファイル）を選ぶ画面。
    /// Windows標準の選択ダイアログは選択履歴をレジストリへ書き込むため、使わずに自前で用意している。
    /// </summary>
    internal sealed class PathPickerForm : Form
    {
        private readonly bool _pickVSCode;
        private readonly TreeView _tree;
        private readonly Button _ok;
        private readonly Label _selected;

        private PathPickerForm(string title, bool pickVSCode)
        {
            _pickVSCode = pickVSCode;
            Ui.SetupDialog(this, title, 560, 520, resizable: true);
            ShowInTaskbar = false;

            _tree = new TreeView
            {
                Dock = DockStyle.Fill,
                HideSelection = false,
                ShowLines = false,
                FullRowSelect = true,
                ItemHeight = Ui.Px(28),
                BorderStyle = BorderStyle.FixedSingle,
                AccessibleName = "フォルダの一覧",
            };
            _tree.BeforeExpand += (s, e) => LoadChildren(e.Node, showError: true);
            _tree.AfterSelect += (s, e) => UpdateSelection();

            var top = Ui.Table(Ui.Fill, Ui.Auto);
            top.Controls.Add(Ui.Text(pickVSCode
                ? "「Microsoft VS Code」フォルダの中の Code.exe を選んでください。"
                : "左の ＋ を押すと、中のフォルダが見えます。"), 0, 0);
            if (!pickVSCode) top.Controls.Add(Ui.Button("新しいフォルダを作る", OnNewFolder), 1, 0);

            _selected = Ui.OneLine("");
            _selected.Dock = DockStyle.Bottom;

            var center = new Panel { Dock = DockStyle.Fill, Padding = Ui.Pad(16, 12, 16, 0) };
            center.Controls.Add(_tree);
            center.Controls.Add(top);
            center.Controls.Add(_selected);

            _ok = Ui.Button("選択", null, primary: true);
            _ok.DialogResult = DialogResult.OK;
            var cancel = Ui.Button("キャンセル", null);
            cancel.DialogResult = DialogResult.Cancel;
            Controls.Add(center);
            Controls.Add(Ui.ButtonBar(_ok, cancel));
            AcceptButton = _ok;
            CancelButton = cancel;

            // 切断中のネットワークドライブで固まらないよう、ここではドライブの中身を確認しない
            foreach (var root in Environment.GetLogicalDrives()) _tree.Nodes.Add(FolderNode(root + "  ドライブ", root));
            UpdateSelection();
        }

        public static string PickFolder(IWin32Window owner, string title, string initial) => Pick(owner, title, initial, false);

        public static string PickVSCode(IWin32Window owner) => Pick(owner, "VSCodeの場所を選ぶ",
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs"), true);

        private static string Pick(IWin32Window owner, string title, string initial, bool pickVSCode)
        {
            using (var form = new PathPickerForm(title, pickVSCode))
            {
                form.Load += (s, e) => form.Reveal(initial);
                return form.ShowDialog(owner) == DialogResult.OK ? form.SelectedPath : null;
            }
        }

        private string SelectedPath => _tree.SelectedNode?.Name;

        // Nameにフルパスを持たせる。子は開いたときに読み込むので、仮の子を1つ入れて「＋」を出しておく
        private static TreeNode FolderNode(string text, string path)
        {
            var node = new TreeNode(text) { Name = path };
            node.Nodes.Add("");
            return node;
        }

        private bool LoadChildren(TreeNode node, bool showError)
        {
            var isPlaceholder = node.Nodes.Count == 1 && node.Nodes[0].Name.Length == 0;
            if (!isPlaceholder) return true;
            try
            {
                Cursor.Current = Cursors.WaitCursor;
                var children = NativeFolder.ListNormalFolders(node.Name)
                    .Select(n => FolderNode(n, Path.Combine(node.Name, n))).ToList();
                if (_pickVSCode)
                    children.AddRange(Directory.GetFiles(node.Name, "Code*.exe").Where(Launcher.IsVSCode)
                        .Select(f => new TreeNode(Path.GetFileName(f)) { Name = f }));
                node.Nodes.Clear();
                node.Nodes.AddRange(children.ToArray());
                return true;
            }
            catch (Exception ex) when (UserException.IsExpected(ex))
            {
                if (showError) Ui.ShowError(this, node.Name + "\n\n" + UserException.Describe(ex));
                return false;
            }
        }

        private void UpdateSelection()
        {
            var path = SelectedPath;
            _ok.Enabled = path != null && (!_pickVSCode || Launcher.IsVSCode(path));
            _selected.Text = path == null ? "" : "選択中： " + path;
        }

        /// <summary>指定した場所まで木を開いて選択する。途中までしかなければ、そこまで開く。</summary>
        private void Reveal(string path)
        {
            string full;
            try { full = DevFolder.Normalize(path); }
            catch (UserException) { return; }

            var nodes = _tree.Nodes;
            TreeNode found = null;
            var parts = new Stack<string>();
            for (var p = full; p != null; p = Path.GetDirectoryName(p)) parts.Push(p);
            foreach (var part in parts)
            {
                var next = nodes.Cast<TreeNode>().FirstOrDefault(n => string.Equals(n.Name, part, StringComparison.OrdinalIgnoreCase));
                if (next == null) break;
                found = next;
                if (part == full || !LoadChildren(next, showError: false)) break;
                nodes = next.Nodes;
            }
            if (found == null) return;
            _tree.SelectedNode = found;
            found.EnsureVisible();
            ActiveControl = _tree;
        }

        private void OnNewFolder(object sender, EventArgs e)
        {
            var parent = _tree.SelectedNode;
            if (parent == null)
            {
                Ui.ShowError(this, "先に、新しいフォルダを入れる場所（ドライブなど）を選んでください。");
                return;
            }
            var path = NameForm.CreateFolder(this, parent.Name);
            if (path == null) return;
            parent.Collapse();
            parent.Nodes.Clear();
            parent.Nodes.Add("");
            Reveal(path);
        }
    }
}

using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using DevStart.Core;

namespace DevStart.UI
{
    internal sealed class MainForm : Form
    {
        private readonly AppSettings _settings;
        private readonly Label _folder;
        private readonly Label _count;
        private readonly Button _openFolder;
        private readonly Button _create;
        private readonly Panel _list;
        private readonly ToolTip _tip = new ToolTip();

        public MainForm(AppSettings settings)
        {
            _settings = settings;
            Text = "DevStart";
            Font = Ui.Normal;
            BackColor = Ui.Background;
            Icon = Ui.AppIcon;
            AutoScaleMode = AutoScaleMode.None;
            StartPosition = FormStartPosition.CenterScreen;
            MinimumSize = new Size(Ui.Px(640), Ui.Px(420));
            KeyPreview = true;
            RestoreSize();

            // 画面上部：アプリ名と開発フォルダ
            _folder = Ui.OneLine("");
            _openFolder = Ui.Button("フォルダを開く", (s, e) => Try(() => Launcher.OpenInExplorer(_settings.DevFolder)));
            var header = Ui.Table(Ui.Auto, Ui.Fill, Ui.Auto, Ui.Auto);
            header.BackColor = Color.White;
            header.Padding = Ui.Pad(16, 10, 16, 10);
            var title = Ui.Text("DevStart", Ui.Accent, Ui.Title);
            header.Controls.Add(title, 0, 0);
            header.SetColumnSpan(title, 4);
            header.Controls.Add(Ui.Text("開発フォルダ：", font: Ui.Bold), 0, 1);
            header.Controls.Add(_folder, 1, 1);
            header.Controls.Add(_openFolder, 2, 1);
            header.Controls.Add(Ui.Button("変更", OnChangeFolder), 3, 1);

            // 一覧の見出し
            _count = Ui.OneLine("", font: Ui.Bold);
            _create = Ui.Button("＋ 新規プロジェクト作成", OnCreate, primary: true);
            var toolbar = Ui.Table(Ui.Fill, Ui.Auto, Ui.Auto);
            toolbar.Padding = Ui.Pad(16, 10, 16, 6);
            toolbar.Controls.Add(_count, 0, 0);
            toolbar.Controls.Add(Ui.Button("一覧を更新", (s, e) => RefreshList()), 1, 0);
            toolbar.Controls.Add(_create, 2, 0);

            _list = new Panel { Dock = DockStyle.Fill, AutoScroll = true, BackColor = Color.White };
            var listFrame = new Panel { Dock = DockStyle.Fill, Padding = Ui.Pad(20, 0, 20, 16) };
            listFrame.Controls.Add(_list);

            Controls.Add(listFrame);
            Controls.Add(toolbar);
            Controls.Add(header);

            KeyDown += (s, e) => { if (e.KeyCode == Keys.F5) RefreshList(); };
            Load += (s, e) => RefreshList();
            FormClosing += (s, e) => SaveSize();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) _tip.Dispose();
            base.Dispose(disposing);
        }

        // ---- 一覧 ----

        private void RefreshList()
        {
            _folder.Text = _settings.DevFolder;
            _tip.RemoveAll();
            _tip.SetToolTip(_folder, _settings.DevFolder);

            List<string> names = null;
            string problem = null;
            try
            {
                names = NativeFolder.ListNormalFolders(_settings.DevFolder);
            }
            catch (Exception ex) when (UserException.IsExpected(ex))
            {
                problem = UserException.Describe(ex);
            }

            _openFolder.Enabled = _create.Enabled = problem == null;
            _count.Text = problem == null ? "プロジェクト（" + names.Count + "件）" : "プロジェクト";

            _list.SuspendLayout();
            while (_list.Controls.Count > 0) _list.Controls[0].Dispose();
            if (problem != null)
                _list.Controls.Add(Notice("開発フォルダを開けません。\n\n" + problem + "\n\n「変更」ボタンから、別の場所を選ぶこともできます。", Ui.Error));
            else if (names.Count == 0)
                _list.Controls.Add(Notice("まだプロジェクトがありません。\n\n「＋ 新規プロジェクト作成」を押して、最初のアプリを作りましょう。", Ui.SubText));
            else
                _list.Controls.Add(Rows(names));
            _list.ResumeLayout();
        }

        private static Label Notice(string text, Color color) => new Label
        {
            Text = text,
            ForeColor = color,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleCenter,
            UseMnemonic = false,
        };

        private Control Rows(List<string> names)
        {
            var table = Ui.Table(Ui.Fill, Ui.Auto, Ui.Auto);
            table.SuspendLayout();
            table.Padding = Ui.Pad(12, 4, 8, 4);
            table.CellPaint += (s, e) =>
            {
                using (var pen = new Pen(Ui.Line))
                    e.Graphics.DrawLine(pen, e.CellBounds.Left, e.CellBounds.Bottom - 1, e.CellBounds.Right, e.CellBounds.Bottom - 1);
            };
            for (var i = 0; i < names.Count; i++)
            {
                var name = names[i];
                var path = Path.Combine(_settings.DevFolder, name);
                var label = Ui.OneLine(name);
                _tip.SetToolTip(label, path);
                var code = Ui.Button("VSCodeで開く", (s, e) => OpenInVSCode(path));
                code.ForeColor = Ui.Accent;
                code.AccessibleName = name + " をVSCodeで開く";
                var explorer = Ui.Button("エクスプローラーで開く", (s, e) => Try(() => Launcher.OpenInExplorer(path)));
                explorer.AccessibleName = name + " をエクスプローラーで開く";
                table.Controls.Add(label, 0, i);
                table.Controls.Add(code, 1, i);
                table.Controls.Add(explorer, 2, i);
            }
            table.ResumeLayout();
            return table;
        }

        // ---- 操作 ----

        private void OnChangeFolder(object sender, EventArgs e)
        {
            if (SetupForm.Run(this, _settings)) RefreshList();
        }

        private void OnCreate(object sender, EventArgs e)
        {
            var path = NameForm.CreateProject(this, _settings.DevFolder);
            RefreshList();
            if (path == null) return;
            if (Ui.Ask(this, "プロジェクトを作成しました。\n" + path + "\n\nVSCodeで開きますか？")) OpenInVSCode(path);
        }

        private void OpenInVSCode(string projectFolder) => Try(() =>
        {
            var vscode = Launcher.FindVSCode(_settings.VSCodePath);
            if (vscode == null)
            {
                if (!Ui.Ask(this, "VSCodeが見つかりませんでした。\n\n" +
                                  "まだ入れていない場合は、VSCodeをインストールしてからもう一度お試しください。\n" +
                                  "すでに入っている場合は、VSCodeの場所を指定できます。\n\n場所を指定しますか？")) return;
                vscode = PathPickerForm.PickVSCode(this);
                if (vscode == null) return;
                _settings.VSCodePath = vscode;
                _settings.Save();
            }
            Launcher.OpenInVSCode(vscode, projectFolder);
        });

        private void Try(Action action)
        {
            try
            {
                action();
            }
            catch (Exception ex) when (UserException.IsExpected(ex))
            {
                Ui.ShowError(this, UserException.Describe(ex));
            }
        }

        // ---- ウィンドウサイズ ----

        private void RestoreSize()
        {
            var screen = Screen.PrimaryScreen.WorkingArea;
            var width = _settings.WindowWidth > 0 ? _settings.WindowWidth : 820;
            var height = _settings.WindowHeight > 0 ? _settings.WindowHeight : 580;
            Size = new Size(Math.Min(Ui.Px(Math.Min(width, 10000)), screen.Width), Math.Min(Ui.Px(Math.Min(height, 10000)), screen.Height));
        }

        private void SaveSize()
        {
            var size = WindowState == FormWindowState.Normal ? Size : RestoreBounds.Size;
            _settings.WindowWidth = Ui.ToLogical(size.Width);
            _settings.WindowHeight = Ui.ToLogical(size.Height);
            try
            {
                _settings.Save();
            }
            catch (Exception ex) when (UserException.IsExpected(ex))
            {
                // ウィンドウサイズは保存できなくても支障がないため、終了を妨げない
            }
        }
    }
}

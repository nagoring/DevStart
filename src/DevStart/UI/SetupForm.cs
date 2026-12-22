using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using DevStart.Core;

namespace DevStart.UI
{
    /// <summary>開発フォルダの設定画面（初回起動時と変更時の両方で使う）。</summary>
    internal sealed class SetupForm : Form
    {
        private readonly TextBox _path;
        private string _result;

        private SetupForm(string current)
        {
            var isFirst = current.Length == 0;
            Ui.SetupDialog(this, isFirst ? "DevStart - はじめの設定" : "開発フォルダの変更", 620, 330);
            if (isFirst)
            {
                StartPosition = FormStartPosition.CenterScreen;
                ShowInTaskbar = true;
            }
            else
            {
                ShowInTaskbar = false;
            }

            _path = new TextBox
            {
                Text = current,
                Anchor = AnchorStyles.Left | AnchorStyles.Right,
                Margin = Ui.Pad(4, 4, 4, 4),
                AccessibleName = "開発フォルダの場所",
            };

            var row = Ui.Table(Ui.Fill, Ui.Auto);
            row.Controls.Add(_path, 0, 0);
            row.Controls.Add(Ui.Button("フォルダを選ぶ...", OnBrowse), 1, 0);

            var body = Ui.Table(Ui.Fill);
            body.Padding = Ui.Pad(20, 18, 20, 0);
            body.Controls.Add(Ui.Text(isFirst ? "開発フォルダを決めましょう" : "新しい開発フォルダを選んでください", font: Ui.Title));
            body.Controls.Add(Ui.Text("開発フォルダは、これから作るアプリをまとめて入れておく場所です。\n" +
                                      "どのドライブでもかまいません。今使っているフォルダも選べます。"));
            body.Controls.Add(row);
            body.Controls.Add(Ui.Text("例： D:\\dev　（名前は「dev」がおすすめです。ない場合は新しく作れます）", Ui.SubText));
            if (!isFirst)
                body.Controls.Add(Ui.Text("今のフォルダやプロジェクトは、移動も削除もされません。", Ui.SubText));

            var ok = Ui.Button("この場所に決める", OnOk, primary: true);
            var cancel = Ui.Button(isFirst ? "終了" : "キャンセル", null);
            cancel.DialogResult = DialogResult.Cancel;
            Controls.Add(body);
            Controls.Add(Ui.ButtonBar(ok, cancel));
            AcceptButton = ok;
            CancelButton = cancel;
        }

        /// <summary>画面を表示し、決定されたら設定に保存する。取り消されたら false。</summary>
        public static bool Run(IWin32Window owner, AppSettings settings)
        {
            using (var form = new SetupForm(settings.DevFolder))
            {
                if (form.ShowDialog(owner) != DialogResult.OK) return false;
                settings.DevFolder = form._result;
            }
            try
            {
                settings.Save();
            }
            catch (Exception ex) when (UserException.IsExpected(ex))
            {
                Ui.ShowError(owner, "設定を保存できませんでした。次回の起動時にもう一度設定が必要です。\n\n" + UserException.Describe(ex));
            }
            return true;
        }

        private void OnBrowse(object sender, EventArgs e)
        {
            var picked = PathPickerForm.PickFolder(this, "開発フォルダを選ぶ", _path.Text);
            if (picked != null) _path.Text = picked;
        }

        private void OnOk(object sender, EventArgs e)
        {
            try
            {
                var folder = DevFolder.Normalize(_path.Text);
                if (!Directory.Exists(folder) && !File.Exists(folder) && Directory.Exists(Path.GetPathRoot(folder)))
                {
                    if (!Ui.Ask(this, "このフォルダはまだありません。新しく作りますか？\n\n" + folder)) return;
                    Directory.CreateDirectory(folder);
                }
                var problem = DevFolder.FindProblem(folder);
                if (problem != null) throw new UserException(problem);
                _result = folder;
                DialogResult = DialogResult.OK;
            }
            catch (Exception ex) when (UserException.IsExpected(ex))
            {
                Ui.ShowError(this, UserException.Describe(ex));
            }
        }
    }
}

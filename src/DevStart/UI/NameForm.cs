using System;
using System.Windows.Forms;
using DevStart.Core;

namespace DevStart.UI
{
    /// <summary>名前を1つ入力してフォルダを作る画面。新規プロジェクトと、開発フォルダの新規作成で使う。</summary>
    internal sealed class NameForm : Form
    {
        private readonly string _parent;
        private readonly Func<string, string, string> _create;
        private readonly TextBox _name;
        private readonly Label _target;
        private readonly Label _message;
        private readonly Button _ok;
        private readonly ToolTip _tip = new ToolTip();
        private string _result;

        private NameForm(string title, string nameLabel, string initialName, string parent, Func<string, string, string> create)
        {
            _parent = parent;
            _create = create;
            Ui.SetupDialog(this, title, 560, 270);
            ShowInTaskbar = false;

            _name = new TextBox
            {
                Text = initialName,
                Anchor = AnchorStyles.Left | AnchorStyles.Right,
                Margin = Ui.Pad(4, 4, 4, 4),
                MaxLength = 200,
                ImeMode = ImeMode.Off, // 半角英数字を推奨するため。日本語入力への切り替えは可能
                AccessibleName = nameLabel,
            };
            _target = Ui.OneLine("");
            _message = Ui.Text("");

            var body = Ui.Table(Ui.Fill);
            body.Padding = Ui.Pad(20, 16, 20, 0);
            body.Controls.Add(Ui.Text(nameLabel, font: Ui.Bold));
            body.Controls.Add(_name);
            body.Controls.Add(_message);
            body.Controls.Add(Ui.Text("作成先", font: Ui.Bold));
            body.Controls.Add(_target);

            _ok = Ui.Button("作成する", OnOk, primary: true);
            var cancel = Ui.Button("キャンセル", null);
            cancel.DialogResult = DialogResult.Cancel;
            Controls.Add(body);
            Controls.Add(Ui.ButtonBar(_ok, cancel));
            AcceptButton = _ok;
            CancelButton = cancel;

            _name.TextChanged += (s, e) => UpdateView();
            UpdateView();
        }

        /// <summary>新規プロジェクトを作る。作成したフォルダのパス、取り消されたら null。</summary>
        public static string CreateProject(IWin32Window owner, string devFolder) =>
            Run(owner, new NameForm("新規プロジェクト作成", "プロジェクト名", "", devFolder, ProjectCreator.Create));

        /// <summary>空のフォルダを作る（開発フォルダ用）。</summary>
        public static string CreateFolder(IWin32Window owner, string parent) =>
            Run(owner, new NameForm("新しいフォルダを作る", "フォルダ名", "dev", parent, (p, name) =>
            {
                var path = ProjectCreator.GetTargetPath(p, name);
                NativeFolder.CreateNew(path);
                return path;
            }));

        private static string Run(IWin32Window owner, NameForm form)
        {
            using (form) return form.ShowDialog(owner) == DialogResult.OK ? form._result : null;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) _tip.Dispose();
            base.Dispose(disposing);
        }

        private string EnteredName => _name.Text.Trim();

        private void UpdateView()
        {
            var name = EnteredName;
            var error = ProjectName.FindError(name);
            _ok.Enabled = error == null;

            var target = error == null ? System.IO.Path.Combine(_parent, name) : _parent;
            _target.Text = target;
            _tip.SetToolTip(_target, target);

            if (name.Length == 0)
                ShowMessage("半角の英数字、-（ハイフン）、_（アンダースコア）がおすすめです。例： memo-app", Ui.SubText);
            else if (error != null)
                ShowMessage(error, Ui.Error);
            else if (!ProjectName.IsRecommended(name))
                ShowMessage("この名前も使えますが、半角の英数字、-、_ だけにすると後で困りにくくなります。", Ui.Caution);
            else
                ShowMessage("この名前は使えます。", Ui.SubText);
        }

        private void ShowMessage(string text, System.Drawing.Color color)
        {
            _message.Text = text;
            _message.ForeColor = color;
        }

        private void OnOk(object sender, EventArgs e)
        {
            try
            {
                _result = _create(_parent, EnteredName);
                DialogResult = DialogResult.OK;
            }
            catch (Exception ex) when (UserException.IsExpected(ex))
            {
                Ui.ShowError(this, UserException.Describe(ex));
            }
        }
    }
}

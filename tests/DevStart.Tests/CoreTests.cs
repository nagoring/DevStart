using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Text;
using DevStart.Core;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace DevStart.Tests
{
    [TestClass]
    public class CoreTests
    {
        private string _root;

        [TestInitialize]
        public void SetUp()
        {
            // 日本語と空白を含む場所で試す
            _root = Path.Combine(Path.GetTempPath(), "DevStart テスト " + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_root);
        }

        [TestCleanup]
        public void TearDown()
        {
            // ジャンクションの先をたどって消さないよう、リンクは先に外す
            foreach (var d in new DirectoryInfo(_root).GetDirectories())
                if ((d.Attributes & FileAttributes.ReparsePoint) != 0) Directory.Delete(d.FullName, false);
            Directory.Delete(_root, true);
        }

        private string P(params string[] parts) => Path.Combine(new[] { _root }.Concat(parts).ToArray());

        // ---- プロジェクト名 ----

        [DataTestMethod]
        [DataRow("memo-app"), DataRow("memo_app2"), DataRow("メモ帳"), DataRow("my app"), DataRow("console"), DataRow("COM10"), DataRow("a.b")]
        public void 使える名前(string name) => Assert.IsNull(ProjectName.FindError(name));

        [DataTestMethod]
        [DataRow(null), DataRow(""), DataRow("   "), DataRow("."), DataRow(".."), DataRow("...")]
        [DataRow("..\\x"), DataRow("../x"), DataRow("a\\b"), DataRow("C:\\x"), DataRow("C:x"), DataRow("\\\\server\\x"), DataRow("/x")]
        [DataRow("a*"), DataRow("a?"), DataRow("a\"b"), DataRow("a<b"), DataRow("a|b"), DataRow("a\nb"), DataRow("app\n"), DataRow("a:stream")]
        [DataRow("app."), DataRow("app "), DataRow(" app")]
        [DataRow("CON"), DataRow("con"), DataRow("nul.txt"), DataRow("Com1"), DataRow("LPT9.x"), DataRow("COM¹"), DataRow("CONIN$"), DataRow("CON .txt")]
        public void 使えない名前(string name)
        {
            Assert.IsNotNull(ProjectName.FindError(name));
            Assert.ThrowsException<UserException>(() => ProjectCreator.Create(_root, name));
            Assert.AreEqual(0, Directory.GetFileSystemEntries(_root).Length);
        }

        [TestMethod]
        public void 長すぎる名前は使えない() => Assert.IsNotNull(ProjectName.FindError(new string('a', 51)));

        [TestMethod]
        public void 推奨文字の判定()
        {
            Assert.IsTrue(ProjectName.IsRecommended("memo-app_1"));
            Assert.IsFalse(ProjectName.IsRecommended("メモ"));
            Assert.IsFalse(ProjectName.IsRecommended("my app"));
        }

        // ---- 作成 ----

        [TestMethod]
        public void 新規作成で2ファイルだけ作られる()
        {
            var path = ProjectCreator.Create(_root, "memo-app");
            Assert.AreEqual(P("memo-app"), path);
            CollectionAssert.AreEquivalent(new[] { "CLAUDE.md", ".gitignore" },
                Directory.GetFileSystemEntries(path).Select(Path.GetFileName).ToArray());

            var claude = File.ReadAllBytes(Path.Combine(path, "CLAUDE.md"));
            Assert.AreEqual((byte)'#', claude[0], "BOMなし");
            StringAssert.Contains(Encoding.UTF8.GetString(claude), "本番サーバーへのSSH接続やデプロイを無断で行わない");
            var ignore = File.ReadAllText(Path.Combine(path, ".gitignore"));
            StringAssert.Contains(ignore, "\n.env.*\n!.env.example\n");
            Assert.IsFalse(ignore.Contains(".json"));
        }

        [TestMethod]
        public void 同名フォルダは上書きしない()
        {
            Directory.CreateDirectory(P("Memo-App"));
            File.WriteAllText(P("Memo-App", "CLAUDE.md"), "元の内容");
            Assert.ThrowsException<UserException>(() => ProjectCreator.Create(_root, "memo-app"));
            Assert.AreEqual("元の内容", File.ReadAllText(P("Memo-App", "CLAUDE.md")));
            Assert.AreEqual(1, Directory.GetFileSystemEntries(P("Memo-App")).Length);
        }

        [TestMethod]
        public void 同名ファイルがあっても上書きしない()
        {
            File.WriteAllText(P("memo"), "x");
            Assert.ThrowsException<UserException>(() => ProjectCreator.Create(_root, "memo"));
            Assert.AreEqual("x", File.ReadAllText(P("memo")));
        }

        [TestMethod]
        public void 開発フォルダが消えていたら作らない()
        {
            Assert.ThrowsException<DirectoryNotFoundException>(() => ProjectCreator.Create(P("missing"), "app"));
            Assert.IsFalse(Directory.Exists(P("missing")));
        }

        // ---- 一覧 ----

        [TestMethod]
        public void 一覧は直下の通常フォルダだけ()
        {
            Directory.CreateDirectory(P("b-app", "nested"));
            Directory.CreateDirectory(P("A-app"));
            Directory.CreateDirectory(P("日本語 アプリ"));
            File.WriteAllText(P("file.txt"), "");
            Directory.CreateDirectory(P("hidden")).Attributes |= FileAttributes.Hidden;
            Directory.CreateDirectory(P("system")).Attributes |= FileAttributes.System;
            using (var p = Process.Start(new ProcessStartInfo("cmd.exe",
                       "/c mklink /J \"" + P("junction") + "\" \"" + P("b-app") + "\"") { UseShellExecute = false, CreateNoWindow = true }))
                p.WaitForExit();
            Assert.IsTrue(Directory.Exists(P("junction", "nested")), "前提：ジャンクションが作れている");

            CollectionAssert.AreEqual(new[] { "A-app", "b-app", "日本語 アプリ" }, NativeFolder.ListNormalFolders(_root));
        }

        // ---- 開発フォルダ ----

        [DataTestMethod]
        [DataRow(@"D:\dev", @"D:\dev"), DataRow(@" D:\dev\ ", @"D:\dev"), DataRow("\"D:\\my dev\"", @"D:\my dev")]
        [DataRow(@"D:/dev", @"D:\dev"), DataRow(@"E:\", @"E:\"), DataRow(@"C:\Users\太郎\Projects", @"C:\Users\太郎\Projects")]
        public void 開発フォルダの正規化(string input, string expected) => Assert.AreEqual(expected, DevFolder.Normalize(input));

        [DataTestMethod]
        [DataRow(""), DataRow("dev"), DataRow(@"\dev"), DataRow("D:dev"), DataRow(@"D:\a|b"), DataRow(@"D:\a:b"), DataRow(@"\\?\C:\dev"), DataRow(@"\\.\C:\dev")]
        public void 開発フォルダに使えない入力(string input) =>
            Assert.ThrowsException<UserException>(() => DevFolder.Normalize(input));

        [TestMethod]
        public void 存在しない開発フォルダは日本語で案内()
        {
            StringAssert.Contains(DevFolder.FindProblem(P("missing")), "見つかりません");
            Assert.IsNull(DevFolder.FindProblem(_root));
        }

        [TestMethod]
        public void ドライブ直下でも作成先を計算できる() =>
            Assert.AreEqual(@"E:\memo-app", ProjectCreator.GetTargetPath(@"E:\", "memo-app"));

        // ---- アクセスできないフォルダ ----

        private static void WithDenied(string folder, FileSystemRights rights, Action action)
        {
            var info = new DirectoryInfo(folder);
            var rule = new FileSystemAccessRule(WindowsIdentity.GetCurrent().User, rights, AccessControlType.Deny);
            var acl = info.GetAccessControl(AccessControlSections.Access);
            acl.AddAccessRule(rule);
            info.SetAccessControl(acl);
            try { action(); }
            finally
            {
                acl.RemoveAccessRule(rule);
                info.SetAccessControl(acl);
            }
        }

        [TestMethod]
        public void 読めない開発フォルダは日本語で案内()
        {
            var dir = Directory.CreateDirectory(P("denied")).FullName;
            WithDenied(dir, FileSystemRights.ListDirectory, () => StringAssert.Contains(DevFolder.FindProblem(dir), "権限がありません"));
        }

        [TestMethod]
        public void 書き込めない開発フォルダでは作成に失敗し何も残らない()
        {
            var dir = Directory.CreateDirectory(P("readonly")).FullName;
            WithDenied(dir, FileSystemRights.CreateDirectories, () =>
            {
                var ex = Assert.ThrowsException<UnauthorizedAccessException>(() => ProjectCreator.Create(dir, "app"));
                StringAssert.Contains(UserException.Describe(ex), "権限がありません");
            });
            Assert.AreEqual(0, Directory.GetFileSystemEntries(dir).Length);
        }

        // ---- 設定 ----

        [TestMethod]
        public void 設定を保存して読み戻せる()
        {
            var file = P("config", "settings.ini");
            var s = AppSettings.Load(file);
            Assert.AreEqual("", s.DevFolder);
            s.DevFolder = @"D:\開発 a=b";
            s.VSCodePath = @"D:\VS Code\Code.exe";
            s.WindowWidth = 900;
            s.Save();
            s.WindowHeight = 600;
            s.Save(); // 上書き保存

            var r = AppSettings.Load(file);
            Assert.AreEqual(@"D:\開発 a=b", r.DevFolder);
            Assert.AreEqual(@"D:\VS Code\Code.exe", r.VSCodePath);
            Assert.AreEqual(900, r.WindowWidth);
            Assert.AreEqual(600, r.WindowHeight);
            Assert.AreEqual(1, Directory.GetFiles(P("config")).Length, "一時ファイルが残らない");
        }

        [TestMethod]
        public void 壊れた設定は未設定として扱う()
        {
            File.WriteAllText(P("s.ini"), "ごみ\n=\nWindowWidth=abc\n");
            var s = AppSettings.Load(P("s.ini"));
            Assert.AreEqual("", s.DevFolder);
            Assert.AreEqual(0, s.WindowWidth);
        }

        // ---- VSCode ----

        [TestMethod]
        public void PATHからVSCodeを見つける()
        {
            Directory.CreateDirectory(P("VS Code", "bin"));
            File.WriteAllText(P("VS Code", "Code.exe"), "");
            var none = new string[0];
            Assert.AreEqual(P("VS Code", "Code.exe"), Launcher.FindVSCode("", none, @"C:\x;bad|\bin;bin;" + P("VS Code", "bin")));
            Assert.IsNull(Launcher.FindVSCode(P("gone", "Code.exe"), none, @"C:\Windows"));
            Assert.AreEqual(P("VS Code", "Code.exe"), Launcher.FindVSCode(P("VS Code", "Code.exe"), none, null));
        }

        [TestMethod]
        public void VSCode以外のexeは受け付けない() =>
            Assert.IsFalse(Launcher.IsVSCode(Path.Combine(Environment.SystemDirectory, "notepad.exe")));

        [DllImport("shell32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern IntPtr CommandLineToArgvW(string cmd, out int count);

        [DataTestMethod]
        [DataRow(@"D:\dev\memo-app"), DataRow(@"D:\開発 フォルダ\メモ アプリ"), DataRow(@"D:\a & calc\b^%PATH%"), DataRow(@"D:\a b\"), DataRow("a\\\"b")]
        public void 引数は1つのまま渡る(string path)
        {
            var info = Launcher.CreateVSCodeStartInfo(@"C:\x\Code.exe", path);
            var ptr = CommandLineToArgvW("x " + info.Arguments, out var count);
            Assert.AreEqual(3, count);
            Assert.AreEqual("--new-window", Marshal.PtrToStringUni(Marshal.ReadIntPtr(ptr, IntPtr.Size)));
            Assert.AreEqual(path, Marshal.PtrToStringUni(Marshal.ReadIntPtr(ptr, IntPtr.Size * 2)));
            Assert.IsFalse(info.UseShellExecute);
        }
    }
}

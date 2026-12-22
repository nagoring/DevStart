using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;

namespace DevStart.Core
{
    /// <summary>VSCodeとエクスプローラーの起動。cmd.exeなどのシェルは経由しない。</summary>
    internal static class Launcher
    {
        private static readonly string[] VSCodeNames = { "Code.exe", "Code - Insiders.exe" };

        /// <summary>VSCodeの実行ファイルとして受け付けてよいか。</summary>
        public static bool IsVSCode(string path)
        {
            try
            {
                return !string.IsNullOrWhiteSpace(path) && Path.IsPathRooted(path) &&
                       VSCodeNames.Contains(Path.GetFileName(path), StringComparer.OrdinalIgnoreCase) &&
                       File.Exists(path);
            }
            catch (ArgumentException)
            {
                return false;
            }
        }

        /// <summary>VSCodeを探す。見つからなければ null。レジストリは参照しない。</summary>
        public static string FindVSCode(string configuredPath) =>
            FindVSCode(configuredPath, StandardLocations(), Environment.GetEnvironmentVariable("PATH"));

        internal static string FindVSCode(string configuredPath, IEnumerable<string> standardLocations, string pathVariable) =>
            new[] { configuredPath }
                .Concat(standardLocations)
                .Concat(FromPathVariable(pathVariable))
                .FirstOrDefault(IsVSCode);

        private static IEnumerable<string> StandardLocations()
        {
            var parents = new[]
            {
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs"),
                Environment.GetEnvironmentVariable("ProgramW6432"),
                Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
                Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),
            };
            return parents.Where(p => !string.IsNullOrEmpty(p)).Select(p => Path.Combine(p, "Microsoft VS Code", "Code.exe"));
        }

        // PATHには「...\Microsoft VS Code\bin」が登録されるので、その1つ上のCode.exeを使う
        private static IEnumerable<string> FromPathVariable(string pathVariable)
        {
            foreach (var entry in (pathVariable ?? "").Split(';'))
            {
                var dir = entry.Trim().Trim('"').TrimEnd('\\');
                if (!dir.EndsWith(@"\bin", StringComparison.OrdinalIgnoreCase)) continue;
                if (dir.IndexOfAny(Path.GetInvalidPathChars()) >= 0) continue;
                var parent = Path.GetDirectoryName(dir);
                if (string.IsNullOrEmpty(parent)) continue;
                foreach (var name in VSCodeNames) yield return Path.Combine(parent, name);
            }
        }

        public static void OpenInVSCode(string vscodePath, string projectFolder)
        {
            RequireFolder(projectFolder);
            Start(CreateVSCodeStartInfo(vscodePath, projectFolder), "VSCode");
        }

        internal static ProcessStartInfo CreateVSCodeStartInfo(string vscodePath, string projectFolder)
        {
            var info = new ProcessStartInfo(vscodePath)
            {
                Arguments = "--new-window " + QuoteArgument(projectFolder),
                UseShellExecute = false,
                WorkingDirectory = Path.GetDirectoryName(vscodePath),
            };
            // VSCodeのターミナルなどから起動された場合に引き継がれると、VSCodeが画面を開かなくなる
            info.EnvironmentVariables.Remove("ELECTRON_RUN_AS_NODE");
            return info;
        }

        public static void OpenInExplorer(string folder)
        {
            RequireFolder(folder);
            var windows = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
            // explorer.exeは独自の引数解釈をする（カンマも区切りになる）ため、必ず引用符で囲む。
            // Windowsのパスに引用符は含められないので、途中で閉じられることはない。
            Start(new ProcessStartInfo(Path.Combine(windows, "explorer.exe"), "\"" + folder + "\"")
            {
                UseShellExecute = false,
                WorkingDirectory = windows,
            }, "エクスプローラー");
        }

        private static void RequireFolder(string folder)
        {
            if (!Directory.Exists(folder))
                throw new UserException("フォルダが見つかりません。\n" + folder + "\n\n「一覧を更新」を押して確認してください。");
        }

        private static void Start(ProcessStartInfo info, string displayName)
        {
            try
            {
                using (Process.Start(info)) { }
            }
            catch (System.ComponentModel.Win32Exception ex)
            {
                throw new UserException(displayName + "を起動できませんでした。\n詳細：" + ex.Message, ex);
            }
        }

        /// <summary>
        /// 1つの引数として正しく渡るように引用符で囲む（Windows標準の引数解釈規則に従う）。
        /// .NET Framework 4.8にはProcessStartInfo.ArgumentListがないため用意している。
        /// </summary>
        internal static string QuoteArgument(string value)
        {
            var sb = new StringBuilder("\"");
            var backslashes = 0;
            foreach (var c in value)
            {
                if (c == '\\') { backslashes++; continue; }
                sb.Append('\\', c == '"' ? backslashes * 2 + 1 : backslashes).Append(c);
                backslashes = 0;
            }
            return sb.Append('\\', backslashes * 2).Append('"').ToString();
        }
    }
}

using System;
using System.Globalization;
using System.IO;
using System.Text;

namespace DevStart.Core
{
    /// <summary>
    /// アプリの設定。%APPDATA%\DevStart\settings.ini に「キー=値」のテキストで保存する。
    /// レジストリは使わない。秘密情報は保存しない。
    /// </summary>
    internal sealed class AppSettings
    {
        public string DevFolder { get; set; } = "";
        public string VSCodePath { get; set; } = "";
        public int WindowWidth { get; set; }
        public int WindowHeight { get; set; }

        private readonly string _file;

        private AppSettings(string file) { _file = file; }

        /// <summary>環境変数 DEVSTART_CONFIG_DIR があればそこを使う（動作確認用）。</summary>
        public static string DefaultFile
        {
            get
            {
                var dir = Environment.GetEnvironmentVariable("DEVSTART_CONFIG_DIR");
                if (string.IsNullOrWhiteSpace(dir))
                    dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "DevStart");
                return Path.Combine(dir, "settings.ini");
            }
        }

        public static AppSettings Load(string file)
        {
            var s = new AppSettings(file);
            if (!File.Exists(file)) return s;

            foreach (var line in File.ReadAllLines(file, Encoding.UTF8))
            {
                var i = line.IndexOf('=');
                if (i <= 0) continue;
                var value = line.Substring(i + 1).Trim();
                switch (line.Substring(0, i).Trim())
                {
                    case "DevFolder": s.DevFolder = value; break;
                    case "VSCodePath": s.VSCodePath = value; break;
                    case "WindowWidth": s.WindowWidth = ParseInt(value); break;
                    case "WindowHeight": s.WindowHeight = ParseInt(value); break;
                }
            }
            return s;
        }

        public void Save()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_file));
            var text = "DevFolder=" + DevFolder + "\r\n" +
                       "VSCodePath=" + VSCodePath + "\r\n" +
                       "WindowWidth=" + WindowWidth.ToString(CultureInfo.InvariantCulture) + "\r\n" +
                       "WindowHeight=" + WindowHeight.ToString(CultureInfo.InvariantCulture) + "\r\n";

            // 書き込み途中で中断しても元の設定が壊れないよう、別名で書いてから置き換える
            var temp = _file + ".tmp";
            File.WriteAllText(temp, text, new UTF8Encoding(false));
            if (File.Exists(_file)) File.Replace(temp, _file, null);
            else File.Move(temp, _file);
        }

        private static int ParseInt(string value) =>
            int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var n) ? n : 0;
    }
}

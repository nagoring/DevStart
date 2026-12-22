using System;
using System.IO;
using System.Text;

namespace DevStart.Core
{
    internal static class ProjectCreator
    {
        /// <summary>作成先のパスを求める。必ず開発フォルダの直下になることを確認する。</summary>
        public static string GetTargetPath(string devFolder, string name)
        {
            var error = ProjectName.FindError(name);
            if (error != null) throw new UserException(error);

            var parent = DevFolder.Normalize(devFolder);
            var target = Path.GetFullPath(Path.Combine(parent, name));

            // 名前のチェックをすり抜けた場合の二重の守り
            if (!string.Equals(Path.GetDirectoryName(target), parent, StringComparison.OrdinalIgnoreCase) ||
                !string.Equals(Path.GetFileName(target), name, StringComparison.Ordinal))
                throw new UserException("開発フォルダの外側にはプロジェクトを作成できません。");
            return target;
        }

        /// <summary>プロジェクトを新規作成し、そのパスを返す。既存のものは決して上書きしない。</summary>
        public static string Create(string devFolder, string name)
        {
            var target = GetTargetPath(devFolder, name);
            NativeFolder.CreateNew(target);
            try
            {
                WriteNew(Path.Combine(target, "CLAUDE.md"), Templates.ClaudeMd);
                WriteNew(Path.Combine(target, ".gitignore"), Templates.GitIgnore);
            }
            catch (Exception ex) when (UserException.IsExpected(ex))
            {
                throw new UserException(
                    "フォルダは作成しましたが、最初のファイルを書き込めませんでした。\n" +
                    "場所：" + target + "\n\n" + UserException.Describe(ex), ex);
            }
            return target;
        }

        private static void WriteNew(string file, string text)
        {
            using (var stream = new FileStream(file, FileMode.CreateNew, FileAccess.Write))
            using (var writer = new StreamWriter(stream, new UTF8Encoding(false)))
                writer.Write(text.Replace("\r\n", "\n"));
        }
    }
}

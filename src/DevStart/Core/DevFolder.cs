using System;
using System.IO;

namespace DevStart.Core
{
    /// <summary>開発フォルダ（プロジェクトを並べる親フォルダ）の場所の検証。</summary>
    internal static class DevFolder
    {
        // Windowsの従来のパス長制限（約260文字）に対し、中のファイルの分を残しておく
        private const int MaxLength = 150;

        /// <summary>入力されたパスを整える。使えない場合は日本語メッセージ付きの例外を投げる。</summary>
        public static string Normalize(string input)
        {
            var text = (input ?? "").Trim().Trim('"').Trim();
            if (text.Length == 0) throw new UserException("開発フォルダの場所を指定してください。");

            var hasDrive = text.Length >= 3 && IsLetter(text[0]) && text[1] == ':' && (text[2] == '\\' || text[2] == '/');
            var isNetwork = text.StartsWith(@"\\") && !text.StartsWith(@"\\?\") && !text.StartsWith(@"\\.\");
            if (!hasDrive && !isNetwork)
                throw new UserException("「D:\\dev」のように、ドライブ名から始まる場所を指定してください。");

            string full;
            try
            {
                full = Path.GetFullPath(text);
            }
            catch (Exception ex) when (ex is ArgumentException || ex is NotSupportedException || ex is IOException)
            {
                throw new UserException("フォルダの場所として使えない文字が含まれているか、長すぎます。", ex);
            }

            if (full.Length > Path.GetPathRoot(full).Length) full = full.TrimEnd('\\');
            if (full.Length > MaxLength) throw new UserException("フォルダの場所（パス）が長すぎます。もっと短い場所を選んでください。");
            return full;
        }

        /// <summary>フォルダを開けるか確認する。問題がなければ null、あれば日本語の説明を返す。</summary>
        public static string FindProblem(string folder)
        {
            try
            {
                NativeFolder.ListNormalFolders(Normalize(folder));
                return null;
            }
            catch (Exception ex) when (UserException.IsExpected(ex))
            {
                return UserException.Describe(ex);
            }
        }

        private static bool IsLetter(char c) => (c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z');
    }
}

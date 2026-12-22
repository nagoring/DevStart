using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace DevStart.Core
{
    /// <summary>プロジェクト名（＝フォルダ名）の入力チェック。</summary>
    internal static class ProjectName
    {
        private const int MaxLength = 50;

        private static readonly Regex Recommended = new Regex(@"\A[A-Za-z0-9_-]+\z");
        private static readonly Regex Reserved = new Regex(
            @"\A(CON|PRN|AUX|NUL|CONIN\$|CONOUT\$|(COM|LPT)[0-9\u00B9\u00B2\u00B3])\s*(\..*)?\z",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        /// <summary>使えない名前なら日本語の説明を返す。使えるなら null。</summary>
        public static string FindError(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return "プロジェクト名を入力してください。";
            if (name.IndexOfAny(new[] { '\\', '/', ':' }) >= 0)
                return "名前だけを入力してください（\\ / : は使えません）。";
            if (name.Any(c => char.IsControl(c)) || name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
                return "使えない文字が含まれています（* ? \" < > | など）。";
            if (name.Trim('.', ' ').Length == 0) return "「.」だけの名前は使えません。";
            if (name != name.Trim()) return "名前の最初と最後に空白は使えません。";
            if (name.EndsWith(".")) return "名前の最後に「.」は使えません。";
            if (Reserved.IsMatch(name)) return "この名前はWindowsが特別に使うため、使えません。";
            if (name.Length > MaxLength) return "名前が長すぎます（" + MaxLength + "文字まで）。";
            return null;
        }

        /// <summary>推奨する文字（半角英数字・ハイフン・アンダースコア）だけか。</summary>
        public static bool IsRecommended(string name) => Recommended.IsMatch(name);
    }
}

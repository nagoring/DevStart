using System;
using System.IO;

namespace DevStart.Core
{
    /// <summary>利用者にそのまま見せられる日本語メッセージを持つ例外。</summary>
    internal sealed class UserException : Exception
    {
        public UserException(string message, Exception inner = null) : base(message, inner) { }

        /// <summary>ファイル操作で起きる例外を、日本語の説明に変換する。</summary>
        public static string Describe(Exception ex)
        {
            switch (ex)
            {
                case UserException _:
                    return ex.Message;
                case UnauthorizedAccessException _:
                    return "この場所を使う権限がありません。別の場所を選んでください。";
                case DirectoryNotFoundException _:
                case FileNotFoundException _:
                case DriveNotFoundException _:
                    return "フォルダが見つかりません。移動や削除、ドライブの取り外しがないか確認してください。";
                case PathTooLongException _:
                    return "フォルダの場所（パス）が長すぎます。もっと短い場所を選んでください。";
                default:
                    return "処理に失敗しました。\n詳細：" + ex.Message;
            }
        }

        /// <summary>想定内の（＝アプリを続行してよい）ファイル操作エラーかどうか。</summary>
        public static bool IsExpected(Exception ex) =>
            ex is UserException || ex is IOException || ex is UnauthorizedAccessException ||
            ex is System.ComponentModel.Win32Exception;
    }
}

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Runtime.InteropServices;

namespace DevStart.Core
{
    /// <summary>.NET標準のAPIでは判別できない部分だけ、Windows APIを直接使う。</summary>
    internal static class NativeFolder
    {
        private const int ErrorFileNotFound = 2;
        private const int ErrorPathNotFound = 3;
        private const int ErrorAccessDenied = 5;
        private const int ErrorNoMoreFiles = 18;
        private const int ErrorAlreadyExists = 183;
        private const int ErrorDirectory = 267;

        // シンボリックリンクやジャンクションのように「別の場所を指す」ことを示すビット。
        // OneDriveの通常フォルダもリパースポイントだが、このビットは立たないので区別できる。
        private const uint NameSurrogateBit = 0x20000000;

        private static readonly IntPtr InvalidHandle = new IntPtr(-1);

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct FindData
        {
            public FileAttributes Attributes;
            public System.Runtime.InteropServices.ComTypes.FILETIME CreationTime;
            public System.Runtime.InteropServices.ComTypes.FILETIME LastAccessTime;
            public System.Runtime.InteropServices.ComTypes.FILETIME LastWriteTime;
            public uint SizeHigh;
            public uint SizeLow;
            public uint ReparseTag;
            public uint Reserved1;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)] public string FileName;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 14)] public string AlternateFileName;
        }

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true, EntryPoint = "FindFirstFileW")]
        private static extern IntPtr FindFirstFile(string fileName, out FindData data);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true, EntryPoint = "FindNextFileW")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool FindNextFile(IntPtr handle, out FindData data);

        [DllImport("kernel32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool FindClose(IntPtr handle);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true, EntryPoint = "CreateDirectoryW")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool CreateDirectory(string path, IntPtr securityAttributes);

        /// <summary>直下の通常フォルダ名を返す。隠し・システム・リンクのフォルダは含めない。</summary>
        public static List<string> ListNormalFolders(string folder)
        {
            var names = new List<string>();
            var handle = FindFirstFile(Path.Combine(folder, "*"), out var data);
            if (handle == InvalidHandle)
            {
                var error = Marshal.GetLastWin32Error();
                if (error == ErrorFileNotFound) return names; // 空のドライブ直下
                throw ToException(error);
            }
            try
            {
                do
                {
                    if (IsNormalFolder(data)) names.Add(data.FileName);
                } while (FindNextFile(handle, out data));

                var error = Marshal.GetLastWin32Error();
                if (error != ErrorNoMoreFiles) throw ToException(error);
            }
            finally
            {
                FindClose(handle);
            }
            names.Sort(StringComparer.CurrentCultureIgnoreCase);
            return names;
        }

        private static bool IsNormalFolder(FindData d)
        {
            if ((d.Attributes & FileAttributes.Directory) == 0) return false;
            if ((d.Attributes & (FileAttributes.Hidden | FileAttributes.System)) != 0) return false;
            if (d.FileName == "." || d.FileName == "..") return false;
            var isLink = (d.Attributes & FileAttributes.ReparsePoint) != 0 && (d.ReparseTag & NameSurrogateBit) != 0;
            return !isLink;
        }

        /// <summary>
        /// 新しいフォルダを1つ作る。同名のものが既にあれば必ず失敗する
        /// （Directory.CreateDirectoryは既存でも成功してしまうため使わない）。
        /// </summary>
        public static void CreateNew(string path)
        {
            if (CreateDirectory(path, IntPtr.Zero)) return;
            var error = Marshal.GetLastWin32Error();
            if (error == ErrorAlreadyExists)
                throw new UserException("同じ名前のフォルダまたはファイルが既にあります。別の名前にしてください。");
            throw ToException(error);
        }

        private static Exception ToException(int error)
        {
            switch (error)
            {
                case ErrorFileNotFound:
                case ErrorPathNotFound:
                case ErrorDirectory:
                    return new DirectoryNotFoundException();
                case ErrorAccessDenied:
                    return new UnauthorizedAccessException();
                default:
                    return new IOException(new Win32Exception(error).Message);
            }
        }
    }
}

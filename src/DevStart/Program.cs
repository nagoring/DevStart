using System;
using System.Windows.Forms;
using DevStart.Core;
using DevStart.UI;

namespace DevStart
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += (s, e) => Ui.ShowError(null, UserException.Describe(e.Exception));

            AppSettings settings;
            try
            {
                settings = AppSettings.Load(AppSettings.DefaultFile);
            }
            catch (Exception ex) when (UserException.IsExpected(ex))
            {
                Ui.ShowError(null, "設定ファイルを読み込めませんでした。\n" + AppSettings.DefaultFile + "\n\n" + ex.Message);
                return;
            }

            if (settings.DevFolder.Length == 0 && !SetupForm.Run(null, settings)) return;
            Application.Run(new MainForm(settings));
        }
    }
}

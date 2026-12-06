using System;
using System.Threading;
using System.Windows.Forms;
using _4RTools.Utils;

namespace _4RTools
{
    internal static class Program
    {
        /// <summary>
        /// Ponto de entrada principal para o aplicativo.
        /// </summary>
        [STAThread]
        static int Main(string[] args)
        {
            if (Model.AureumVoter.AureumVoterCli.ShouldHandleCliArgs(args))
            {
                return Model.AureumVoter.AureumVoterCli.Run(args);
            }

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);

            Application.ThreadException += OnThreadException;
            AppDomain.CurrentDomain.UnhandledException += OnUnhandledException;

            Model.AppSettings startupSettings = Model.AppSettings.Load();
            LocalizationManager.SetLanguage(startupSettings.Language);

            using (Forms.AutoPatcher patcher = new Forms.AutoPatcher())
            {
                patcher.ShowDialog();
                if (patcher.UpdateApplied)
                {
                    return 0;
                }
            }

            using (Forms.ClientUpdaterForm updater = new Forms.ClientUpdaterForm())
            {
                updater.ShowDialog();
            }

            Application.Run(new Forms.MultiAccountShellForm());
            return 0;
        }

        private static void OnThreadException(object sender, ThreadExceptionEventArgs e)
        {
            Logger.Error("Program", "Unhandled UI thread exception", e.Exception);
        }

        private static void OnUnhandledException(object sender, UnhandledExceptionEventArgs e)
        {
            Logger.Error("Program", "Unhandled domain exception", e.ExceptionObject as Exception);
        }
    }
}

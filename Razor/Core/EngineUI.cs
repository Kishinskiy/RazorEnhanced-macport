using System;
using System.IO;
using System.Threading;
using System.Windows.Forms;

namespace Assistant
{
    /// <summary>
    /// UI references kept out of Assistant.Engine so loading the plugin entry
    /// type does not resolve WinForms assemblies before the plugin can preload
    /// the headless-compatible Mono framework copies from its own bundle.
    /// </summary>
    internal static class EngineUI
    {
        internal static MainForm MainWindow { get { return MainWnd; } }
        internal static Form ActiveWindow { get { return m_ActiveWnd; } set { m_ActiveWnd = value; } }

        public static MainForm MainWnd;
        private static Form m_ActiveWnd;

        internal static void ApplicationThreadException(object sender, ThreadExceptionEventArgs e)
        {
            if (e.Exception is FileNotFoundException || e.Exception is FileLoadException || e.Exception is BadImageFormatException)
            {
                if (EngineUI.MainWindow != null)
                    EngineUI.MainWindow.DisableRecorder();
            }
            else
            {
                Engine.LogCrash(e.Exception);
            }
        }
    }
}

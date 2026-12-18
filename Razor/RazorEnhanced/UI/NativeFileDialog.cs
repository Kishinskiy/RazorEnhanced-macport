using System;
using System.Diagnostics;
using System.IO;
using System.Windows.Forms;

namespace RazorEnhanced.UI
{
    /// <summary>
    /// Native macOS file/folder panels used in place of Mono WinForms dialogs
    /// (which require X11 / cannot be constructed headlessly).
    /// </summary>
    internal static class MacFileDialogHelper
    {
        internal static string RunOsaScript(string script, out string error)
        {
            error = null;
            try
            {
                using Process p = new();
                p.StartInfo = new ProcessStartInfo
                {
                    FileName = "/usr/bin/osascript",
                    Arguments = "-e " + Quote(script),
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    CreateNoWindow = true
                };
                p.Start();
                string output = p.StandardOutput.ReadToEnd().Trim();
                error = p.StandardError.ReadToEnd().Trim();
                p.WaitForExit(120000);
                if (p.ExitCode != 0)
                {
                    if (string.IsNullOrEmpty(error))
                        error = "cancelled";
                    return null;
                }
                return string.IsNullOrEmpty(output) ? null : output;
            }
            catch (Exception e)
            {
                error = e.Message;
                return null;
            }
        }

        private static string Quote(string s)
        {
            return "'" + (s ?? "").Replace("'", "'\\''") + "'";
        }

        internal static string EscapeAppleScript(string s)
        {
            return (s ?? "").Replace("\\", "\\\\").Replace("\"", "\\\"");
        }
    }

    internal class NativeOpenFileDialog
    {
        public string Filter { get; set; } = "";
        public string InitialDirectory { get; set; } = "";
        public string FileName { get; set; } = "";
        public string DefaultExt { get; set; } = "";
        public string Title { get; set; } = "";
        public bool RestoreDirectory { get; set; }

        public DialogResult ShowDialog()
        {
            return ShowDialog(null);
        }

        public DialogResult ShowDialog(IWin32Window owner)
        {
            string prompt = string.IsNullOrEmpty(Title) ? "Select file" : Title;
            string dir = InitialDirectory;
            if (string.IsNullOrEmpty(dir))
                dir = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            string script = "set chosenFile to choose file with prompt \"" + MacFileDialogHelper.EscapeAppleScript(prompt) + "\"";
            if (!string.IsNullOrEmpty(dir))
                script += " default location (POSIX file \"" + MacFileDialogHelper.EscapeAppleScript(dir) + "\")";
            script += "\nPOSIX path of chosenFile";
            string path = MacFileDialogHelper.RunOsaScript(script, out _);
            if (string.IsNullOrEmpty(path))
                return DialogResult.Cancel;
            FileName = path;
            return DialogResult.OK;
        }
    }

    internal class NativeSaveFileDialog
    {
        public string Filter { get; set; } = "";
        public string InitialDirectory { get; set; } = "";
        public string FileName { get; set; } = "";
        public string DefaultExt { get; set; } = "";
        public string Title { get; set; } = "";
        public bool RestoreDirectory { get; set; }

        public DialogResult ShowDialog()
        {
            return ShowDialog(null);
        }

        public DialogResult ShowDialog(IWin32Window owner)
        {
            string prompt = string.IsNullOrEmpty(Title) ? "Save file" : Title;
            string name = string.IsNullOrEmpty(FileName) ? "Untitled" : Path.GetFileName(FileName);
            string script = "set chosenFile to choose file name with prompt \"" + MacFileDialogHelper.EscapeAppleScript(prompt) + "\" default name \"" + MacFileDialogHelper.EscapeAppleScript(name) + "\"";
            if (!string.IsNullOrEmpty(InitialDirectory))
                script += " default location (POSIX file \"" + MacFileDialogHelper.EscapeAppleScript(InitialDirectory) + "\")";
            script += "\nPOSIX path of chosenFile";
            string path = MacFileDialogHelper.RunOsaScript(script, out _);
            if (string.IsNullOrEmpty(path))
                return DialogResult.Cancel;
            FileName = path;
            return DialogResult.OK;
        }
    }

    internal class NativeFolderBrowserDialog
    {
        public string Description { get; set; } = "";
        public string SelectedPath { get; set; } = "";
        public bool ShowNewFolderButton { get; set; } = true;

        public DialogResult ShowDialog()
        {
            return ShowDialog(null);
        }

        public DialogResult ShowDialog(IWin32Window owner)
        {
            string prompt = string.IsNullOrEmpty(Description) ? "Select folder" : Description;
            string script = "set chosenFolder to choose folder with prompt \"" + MacFileDialogHelper.EscapeAppleScript(prompt) + "\"";
            if (!string.IsNullOrEmpty(SelectedPath) && Directory.Exists(SelectedPath))
                script += " default location (POSIX file \"" + MacFileDialogHelper.EscapeAppleScript(SelectedPath) + "\")";
            script += "\nPOSIX path of chosenFolder";
            string path = MacFileDialogHelper.RunOsaScript(script, out _);
            if (string.IsNullOrEmpty(path))
                return DialogResult.Cancel;
            SelectedPath = path.TrimEnd('/');
            return DialogResult.OK;
        }
    }
}

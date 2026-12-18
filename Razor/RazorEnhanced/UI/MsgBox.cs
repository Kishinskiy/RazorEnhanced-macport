using System;
using System.Drawing;
using System.Windows.Forms;

namespace RazorEnhanced.UI
{
    /// <summary>
    /// Drop-in replacement for System.Windows.Forms.MessageBox used in
    /// native macOS mode. It routes through the headless RE_MessageBox form
    /// so the native SwiftUI host renders the dialog.
    /// </summary>
    internal static class MsgBox
    {
        public static DialogResult Show(string text)
        {
            return Show(null, text, "", MessageBoxButtons.OK, MessageBoxIcon.None);
        }

        public static DialogResult Show(string text, string caption)
        {
            return Show(null, text, caption, MessageBoxButtons.OK, MessageBoxIcon.None);
        }

        public static DialogResult Show(string text, string caption, MessageBoxButtons buttons)
        {
            return Show(null, text, caption, buttons, MessageBoxIcon.None);
        }

        public static DialogResult Show(string text, string caption, MessageBoxButtons buttons, MessageBoxIcon icon)
        {
            return Show(null, text, caption, buttons, icon);
        }

        public static DialogResult Show(IWin32Window owner, string text)
        {
            return Show(owner, text, "", MessageBoxButtons.OK, MessageBoxIcon.None);
        }

        public static DialogResult Show(IWin32Window owner, string text, string caption)
        {
            return Show(owner, text, caption, MessageBoxButtons.OK, MessageBoxIcon.None);
        }

        public static DialogResult Show(IWin32Window owner, string text, string caption, MessageBoxButtons buttons)
        {
            return Show(owner, text, caption, buttons, MessageBoxIcon.None);
        }

        public static DialogResult Show(IWin32Window owner, string text, string caption, MessageBoxButtons buttons, MessageBoxIcon icon)
        {
            string ok = "OK";
            string no = null;
            string cancel = null;

            switch (buttons)
            {
                case MessageBoxButtons.OKCancel:
                    ok = "OK";
                    cancel = "Cancel";
                    break;
                case MessageBoxButtons.YesNo:
                    ok = "Yes";
                    no = "No";
                    break;
                case MessageBoxButtons.YesNoCancel:
                    ok = "Yes";
                    no = "No";
                    cancel = "Cancel";
                    break;
                case MessageBoxButtons.AbortRetryIgnore:
                    ok = "Retry";
                    no = "Abort";
                    cancel = "Ignore";
                    break;
                case MessageBoxButtons.RetryCancel:
                    ok = "Retry";
                    cancel = "Cancel";
                    break;
                case MessageBoxButtons.OK:
                default:
                    ok = "OK";
                    break;
            }

            if (!Assistant.NativeUI.Enabled)
            {
                return buttons == MessageBoxButtons.OK && no == null && cancel == null
                    ? MessageBox.Show(text, caption, buttons, icon)
                    : System.Windows.Forms.MessageBox.Show(text, caption, buttons, icon);
            }

            string effectiveTitle = string.IsNullOrEmpty(caption) ? "Razor Enhanced" : caption;
            return RE_MessageBox.Show(effectiveTitle, text, null, ok, no, cancel, Color.WhiteSmoke);
        }
    }
}

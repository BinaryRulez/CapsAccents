using System.Windows.Forms;
using CapsAccents.Core;

namespace CapsAccents.UI
{
    /// <summary>Message boxes that are skipped (and only logged) in --quiet mode, e.g. in CI or scripted installs.</summary>
    internal static class Dialogs
    {
        public static bool Quiet { get; set; }

        public static void Info(string text)
        {
            Log.Write("INFO: " + text);
            if (!Quiet)
                MessageBox.Show(text, AppInfo.Name, MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        public static void Error(string text)
        {
            Log.Write("ERROR: " + text);
            if (!Quiet)
                MessageBox.Show(text, AppInfo.Name, MessageBoxButtons.OK, MessageBoxIcon.Error);
        }

        /// <summary>Yes/No question; in quiet mode the answer is <paramref name="quietAnswer"/>.</summary>
        public static bool Confirm(string text, bool quietAnswer)
        {
            if (Quiet)
                return quietAnswer;
            return MessageBox.Show(text, AppInfo.Name, MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes;
        }
    }
}

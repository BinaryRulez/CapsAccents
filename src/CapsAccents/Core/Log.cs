using System;
using System.IO;

namespace CapsAccents.Core
{
    /// <summary>
    /// Tiny diagnostic log (%TEMP%\CapsAccents.log) for install, update and uninstall steps.
    /// Keystrokes are never logged.
    /// </summary>
    internal static class Log
    {
        private static readonly object Sync = new object();
        public static readonly string FilePath = Path.Combine(Path.GetTempPath(), AppInfo.Name + ".log");

        public static void Write(string message)
        {
            try
            {
                lock (Sync)
                {
                    var info = new FileInfo(FilePath);
                    if (info.Exists && info.Length > 256 * 1024)
                        info.Delete();
                    File.AppendAllText(FilePath, string.Format("{0:yyyy-MM-dd HH:mm:ss} [{1}] {2}{3}",
                        DateTime.Now, AppInfo.VersionText, message, Environment.NewLine));
                }
            }
            catch (Exception)
            {
                // Logging must never fail the application.
            }
        }
    }
}

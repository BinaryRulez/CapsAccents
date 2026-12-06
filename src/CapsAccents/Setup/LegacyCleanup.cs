using System;
using System.IO;
using System.Threading;
using CapsAccents.Core;
using Microsoft.Win32;

namespace CapsAccents.Setup
{
    /// <summary>
    /// Removes the original PowerShell prototype ("MajAccents.ps1"): its startup entry and its folder.
    /// If it is still running, the user is asked to quit it (it will not start again with Windows).
    /// </summary>
    internal static class LegacyCleanup
    {
        private const string LegacyName = "MajAccents";
        private const string LegacyScript = "MajAccents.ps1";
        private const string LegacyMutex = @"Local\MajAccents-5E1C7A90";

        /// <summary>True while the PowerShell version is running (it holds a named mutex).</summary>
        public static bool IsLegacyRunning
        {
            get
            {
                Mutex mutex;
                if (!Mutex.TryOpenExisting(LegacyMutex, out mutex))
                    return false;
                mutex.Dispose();
                return true;
            }
        }

        public static void Run()
        {
            try
            {
                using (RegistryKey run = Registry.CurrentUser.OpenSubKey(AppInfo.RunKey, true))
                {
                    if (run != null && run.GetValue(LegacyName) != null)
                    {
                        run.DeleteValue(LegacyName, false);
                        Log.Write("Removed the startup entry of the PowerShell version.");
                    }
                }
            }
            catch (Exception ex)
            {
                Log.Write("Legacy startup cleanup failed: " + ex.Message);
            }

            try
            {
                // The running script does not lock its file, so the folder can go even if it still runs.
                string folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), LegacyName);
                if (File.Exists(Path.Combine(folder, LegacyScript)))
                {
                    Directory.Delete(folder, true);
                    Log.Write("Removed " + folder);
                }
            }
            catch (Exception ex)
            {
                Log.Write("Legacy folder cleanup failed: " + ex.Message);
            }
        }
    }
}

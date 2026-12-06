using System;
using System.Diagnostics;
using System.IO;
using System.Management;
using CapsAccents.Core;
using Microsoft.Win32;

namespace CapsAccents.Setup
{
    /// <summary>
    /// Removes the original PowerShell prototype ("MajAccents.ps1"): its startup entry, its running
    /// instance and its folder, so that both versions never run side by side.
    /// </summary>
    internal static class LegacyCleanup
    {
        private const string LegacyName = "MajAccents";
        private const string LegacyScript = "MajAccents.ps1";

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

            StopLegacyProcesses();

            try
            {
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

        private static void StopLegacyProcesses()
        {
            try
            {
                const string query = "SELECT ProcessId, CommandLine FROM Win32_Process WHERE Name = 'powershell.exe'";
                using (var searcher = new ManagementObjectSearcher(query))
                using (ManagementObjectCollection results = searcher.Get())
                {
                    foreach (ManagementBaseObject process in results)
                    {
                        using (process)
                        {
                            string commandLine = process["CommandLine"] as string;
                            if (commandLine == null || commandLine.IndexOf(LegacyScript, StringComparison.OrdinalIgnoreCase) < 0)
                                continue;
                            int id = Convert.ToInt32(process["ProcessId"]);
                            using (Process p = Process.GetProcessById(id))
                            {
                                p.Kill();
                                p.WaitForExit(3000);
                            }
                            Log.Write("Stopped the PowerShell version (PID " + id + ").");
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Log.Write("Legacy process cleanup failed: " + ex.Message);
            }
        }
    }
}

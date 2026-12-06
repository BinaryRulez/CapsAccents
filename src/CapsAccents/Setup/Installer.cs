using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Threading;
using CapsAccents.Core;
using CapsAccents.Localization;
using CapsAccents.Native;
using CapsAccents.UI;
using Microsoft.Win32;

namespace CapsAccents.Setup
{
    /// <summary>
    /// Per-user installation (no administrator rights): %LOCALAPPDATA%\Programs\CapsAccents\CapsAccents.exe,
    /// startup entry (HKCU\…\Run), Start menu shortcut and an entry in Settings › Apps › Installed apps.
    /// </summary>
    internal static class Installer
    {
        /// <summary>
        /// Installs or updates from the running exe (a download, or an update fetched by the tray menu),
        /// then starts the installed copy.
        /// </summary>
        /// <param name="force">false = plain double-click: if the same or a newer version is already running, just point at it.</param>
        public static int Install(bool force)
        {
            Version installed = InstalledVersion();
            Log.Write(string.Format("Install requested from {0} (installed: {1}, force: {2})",
                AppInfo.CurrentExe, installed == null ? "none" : installed.ToString(3), force));

            if (!force && installed != null && installed >= AppInfo.Version && SingleInstance.IsRunning)
            {
                SingleInstance.SignalShow();
                return 0;
            }

            try
            {
                SingleInstance.StopRunningInstance();
                Directory.CreateDirectory(AppInfo.InstallDir);
                if (!AppInfo.IsRunningFromInstallDir)
                    CopyWithRetry(AppInfo.CurrentExe, AppInfo.InstalledExe);
                Log.Write("Copied " + AppInfo.VersionText + " to " + AppInfo.InstallDir);
            }
            catch (Exception ex)
            {
                Dialogs.Error(Strings.InstallFailed(ex.Message));
                return 1;
            }

            // Startup entry, Start menu and "Installed apps" are written by the installed copy itself, never by a
            // file sitting in Downloads or %TEMP% (antivirus heuristics rightly find the latter suspicious).
            string quiet = Dialogs.Quiet ? " --quiet" : string.Empty;
            int code = RunInstalled("--register" + quiet, true);
            if (code != 0)
                return code;

            bool isUpdate = installed != null && installed < AppInfo.Version;
            RunInstalled((isUpdate ? "--updated" : "--welcome") + quiet, false);
            return 0;
        }

        /// <summary>
        /// "--register", run by the installed copy right after it was copied: startup entry, Start menu shortcut,
        /// "Installed apps" entry, and removal of leftovers (previous PowerShell version, old temporary files).
        /// </summary>
        public static int Register()
        {
            if (!AppInfo.IsRunningFromInstallDir)
                return Install(true);

            try
            {
                LegacyCleanup.Run();
                CleanTemporaryFiles();
                SetAutostart(true);
                RefreshRegistration();
                Log.Write("Registered " + AppInfo.VersionText);
            }
            catch (Exception ex)
            {
                Dialogs.Error(Strings.InstallFailed(ex.Message));
                return 1;
            }

            if (LegacyCleanup.IsLegacyRunning)
                Dialogs.Info(Strings.LegacyStillRunning);
            return 0;
        }

        /// <summary>Removes everything: running instance, startup entry, shortcut, "Installed apps" entry, settings and files.</summary>
        public static int Uninstall()
        {
            if (!Dialogs.Confirm(Strings.UninstallConfirm, true))
                return 0;

            Log.Write("Uninstalling.");
            SingleInstance.StopRunningInstance();
            SetAutostart(false);
            TryDelete(() => Registry.CurrentUser.DeleteSubKeyTree(AppInfo.UninstallKey, false));
            TryDelete(() => File.Delete(AppInfo.StartMenuShortcut));
            Settings.DeleteAll();
            LegacyCleanup.Run();

            Dialogs.Info(Strings.Uninstalled);
            DeleteInstallDir();   // last: when run from the install folder, this process must exit right after
            return 0;
        }

        /// <summary>Adds or removes the "start with Windows" entry.</summary>
        public static void SetAutostart(bool enabled)
        {
            try
            {
                using (RegistryKey run = Registry.CurrentUser.CreateSubKey(AppInfo.RunKey))
                {
                    if (enabled)
                        run.SetValue(AppInfo.Name, Quote(AppInfo.InstalledExe) + " --autostart", RegistryValueKind.String);
                    else
                        run.DeleteValue(AppInfo.Name, false);
                }
            }
            catch (Exception ex)
            {
                Log.Write("Autostart change failed: " + ex.Message);
            }
        }

        public static bool IsInstalled
        {
            get { return File.Exists(AppInfo.InstalledExe); }
        }

        /// <summary>Writes the "Installed apps" entry and the Start menu shortcut (texts follow the current language).</summary>
        public static void RefreshRegistration()
        {
            if (!IsInstalled)
                return;

            string exe = AppInfo.InstalledExe;
            using (RegistryKey key = Registry.CurrentUser.CreateSubKey(AppInfo.UninstallKey))
            {
                key.SetValue("DisplayName", AppInfo.Name);
                key.SetValue("DisplayVersion", AppInfo.VersionText);
                key.SetValue("Publisher", AppInfo.Publisher);
                key.SetValue("Comments", Strings.ShortcutDescription);
                key.SetValue("DisplayIcon", exe + ",0");
                key.SetValue("InstallLocation", AppInfo.InstallDir);
                key.SetValue("UninstallString", Quote(exe) + " --uninstall");
                key.SetValue("QuietUninstallString", Quote(exe) + " --uninstall --quiet");
                key.SetValue("URLInfoAbout", AppInfo.RepoUrl);
                key.SetValue("HelpLink", AppInfo.RepoUrl);
                key.SetValue("URLUpdateInfo", AppInfo.RepoUrl + "/releases");
                key.SetValue("InstallDate", DateTime.Now.ToString("yyyyMMdd", CultureInfo.InvariantCulture));
                key.SetValue("EstimatedSize", (int)Math.Max(1, new FileInfo(exe).Length / 1024), RegistryValueKind.DWord);
                key.SetValue("NoModify", 1, RegistryValueKind.DWord);
                key.SetValue("NoRepair", 1, RegistryValueKind.DWord);
            }

            try
            {
                ShellLink.Create(AppInfo.StartMenuShortcut, exe, string.Empty, Strings.ShortcutDescription, exe);
            }
            catch (Exception ex)
            {
                Log.Write("Start menu shortcut failed: " + ex.Message);
            }
        }

        private static Version InstalledVersion()
        {
            try
            {
                if (!File.Exists(AppInfo.InstalledExe))
                    return null;
                FileVersionInfo info = FileVersionInfo.GetVersionInfo(AppInfo.InstalledExe);
                return new Version(info.FileMajorPart, info.FileMinorPart, info.FileBuildPart);
            }
            catch (Exception)
            {
                return null;
            }
        }

        /// <summary>Starts the installed copy; when <paramref name="wait"/> is true, returns its exit code.</summary>
        private static int RunInstalled(string arguments, bool wait)
        {
            using (Process process = Process.Start(new ProcessStartInfo(AppInfo.InstalledExe, arguments)
            {
                UseShellExecute = false,
                WorkingDirectory = AppInfo.InstallDir,
            }))
            {
                if (!wait)
                    return 0;
                process.WaitForExit();
                return process.ExitCode;
            }
        }

        /// <summary>Removes downloaded updates and uninstalled copies left in %TEMP% by previous runs.</summary>
        private static void CleanTemporaryFiles()
        {
            string temp = Path.GetTempPath();
            foreach (string dir in SafeList(() => Directory.GetDirectories(temp, AppInfo.Name + "-update-*")))
                TryDelete(() => Directory.Delete(dir, true));
            foreach (string file in SafeList(() => Directory.GetFiles(temp, AppInfo.Name + "-uninstalled-*.exe")))
                TryDelete(() => File.Delete(file));
        }

        private static string[] SafeList(Func<string[]> list)
        {
            try
            {
                return list();
            }
            catch (Exception)
            {
                return new string[0];
            }
        }

        private static void CopyWithRetry(string source, string destination)
        {
            for (int attempt = 1; ; attempt++)
            {
                try
                {
                    File.Copy(source, destination, true);
                    return;
                }
                catch (IOException) when (attempt < 20)
                {
                    Thread.Sleep(250);   // the previous version may still be closing
                }
                catch (UnauthorizedAccessException) when (attempt < 20)
                {
                    Thread.Sleep(250);
                }
            }
        }

        private static void DeleteInstallDir()
        {
            if (!Directory.Exists(AppInfo.InstallDir))
                return;

            if (!AppInfo.IsRunningFromInstallDir)
            {
                TryDelete(() => Directory.Delete(AppInfo.InstallDir, true));
                return;
            }

            // A running exe cannot delete itself, but it can be moved: it goes to %TEMP% (cleaned by Windows,
            // or by the next install), then the now-empty folder is removed.
            string parked = Path.Combine(Path.GetTempPath(), AppInfo.Name + "-uninstalled-" + Guid.NewGuid().ToString("N") + ".exe");
            TryDelete(() => File.Move(AppInfo.CurrentExe, parked));
            TryDelete(() => Directory.Delete(AppInfo.InstallDir, true));
        }

        private static void TryDelete(Action action)
        {
            try
            {
                action();
            }
            catch (Exception ex)
            {
                Log.Write("Cleanup step failed: " + ex.Message);
            }
        }

        private static string Quote(string path)
        {
            return "\"" + path + "\"";
        }
    }
}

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
                LegacyCleanup.Run();
                SingleInstance.StopRunningInstance();

                Directory.CreateDirectory(AppInfo.InstallDir);
                if (!AppInfo.IsRunningFromInstallDir)
                    CopyWithRetry(AppInfo.CurrentExe, AppInfo.InstalledExe);

                SetAutostart(true);
                RefreshRegistration();
                Log.Write("Installed " + AppInfo.VersionText + " to " + AppInfo.InstallDir);
            }
            catch (Exception ex)
            {
                Dialogs.Error(Strings.InstallFailed(ex.Message));
                return 1;
            }

            bool isUpdate = installed != null && installed < AppInfo.Version;
            StartInstalled((isUpdate ? "--updated" : "--welcome") + (Dialogs.Quiet ? " --quiet" : string.Empty));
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

        private static void StartInstalled(string argument)
        {
            Process.Start(new ProcessStartInfo(AppInfo.InstalledExe, argument)
            {
                UseShellExecute = false,
                WorkingDirectory = AppInfo.InstallDir,
            });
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

            // A running exe cannot delete itself: a hidden cmd removes the folder once this process has exited.
            string script = string.Format("/d /c ping 127.0.0.1 -n 3 > nul & rmdir /s /q {0}", Quote(AppInfo.InstallDir));
            Process.Start(new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "cmd.exe"), script)
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                WindowStyle = ProcessWindowStyle.Hidden,
                WorkingDirectory = Path.GetTempPath(),
            });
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

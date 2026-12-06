using System;
using System.IO;
using System.Reflection;

namespace CapsAccents
{
    /// <summary>Names, paths and registry locations shared by the whole application.</summary>
    internal static class AppInfo
    {
        public const string Name = "CapsAccents";
        public const string Publisher = "BinaryRulez";
        public const string RepoOwner = "BinaryRulez";
        public const string RepoName = "CapsAccents";
        public const string ExeName = "CapsAccents.exe";

        public static readonly string RepoUrl = "https://github.com/" + RepoOwner + "/" + RepoName;
        public static readonly string LatestReleaseApi = "https://api.github.com/repos/" + RepoOwner + "/" + RepoName + "/releases/latest";

        // Per-user locations: no administrator rights needed.
        public static readonly string InstallDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", Name);
        public static readonly string InstalledExe = Path.Combine(InstallDir, ExeName);
        public static readonly string StartMenuShortcut = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.Programs), Name + ".lnk");

        // HKEY_CURRENT_USER sub-keys.
        public const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        public const string UninstallKey = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\" + Name;
        public const string SettingsKey = @"Software\" + Publisher + @"\" + Name;

        // Inter-process objects (per session).
        public const string InstanceMutexName = @"Local\BinaryRulez.CapsAccents.Instance";
        public const string ExitEventName = @"Local\BinaryRulez.CapsAccents.Exit";
        public const string ShowEventName = @"Local\BinaryRulez.CapsAccents.Show";

        /// <summary>Version as major.minor.patch (the 4th component is never used).</summary>
        public static Version Version
        {
            get
            {
                Version v = Assembly.GetExecutingAssembly().GetName().Version;
                return new Version(v.Major, v.Minor, Math.Max(0, v.Build));
            }
        }

        public static string VersionText { get { return Version.ToString(3); } }

        public static string CurrentExe { get { return Assembly.GetExecutingAssembly().Location; } }

        public static bool IsRunningFromInstallDir
        {
            get { return SamePath(CurrentExe, InstalledExe); }
        }

        public static bool SamePath(string a, string b)
        {
            try
            {
                return string.Equals(Path.GetFullPath(a).TrimEnd('\\'), Path.GetFullPath(b).TrimEnd('\\'),
                                     StringComparison.OrdinalIgnoreCase);
            }
            catch (Exception)
            {
                return false;
            }
        }
    }
}

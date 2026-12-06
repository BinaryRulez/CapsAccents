using System;
using System.Linq;
using CapsAccents.Core;
using CapsAccents.Localization;
using CapsAccents.Setup;
using CapsAccents.UI;

namespace CapsAccents
{
    /// <summary>
    /// Entry point. One exe does everything:
    /// <list type="bullet">
    /// <item>double-click on a downloaded copy (or <c>--install</c>): install / update, then start;</item>
    /// <item>installed copy (Start menu, <c>--autostart</c> at logon): run in the notification area;</item>
    /// <item><c>--register</c>: run by the installer on the installed copy (startup entry, Start menu, Installed apps);</item>
    /// <item><c>--uninstall [--quiet]</c>: called by Settings › Apps › Installed apps;</item>
    /// <item><c>--self-test report.txt</c>: automated checks used by the CI.</item>
    /// </list>
    /// </summary>
    internal static class Program
    {
        [STAThread]
        private static int Main(string[] args)
        {
            Strings.Apply(Settings.Language);
            Dialogs.Quiet = HasFlag(args, "--quiet");

            try
            {
                int selfTest = Array.FindIndex(args, a => string.Equals(a, "--self-test", StringComparison.OrdinalIgnoreCase));
                if (selfTest >= 0)
                    return SelfTest.Run(selfTest + 1 < args.Length ? args[selfTest + 1] : "self-test.txt");

                if (HasFlag(args, "--uninstall"))
                    return Installer.Uninstall();

                if (HasFlag(args, "--register"))
                    return Installer.Register();

                if (HasFlag(args, "--install") || !AppInfo.IsRunningFromInstallDir)
                    return Installer.Install(HasFlag(args, "--install"));

                // Installed copy. Started by hand (e.g. from the Start menu after "Quit"): start with Windows again.
                if (!HasFlag(args, "--autostart"))
                    Installer.SetAutostart(true);
                return TrayApplication.Run(HasFlag(args, "--welcome"), HasFlag(args, "--updated"));
            }
            catch (Exception ex)
            {
                Log.Write("Unhandled: " + ex);
                Dialogs.Error(Strings.UnexpectedError(ex.Message));
                return 1;
            }
        }

        private static bool HasFlag(string[] args, string flag)
        {
            return args.Any(a => string.Equals(a, flag, StringComparison.OrdinalIgnoreCase));
        }
    }
}

using System;
using System.Globalization;

namespace CapsAccents.Localization
{
    /// <summary>
    /// User interface texts in English and French. To add a language: add a code to <see cref="Supported"/>,
    /// a parameter to <see cref="T"/> and a translation to every property below.
    /// </summary>
    internal static class Strings
    {
        public static readonly string[] Supported = { "en", "fr" };

        /// <summary>Current language code ("en" or "fr").</summary>
        public static string Language { get; private set; } = "en";

        /// <summary>Applies a setting value: "auto" follows the Windows display language.</summary>
        public static void Apply(string setting)
        {
            Language = setting == "en" || setting == "fr" ? setting : SystemLanguage();
        }

        public static string SystemLanguage()
        {
            return CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "fr" ? "fr" : "en";
        }

        private static string T(string en, string fr)
        {
            return Language == "fr" ? fr : en;
        }

        // ---- Tray menu
        public static string StateActive { get { return T("Active", "Actif"); } }
        public static string StateSuspended { get { return T("Suspended", "Suspendu"); } }
        public static string Suspend { get { return T("Suspend", "Suspendre"); } }
        public static string Resume { get { return T("Resume", "Réactiver"); } }
        public static string MacMode { get { return T("Caps Lock leaves & \" ' ( unchanged (Mac style)", "Verr. Maj laisse & \" ' ( inchangés (comme sur Mac)"); } }
        public static string LanguageMenu { get { return T("Language", "Langue"); } }
        public static string LanguageAuto { get { return T("Automatic (Windows language)", "Automatique (langue de Windows)"); } }
        public static string CheckForUpdates { get { return T("Check for updates…", "Rechercher des mises à jour…"); } }
        public static string About(string version) { return string.Format(T("CapsAccents {0} on GitHub", "CapsAccents {0} sur GitHub"), version); }
        public static string Quit { get { return T("Quit", "Quitter"); } }
        public static string TooltipActive { get { return T("CapsAccents: active", "CapsAccents : actif"); } }
        public static string TooltipSuspended { get { return T("CapsAccents: suspended", "CapsAccents : suspendu"); } }

        // ---- Notifications
        public static string WelcomeTitle { get { return T("CapsAccents is running", "CapsAccents est actif"); } }
        public static string WelcomeText
        {
            get
            {
                return T("Caps Lock + é è ç à ù  →  É È Ç À Ù\nRight-click the É icon (near the clock) to suspend, change settings or quit.",
                         "Verr. Maj + é è ç à ù  →  É È Ç À Ù\nClic droit sur l'icône É (près de l'horloge) pour suspendre, régler ou quitter.");
            }
        }
        public static string AlreadyRunningTitle { get { return T("CapsAccents is already running", "CapsAccents est déjà actif"); } }
        public static string AlreadyRunningText { get { return T("Right-click the É icon near the clock to suspend, change settings or quit.", "Clic droit sur l'icône É près de l'horloge pour suspendre, régler ou quitter."); } }
        public static string UpdatedTitle(string version) { return string.Format(T("CapsAccents updated to {0}", "CapsAccents mis à jour en version {0}"), version); }
        public static string Downloading { get { return T("Downloading the update…", "Téléchargement de la mise à jour…"); } }

        // ---- Dialogs
        public static string UpToDate(string version) { return string.Format(T("You have the latest version ({0}).", "Vous avez la dernière version ({0})."), version); }
        public static string UpdateAvailable(string latest, string current)
        {
            return string.Format(T("CapsAccents {0} is available (you have {1}).\n\nInstall it now?",
                                   "CapsAccents {0} est disponible (vous avez la {1}).\n\nL'installer maintenant ?"), latest, current);
        }
        public static string UpdateFailed(string reason) { return string.Format(T("The update failed:\n\n{0}", "La mise à jour a échoué :\n\n{0}"), reason); }
        public static string ChecksumMismatch { get { return T("The downloaded file is damaged (SHA-256 mismatch).", "Le fichier téléchargé est endommagé (SHA-256 différent)."); } }
        public static string NoExeInRelease { get { return T("The latest release does not contain CapsAccents.exe.", "La dernière version publiée ne contient pas CapsAccents.exe."); } }
        public static string InstallFailed(string reason) { return string.Format(T("CapsAccents could not be installed:\n\n{0}", "CapsAccents n'a pas pu être installé :\n\n{0}"), reason); }
        public static string UninstallConfirm { get { return T("Uninstall CapsAccents?", "Désinstaller CapsAccents ?"); } }
        public static string LegacyStillRunning
        {
            get
            {
                return T("The previous PowerShell version (MajAccents) is still running: right-click its É icon and choose \"Quitter\". It will not start with Windows any more.",
                         "L'ancienne version PowerShell (MajAccents) tourne encore : clic droit sur son icône É, puis « Quitter ». Elle ne redémarrera plus avec Windows.");
            }
        }
        public static string Uninstalled { get { return T("CapsAccents has been uninstalled.", "CapsAccents a été désinstallé."); } }
        public static string HookFailed(int error) { return string.Format(T("Could not install the keyboard hook (Windows error {0}).", "Impossible d'installer le crochet clavier (erreur Windows {0})."), error); }
        public static string UnexpectedError(string reason) { return string.Format(T("Unexpected error:\n\n{0}", "Erreur inattendue :\n\n{0}"), reason); }

        // ---- Installed apps / Start menu
        public static string ShortcutDescription { get { return T("Caps Lock types accented capitals (É È Ç À Ù)", "Verr. Maj tape les majuscules accentuées (É È Ç À Ù)"); } }

        /// <summary>Native name of a language, shown in the Language menu (always in its own language).</summary>
        public static string NativeName(string code)
        {
            switch (code)
            {
                case "fr": return "Français";
                case "en": return "English";
                default: throw new ArgumentOutOfRangeException("code");
            }
        }
    }
}

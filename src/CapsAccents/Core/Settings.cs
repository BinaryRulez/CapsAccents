using System;
using Microsoft.Win32;

namespace CapsAccents.Core
{
    /// <summary>User preferences, stored in HKCU\Software\BinaryRulez\CapsAccents.</summary>
    internal static class Settings
    {
        public const string LanguageAuto = "auto";

        /// <summary>"auto" (follow Windows), "en" or "fr".</summary>
        public static string Language
        {
            get
            {
                string value = Read("Language") as string;
                return value == "en" || value == "fr" ? value : LanguageAuto;
            }
            set { Write("Language", value ?? LanguageAuto, RegistryValueKind.String); }
        }

        /// <summary>macOS-style number row (default) – see CapsLockTransformer.Decide.</summary>
        public static bool MacMode
        {
            get
            {
                object value = Read("MacMode");
                return !(value is int) || (int)value != 0;
            }
            set { Write("MacMode", value ? 1 : 0, RegistryValueKind.DWord); }
        }

        public static void DeleteAll()
        {
            try
            {
                Registry.CurrentUser.DeleteSubKeyTree(AppInfo.SettingsKey, false);
                using (RegistryKey publisher = Registry.CurrentUser.OpenSubKey(@"Software\" + AppInfo.Publisher, true))
                {
                    if (publisher != null && publisher.SubKeyCount == 0 && publisher.ValueCount == 0)
                        Registry.CurrentUser.DeleteSubKey(@"Software\" + AppInfo.Publisher, false);
                }
            }
            catch (Exception ex)
            {
                Log.Write("Could not delete settings: " + ex.Message);
            }
        }

        private static object Read(string name)
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(AppInfo.SettingsKey))
                    return key == null ? null : key.GetValue(name);
            }
            catch (Exception)
            {
                return null;
            }
        }

        private static void Write(string name, object value, RegistryValueKind kind)
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.CreateSubKey(AppInfo.SettingsKey))
                    key.SetValue(name, value, kind);
            }
            catch (Exception ex)
            {
                Log.Write("Could not save setting " + name + ": " + ex.Message);
            }
        }
    }
}

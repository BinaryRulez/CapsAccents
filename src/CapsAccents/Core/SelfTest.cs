using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Text;
using CapsAccents.Localization;
using CapsAccents.Native;
using CapsAccents.Setup;
using CapsAccents.UI;

namespace CapsAccents.Core
{
    /// <summary>
    /// "CapsAccents.exe --self-test report.txt": checks the key logic against the real Windows French (AZERTY)
    /// layout, plus icon rendering and translations. Used by the CI on a Windows runner.
    /// </summary>
    internal static class SelfTest
    {
        private const string FrenchLayout = "0000040C";

        public static int Run(string reportPath)
        {
            var report = new StringBuilder();
            int failures = 0;

            try
            {
                IntPtr layout = NativeMethods.LoadKeyboardLayout(FrenchLayout, NativeMethods.KLF_NOTELLSHELL);
                report.AppendLine("CapsAccents " + AppInfo.VersionText + " self-test, layout " + FrenchLayout + " (HKL 0x" + layout.ToString("X") + ")");
                if (layout == IntPtr.Zero)
                    throw new InvalidOperationException("LoadKeyboardLayout failed");

                // Full table, for the build log.
                report.AppendLine();
                report.AppendLine("VK    plain shift | Windows+Caps  Caps+Shift | Mac: Caps  Caps+Shift | Restricted: Caps  Caps+Shift");
                for (int vk = 0; vk < 256; vk++)
                {
                    if (!CapsLockTransformer.IsCandidateKey(vk))
                        continue;
                    int scan = Scan(vk, layout);
                    report.AppendLine(string.Format("0x{0:X2}  {1,5} {2,5} | {3,12} {4,11} | {5,9} {6,11} | {7,16} {8,11}", vk,
                        Show(CapsLockTransformer.Translate(vk, scan, false, false, layout)),
                        Show(CapsLockTransformer.Translate(vk, scan, true, false, layout)),
                        Show(CapsLockTransformer.Translate(vk, scan, false, true, layout)),
                        Show(CapsLockTransformer.Translate(vk, scan, true, true, layout)),
                        Show(Effective(vk, scan, false, layout, true)), Show(Effective(vk, scan, true, layout, true)),
                        Show(Effective(vk, scan, false, layout, false)), Show(Effective(vk, scan, true, layout, false))));
                }
                report.AppendLine();

                // Expected behaviour on AZERTY (France): (virtual key, shift, mac mode, expected character typed).
                var cases = new List<Tuple<int, bool, bool, char>>
                {
                    Case('2', false, true, 'É'), Case('7', false, true, 'È'), Case('9', false, true, 'Ç'),
                    Case('0', false, true, 'À'), Case(0xC0, false, true, 'Ù'),
                    Case('2', true, true, '2'), Case('7', true, true, '7'), Case('9', true, true, '9'), Case('0', true, true, '0'),
                    Case('1', false, true, '&'), Case('1', true, true, '1'), Case('3', false, true, '"'), Case('3', true, true, '3'),
                    Case('2', false, false, 'É'), Case('2', true, false, '2'), Case(0xC0, false, false, 'Ù'),
                    Case('1', false, false, '1'), Case('3', false, false, '3'),
                };
                foreach (Tuple<int, bool, bool, char> c in cases)
                {
                    char actual = Effective(c.Item1, Scan(c.Item1, layout), c.Item2, layout, c.Item3);
                    bool ok = actual == c.Item4;
                    if (!ok)
                        failures++;
                    report.AppendLine(string.Format("{0} VK 0x{1:X2} shift={2} mac={3}: expected {4}, got {5}",
                        ok ? "PASS" : "FAIL", c.Item1, c.Item2, c.Item3, Show(c.Item4), Show(actual)));
                }

                // Letters are never candidates; µ never becomes a Greek capital.
                failures += Check(report, !CapsLockTransformer.IsCandidateKey('A'), "letters are left to Windows");
                failures += Check(report, !CapsLockTransformer.IsCasedLowercase('µ'), "µ is not upper-cased");
                failures += Check(report, Updater.ParseVersion("v1.2.3") == new Version(1, 2, 3), "version tag parsing");
                failures += Check(report, Updater.FindChecksum("abc123  CapsAccents.exe\n", "CapsAccents.exe") == "abc123", "checksum file parsing");

                // Icon rendering at every tray size.
                foreach (int size in new[] { 16, 20, 24, 32 })
                {
                    using (Bitmap glyph = TrayIconRenderer.DrawGlyph(size, Color.White))
                    {
                        int opaque = 0;
                        for (int x = 0; x < size; x++)
                            for (int y = 0; y < size; y++)
                                if (glyph.GetPixel(x, y).A > 128)
                                    opaque++;
                        failures += Check(report, opaque > size * size / 8, "icon " + size + "px is drawn (" + opaque + " opaque pixels)");
                    }
                }

                // Every translation exists in both languages.
                foreach (string language in Strings.Supported)
                {
                    Strings.Apply(language);
                    foreach (System.Reflection.PropertyInfo p in typeof(Strings).GetProperties())
                    {
                        if (p.PropertyType != typeof(string) || p.Name == "Language")
                            continue;
                        string text = (string)p.GetValue(null, null);
                        failures += Check(report, !string.IsNullOrWhiteSpace(text), language + "." + p.Name + " is translated");
                    }
                }
                Strings.Apply("fr");
                failures += Check(report, Strings.Quit == "Quitter" && Strings.Suspend == "Suspendre" && Strings.Resume == "Réactiver", "French menu texts");
                Strings.Apply("en");
                failures += Check(report, Strings.Quit == "Quit", "English menu texts");
            }
            catch (Exception ex)
            {
                failures++;
                report.AppendLine("FAIL exception: " + ex);
            }

            report.AppendLine();
            report.AppendLine(failures == 0 ? "RESULT: all checks passed" : "RESULT: " + failures + " failure(s)");
            File.WriteAllText(reportPath, report.ToString(), new UTF8Encoding(true));
            return failures == 0 ? 0 : 1;
        }

        /// <summary>What actually gets typed with Caps Lock on: our replacement, or else the Windows character.</summary>
        private static char Effective(int vk, int scan, bool shift, IntPtr layout, bool macMode)
        {
            char replacement = CapsLockTransformer.Decide(vk, scan, shift, layout, macMode);
            return replacement != '\0' ? replacement : CapsLockTransformer.Translate(vk, scan, shift, true, layout);
        }

        private static Tuple<int, bool, bool, char> Case(int vk, bool shift, bool mac, char expected)
        {
            return Tuple.Create(vk, shift, mac, expected);
        }

        private static int Scan(int vk, IntPtr layout)
        {
            return (int)NativeMethods.MapVirtualKeyEx((uint)vk, NativeMethods.MAPVK_VK_TO_VSC, layout);
        }

        private static int Check(StringBuilder report, bool ok, string what)
        {
            report.AppendLine((ok ? "PASS " : "FAIL ") + what);
            return ok ? 0 : 1;
        }

        private static string Show(char c)
        {
            return c == '\0' ? "-" : c.ToString();
        }
    }
}

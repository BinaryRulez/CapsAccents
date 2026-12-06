using System;
using System.Diagnostics;
using System.Drawing;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using CapsAccents.Core;
using CapsAccents.Localization;
using CapsAccents.Native;
using CapsAccents.Setup;

namespace CapsAccents.UI
{
    /// <summary>The resident part: keyboard hook + "É" icon in the notification area and its menu.</summary>
    internal sealed class TrayApplication : ApplicationContext
    {
        private const int TickMs = 2000;                    // follow the taskbar theme
        private const int RehookEveryTicks = 150;           // re-install the hook every 5 minutes

        private readonly KeyboardHook _hook = new KeyboardHook();
        private readonly NotifyIcon _tray = new NotifyIcon();
        private readonly ContextMenuStrip _menu = new ContextMenuStrip();
        private readonly ToolStripLabel _title = new ToolStripLabel();
        private readonly ToolStripMenuItem _toggle = new ToolStripMenuItem();
        private readonly ToolStripMenuItem _macMode = new ToolStripMenuItem();
        private readonly ToolStripMenuItem _language = new ToolStripMenuItem();
        private readonly ToolStripMenuItem _languageAuto = new ToolStripMenuItem();
        private readonly ToolStripMenuItem _update = new ToolStripMenuItem();
        private readonly ToolStripMenuItem _about = new ToolStripMenuItem();
        private readonly ToolStripMenuItem _quit = new ToolStripMenuItem();
        private readonly System.Windows.Forms.Timer _timer = new System.Windows.Forms.Timer();
        private readonly Control _invoker = new Control();
        private readonly EventWaitHandle _exitEvent;
        private readonly EventWaitHandle _showEvent;
        private readonly RegisteredWaitHandle _exitWait;
        private readonly RegisteredWaitHandle _showWait;

        private Icon _icon;
        private IntPtr _iconHandle = IntPtr.Zero;
        private int _iconKey = -1;
        private int _ticks;
        private bool _updating;

        /// <summary>Runs the resident instance. Returns the process exit code.</summary>
        public static int Run(bool welcome, bool updated)
        {
            bool createdNew;
            using (var mutex = new Mutex(true, AppInfo.InstanceMutexName, out createdNew))
            {
                if (!createdNew)
                {
                    SingleInstance.SignalShow();
                    return 0;
                }

                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                using (var app = new TrayApplication())
                {
                    if (!app._hook.IsInstalled)
                    {
                        Dialogs.Error(Strings.HookFailed(app._hook.LastError));
                        return 2;
                    }
                    if (updated)
                        app.Notify(Strings.UpdatedTitle(AppInfo.VersionText), Strings.WelcomeText);
                    else if (welcome)
                        app.Notify(Strings.WelcomeTitle, Strings.WelcomeText);
                    Application.Run(app);
                }
                mutex.ReleaseMutex();
            }
            return 0;
        }

        private TrayApplication()
        {
            IntPtr unused = _invoker.Handle;   // creates the window used to come back to the UI thread

            _hook.MacMode = Settings.MacMode;
            _hook.Install();

            _title.Font = new Font(_menu.Font, FontStyle.Bold);
            _toggle.Click += (s, e) => SetActive(!_hook.Enabled);
            _macMode.Click += (s, e) => ToggleMacMode();
            _languageAuto.Click += (s, e) => SetLanguage(Settings.LanguageAuto);
            _language.DropDownItems.Add(_languageAuto);
            _language.DropDownItems.Add(new ToolStripSeparator());
            foreach (string code in Strings.Supported)
            {
                string c = code;
                var item = new ToolStripMenuItem(Strings.NativeName(c)) { Tag = c };
                item.Click += (s, e) => SetLanguage(c);
                _language.DropDownItems.Add(item);
            }
            _update.Click += (s, e) => CheckForUpdates();
            _about.Click += (s, e) => OpenUrl(AppInfo.RepoUrl);
            _quit.Click += (s, e) => Quit();

            _menu.Items.AddRange(new ToolStripItem[]
            {
                _title, new ToolStripSeparator(),
                _toggle, _macMode, _language, new ToolStripSeparator(),
                _update, _about, new ToolStripSeparator(),
                _quit,
            });

            _tray.ContextMenuStrip = _menu;
            RefreshTexts();
            UpdateIcon();
            _tray.Visible = true;

            _timer.Interval = TickMs;
            _timer.Tick += (s, e) => OnTick();
            _timer.Start();

            // Other processes (updater, uninstaller, second launch) talk to us through named events.
            _exitEvent = new EventWaitHandle(false, EventResetMode.AutoReset, AppInfo.ExitEventName);
            _showEvent = new EventWaitHandle(false, EventResetMode.AutoReset, AppInfo.ShowEventName);
            _exitWait = ThreadPool.RegisterWaitForSingleObject(_exitEvent, (s, t) => OnUiThread(ExitThread), null, -1, false);
            _showWait = ThreadPool.RegisterWaitForSingleObject(_showEvent,
                (s, t) => OnUiThread(() => Notify(Strings.AlreadyRunningTitle, Strings.AlreadyRunningText)), null, -1, false);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _exitWait.Unregister(null);
                _showWait.Unregister(null);
                _exitEvent.Dispose();
                _showEvent.Dispose();
                _timer.Dispose();
                _hook.Dispose();
                _tray.Visible = false;
                _tray.Dispose();
                _menu.Dispose();
                _invoker.Dispose();
                if (_icon != null)
                {
                    _icon.Dispose();
                    NativeMethods.DestroyIcon(_iconHandle);
                }
            }
            base.Dispose(disposing);
        }

        // ------------------------------------------------------------------ menu actions

        private void SetActive(bool active)
        {
            _hook.Enabled = active;
            RefreshTexts();
            UpdateIcon();
        }

        private void ToggleMacMode()
        {
            _hook.MacMode = !_hook.MacMode;
            Settings.MacMode = _hook.MacMode;
            RefreshTexts();
        }

        private void SetLanguage(string setting)
        {
            Settings.Language = setting;
            Strings.Apply(setting);
            RefreshTexts();
            Installer.RefreshRegistration();   // "Installed apps" and Start menu texts follow the language
        }

        /// <summary>"Quit" stops CapsAccents and removes it from startup (launching it again re-enables startup).</summary>
        private void Quit()
        {
            Installer.SetAutostart(false);
            ExitThread();
        }

        private async void CheckForUpdates()
        {
            if (_updating)
                return;
            _updating = true;
            _update.Enabled = false;
            try
            {
                Updater.ReleaseInfo latest = await Task.Run(() => Updater.GetLatest());
                if (latest.Version <= AppInfo.Version)
                {
                    Dialogs.Info(Strings.UpToDate(AppInfo.VersionText));
                    return;
                }
                if (!Dialogs.Confirm(Strings.UpdateAvailable(latest.Version.ToString(3), AppInfo.VersionText), true))
                    return;

                Notify(AppInfo.Name, Strings.Downloading);
                string exe = await Task.Run(() => Updater.Download(latest));
                Log.Write("Starting update to " + latest.Version.ToString(3));
                // The new version installs itself, waits for this process to exit and restarts.
                Process.Start(new ProcessStartInfo(exe, "--install") { UseShellExecute = false });
                ExitThread();
            }
            catch (Exception ex)
            {
                Dialogs.Error(Strings.UpdateFailed(ex.Message));
            }
            finally
            {
                _updating = false;
                _update.Enabled = true;
            }
        }

        // ------------------------------------------------------------------ display

        private void RefreshTexts()
        {
            bool active = _hook.Enabled;
            _title.Text = active ? Strings.StateActive : Strings.StateSuspended;
            _title.ForeColor = active ? Color.FromArgb(0, 128, 64) : Color.FromArgb(170, 95, 0);
            _toggle.Text = active ? Strings.Suspend : Strings.Resume;
            _macMode.Text = Strings.MacMode;
            _macMode.Checked = _hook.MacMode;
            _language.Text = Strings.LanguageMenu;
            _languageAuto.Text = Strings.LanguageAuto;
            string setting = Settings.Language;
            foreach (ToolStripItem item in _language.DropDownItems)
            {
                var menuItem = item as ToolStripMenuItem;
                if (menuItem != null)
                    menuItem.Checked = menuItem == _languageAuto ? setting == Settings.LanguageAuto : (string)menuItem.Tag == setting;
            }
            _update.Text = Strings.CheckForUpdates;
            _about.Text = Strings.About(AppInfo.VersionText);
            _quit.Text = Strings.Quit;
            _tray.Text = active ? Strings.TooltipActive : Strings.TooltipSuspended;
        }

        private void UpdateIcon()
        {
            bool light = TrayIconRenderer.TaskbarIsLight();
            int size = Math.Max(16, SystemInformation.SmallIconSize.Width);
            int key = (_hook.Enabled ? 1 : 0) | (light ? 2 : 0) | (size << 2);
            if (key == _iconKey)
                return;
            _iconKey = key;

            IntPtr handle;
            using (Bitmap bitmap = TrayIconRenderer.DrawGlyph(size, TrayIconRenderer.GlyphColor(light, _hook.Enabled)))
                handle = bitmap.GetHicon();
            Icon icon = Icon.FromHandle(handle);
            _tray.Icon = icon;
            if (_icon != null)
            {
                _icon.Dispose();
                NativeMethods.DestroyIcon(_iconHandle);
            }
            _icon = icon;
            _iconHandle = handle;
        }

        private void OnTick()
        {
            try
            {
                UpdateIcon();
                if (++_ticks % RehookEveryTicks == 0)
                    _hook.Install();
            }
            catch (Exception ex)
            {
                Log.Write("Tick failed: " + ex.Message);
            }
        }

        private void Notify(string title, string text)
        {
            _tray.ShowBalloonTip(6000, title, text, ToolTipIcon.Info);
        }

        private void OnUiThread(Action action)
        {
            try
            {
                _invoker.BeginInvoke(action);
            }
            catch (Exception ex)
            {
                Log.Write("Could not reach the UI thread: " + ex.Message);
            }
        }

        private static void OpenUrl(string url)
        {
            try
            {
                Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
            }
            catch (Exception ex)
            {
                Dialogs.Error(ex.Message);
            }
        }
    }
}

using System;
using System.Diagnostics;
using System.Threading;

namespace CapsAccents.Core
{
    /// <summary>One running instance per Windows session, and a way for other processes to talk to it.</summary>
    internal static class SingleInstance
    {
        public static bool IsRunning
        {
            get
            {
                Mutex mutex;
                if (!Mutex.TryOpenExisting(AppInfo.InstanceMutexName, out mutex))
                    return false;
                mutex.Dispose();
                return true;
            }
        }

        /// <summary>Asks the running instance to show its "already running" notification.</summary>
        public static void SignalShow()
        {
            Signal(AppInfo.ShowEventName);
        }

        /// <summary>Asks the running instance to exit (without touching autostart), waits, then kills it if needed.</summary>
        public static void StopRunningInstance()
        {
            if (!IsRunning)
                return;

            Log.Write("Asking the running instance to exit.");
            Signal(AppInfo.ExitEventName);
            var watch = Stopwatch.StartNew();
            while (IsRunning && watch.ElapsedMilliseconds < 5000)
                Thread.Sleep(100);

            if (IsRunning)
            {
                Log.Write("Instance did not exit in time: killing it.");
                int self = Process.GetCurrentProcess().Id;
                foreach (Process p in Process.GetProcessesByName(AppInfo.Name))
                {
                    using (p)
                    {
                        if (p.Id == self)
                            continue;
                        try
                        {
                            p.Kill();
                            p.WaitForExit(3000);
                        }
                        catch (Exception ex)
                        {
                            Log.Write("Kill failed: " + ex.Message);
                        }
                    }
                }
            }
        }

        private static void Signal(string eventName)
        {
            try
            {
                EventWaitHandle handle;
                if (EventWaitHandle.TryOpenExisting(eventName, out handle))
                {
                    using (handle)
                        handle.Set();
                }
            }
            catch (Exception ex)
            {
                Log.Write("Signal " + eventName + " failed: " + ex.Message);
            }
        }
    }
}

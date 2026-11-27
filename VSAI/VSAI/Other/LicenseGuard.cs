using System;
using System.Threading;
using Zyrex.Protection;

namespace Other
{

    [System.Reflection.Obfuscation(Feature = "virtualization", Exclude = false)]
    internal static class LicenseGuard
    {

        private const int ArmedSentinel = unchecked((int)0x5A1DC0DE);

        private static volatile int _state;
        private static string _key = string.Empty;
        private static int _consecutiveDecisiveFailures;
        private static Timer? _watchdog;

        private static readonly TimeSpan RevalidateInterval = TimeSpan.FromHours(3);
        private const int FailuresBeforeLockout = 2;

        public static bool IsLicensed
        {
            get
            {
#if DEBUG
                return true;
#else
                if (VMProtectSDK.IsProtected() && !VMProtectSDK.IsValidImageCRC())
                {
                    Environment.FailFast("Integrity check failed: Zyrex binary corrupted.");
                }
                return _state == ArmedSentinel;
#endif
            }
        }

        public static void Arm(string key)
        {
            _key = (key ?? string.Empty).Trim();
            _consecutiveDecisiveFailures = 0;
            _state = ArmedSentinel;
            StartWatchdog();
        }

        public static void Disarm() => _state = 0;

        private static void StartWatchdog()
        {
            if (_watchdog != null)
                return;

            _watchdog = new Timer(_ => Revalidate(), null, RevalidateInterval, RevalidateInterval);
        }

        private static void Revalidate()
        {
            VMProtectSDK.BeginVirtualization("LicenseGuard_Revalidate");
            try
            {

                try
                {
                    string key = _key;
                    if (string.IsNullOrEmpty(key))
                        return;

                    LicenseManager.VerifyResult result = LicenseManager.VerifyAsync(key).GetAwaiter().GetResult();

                    if (result.NetworkError)
                        return;

                    if (result.Success)
                    {
                        _consecutiveDecisiveFailures = 0;
                        LicenseManager.SaveValidated(key, result.DaysLeft);
                        return;
                    }

                    _consecutiveDecisiveFailures++;
                    if (_consecutiveDecisiveFailures >= FailuresBeforeLockout)
                    {
                        Disarm();
                        LicenseManager.ClearSavedKey();
                        ShutdownDueToLicense(result.Message);
                    }
                }
                catch
                {

                }
            }
            finally
            {
                VMProtectSDK.End();
            }
        }

        private static void ShutdownDueToLicense(string reason)
        {
            try
            {
                System.Windows.Application? app = System.Windows.Application.Current;
                if (app == null)
                    return;

                app.Dispatcher.BeginInvoke(() =>
                {
                    try
                    {
                        System.Windows.MessageBox.Show(
                            $"Sua licença não é mais válida: {reason}\n\nO Zyrex será encerrado.",
                            "Zyrex", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Warning);
                    }
                    catch { }
                    app.Shutdown();
                });
            }
            catch { }
        }
    }
}

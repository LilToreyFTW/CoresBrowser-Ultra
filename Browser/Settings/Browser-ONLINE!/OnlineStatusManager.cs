using System;
using System.Net.NetworkInformation;
using System.Timers;

namespace CoresBrowser.Settings.Browser_ONLINE_
{
    // ADDED: Online status monitoring
    public static class OnlineStatusManager
    {
        private static Timer _statusTimer;
        private static bool _isOnline = true;
        public static event EventHandler<bool> OnlineStatusChanged;

        public static void Initialize()
        {
            CheckOnlineStatus();
            _statusTimer = new Timer(5000); // Check every 5 seconds
            _statusTimer.Elapsed += (s, e) => CheckOnlineStatus();
            _statusTimer.Start();
        }

        private static void CheckOnlineStatus()
        {
            bool wasOnline = _isOnline;
            _isOnline = NetworkInterface.GetIsNetworkAvailable();

            if (wasOnline != _isOnline)
            {
                OnlineStatusChanged?.Invoke(null, _isOnline);
            }
        }

        public static bool IsOnline()
        {
            return _isOnline;
        }

        public static void Shutdown()
        {
            _statusTimer?.Stop();
            _statusTimer?.Dispose();
        }
    }
}


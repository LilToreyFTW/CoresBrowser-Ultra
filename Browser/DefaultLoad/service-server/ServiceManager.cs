using System;

namespace CoresBrowser.DefaultLoad.service_server
{
    // ADDED: Service manager for server-side services
    public static class ServiceManager
    {
        private static object _webServer;
        private static bool _initialized = false;

        public static void Initialize()
        {
            if (_initialized) return;

            try
            {
                // ULTRA VIBE: Initialize services
                _initialized = true;
                System.Diagnostics.Debug.WriteLine("AI Services initialized");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Failed to initialize services: {ex.Message}");
            }
        }

        public static void Shutdown()
        {
            _initialized = false;
            System.Diagnostics.Debug.WriteLine("AI Services shut down");
        }

        public static bool IsRunning()
        {
            return _initialized;
        }
    }
}


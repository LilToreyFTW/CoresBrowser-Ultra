using System;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;
using Microsoft.Web.WebView2.Core;
using UltraChromiumBrowser.Services;

namespace UltraChromiumBrowser.Core
{
    public class ChromiumEngine : IDisposable
    {
        private bool _isInitialized;
        private CoreWebView2Environment _environment;
        private readonly GPUAccelerationService _gpuService;
        private readonly SecurityService _securityService;

        public bool IsInitialized => _isInitialized;
        public CoreWebView2Environment Environment => _environment;

        public ChromiumEngine()
        {
            _gpuService = new GPUAccelerationService();
            _securityService = new SecurityService();
        }

        public async Task InitializeAsync()
        {
            if (_isInitialized)
                return;

            try
            {
                // Initialize GPU acceleration
                await _gpuService.InitializeAsync();

                // Initialize security service
                await _securityService.InitializeAsync();

                // Create Chromium environment with advanced options
                var options = new CoreWebView2EnvironmentOptions
                {
                    AdditionalBrowserArguments =
                        "--enable-features=VaapiVideoDecoder,VaapiVideoEncoder " +
                        "--enable-gpu-rasterization " +
                        "--enable-zero-copy " +
                        "--enable-hardware-overlays " +
                        "--enable-features=VizDisplayCompositor,VizHitTestSurfaceLayer " +
                        "--disable-background-timer-throttling " +
                        "--disable-renderer-backgrounding " +
                        "--disable-features=TranslateUI " +
                        "--enable-features=NetworkServiceInProcess " +
                        "--memory-pressure-off " +
                        "--max_old_space_size=4096 " +
                        "--disable-dev-shm-usage"
                };

                // Set user data folder
                var userDataFolder = Path.Combine(
                    System.Environment.GetFolderPath(System.Environment.SpecialFolder.LocalApplicationData),
                    "CoresBrowser", "ULTRA", "UserData");
                Directory.CreateDirectory(userDataFolder);

                _environment = await CoreWebView2Environment.CreateAsync(
                    browserExecutableFolder: null,
                    userDataFolder: userDataFolder,
                    options: options);

                _isInitialized = true;

                Debug.WriteLine("ULTRA Chromium Engine initialized successfully");
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Chromium Engine initialization failed: {ex.Message}");
                throw new InvalidOperationException("Failed to initialize ULTRA Chromium Engine", ex);
            }
        }

        public async Task ShutdownAsync()
        {
            if (!_isInitialized)
                return;

            try
            {
                await _gpuService.ShutdownAsync();
                await _securityService.ShutdownAsync();

                _environment = null;
                _isInitialized = false;

                Debug.WriteLine("ULTRA Chromium Engine shut down successfully");
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Chromium Engine shutdown error: {ex.Message}");
            }
        }

        public void Dispose()
        {
            ShutdownAsync().Wait();
        }
    }
}

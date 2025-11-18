using System;
using System.IO;
using System.Threading.Tasks;
using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using UltraChromiumBrowser.Core;
using UltraChromiumBrowser.Services;
using UltraChromiumBrowser.AI;
using UltraChromiumBrowser.Extensions;

namespace UltraChromiumBrowser
{
    public partial class App : Application
    {
        private IHost? _host;
        private ChromiumEngine? _chromiumEngine;
        private AIService? _aiService;

        protected override async void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            try
            {
                // Initialize ULTRA Chromium Engine
                await InitializeUltraChromium();

                // Start the application
                var mainWindow = new MainWindow(_chromiumEngine, _aiService);
                mainWindow.Show();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"ULTRA Browser initialization failed: {ex.Message}",
                               "CoresBrowser ULTRA - Critical Error",
                               MessageBoxButton.OK,
                               MessageBoxImage.Error);
                Shutdown();
            }
        }

        private async Task InitializeUltraChromium()
        {
            // Initialize Chromium Engine
            _chromiumEngine = new ChromiumEngine();
            await _chromiumEngine.InitializeAsync();

            // Initialize AI Service
            _aiService = new AIService();
            await _aiService.InitializeAsync();

            // Build dependency injection container
            _host = Host.CreateDefaultBuilder()
                .ConfigureServices(services =>
                {
                    services.AddSingleton(_chromiumEngine);
                    services.AddSingleton(_aiService);
                    services.AddSingleton<SecurityService>();
                    services.AddSingleton<SettingsService>();
                    services.AddSingleton<HistoryService>();
                    services.AddSingleton<DownloadService>();
                    services.AddSingleton<ExtensionService>();
                    services.AddSingleton<GPUAccelerationService>();
                })
                .Build();

            await _host.StartAsync();

            // Initialize all services
            var securityService = _host.Services.GetRequiredService<SecurityService>();
            var settingsService = _host.Services.GetRequiredService<SettingsService>();
            var historyService = _host.Services.GetRequiredService<HistoryService>();
            var downloadService = _host.Services.GetRequiredService<DownloadService>();
            var extensionService = _host.Services.GetRequiredService<ExtensionService>();
            var gpuService = _host.Services.GetRequiredService<GPUAccelerationService>();

            await Task.WhenAll(
                securityService.InitializeAsync(),
                settingsService.InitializeAsync(),
                historyService.InitializeAsync(),
                downloadService.InitializeAsync(),
                extensionService.InitializeAsync(),
                gpuService.InitializeAsync()
            );
        }

        protected override async void OnExit(ExitEventArgs e)
        {
            if (_host != null)
            {
                await _host.StopAsync();
                _host.Dispose();
            }

            if (_chromiumEngine != null)
            {
                await _chromiumEngine.ShutdownAsync();
            }

            if (_aiService != null)
            {
                await _aiService.ShutdownAsync();
            }

            base.OnExit(e);
        }
    }
}

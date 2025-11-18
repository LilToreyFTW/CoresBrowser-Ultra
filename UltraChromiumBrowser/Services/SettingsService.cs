using System;
using System.IO;
using System.Text.Json;
using System.Threading.Tasks;

namespace UltraChromiumBrowser.Services
{
    public class SettingsService : IDisposable
    {
        private readonly string _settingsFilePath;
        private BrowserSettings _settings;
        private bool _isInitialized;

        public bool IsInitialized => _isInitialized;
        public BrowserSettings Settings => _settings;

        public SettingsService()
        {
            var appDataPath = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            var settingsDir = Path.Combine(appDataPath, "CoresBrowser", "ULTRA", "Settings");
            Directory.CreateDirectory(settingsDir);
            _settingsFilePath = Path.Combine(settingsDir, "settings.json");

            _settings = new BrowserSettings();
        }

        public async Task InitializeAsync()
        {
            if (_isInitialized)
                return;

            try
            {
                await LoadSettingsAsync();
                _isInitialized = true;
            }
            catch (Exception ex)
            {
                // Use default settings if loading fails
                _settings = new BrowserSettings();
                _isInitialized = true;
                System.Diagnostics.Debug.WriteLine($"Settings loading failed, using defaults: {ex.Message}");
            }
        }

        private async Task LoadSettingsAsync()
        {
            if (File.Exists(_settingsFilePath))
            {
                var json = await File.ReadAllTextAsync(_settingsFilePath);
                _settings = JsonSerializer.Deserialize<BrowserSettings>(json) ?? new BrowserSettings();
            }
            else
            {
                _settings = new BrowserSettings();
                await SaveSettingsAsync();
            }
        }

        private async Task SaveSettingsAsync()
        {
            var json = JsonSerializer.Serialize(_settings, new JsonSerializerOptions
            {
                WriteIndented = true
            });
            await File.WriteAllTextAsync(_settingsFilePath, json);
        }

        public async Task UpdateSettingAsync<T>(string key, T value)
        {
            // Dynamic setting updates can be implemented here
            await SaveSettingsAsync();
        }

        public async Task ShutdownAsync()
        {
            if (_isInitialized)
            {
                await SaveSettingsAsync();
                _isInitialized = false;
            }
        }

        public void Dispose()
        {
            ShutdownAsync().Wait();
        }
    }

    public class BrowserSettings
    {
        public string HomePage { get; set; } = "https://www.google.com";
        public string SearchEngine { get; set; } = "https://www.google.com/search?q=";
        public bool EnableJavaScript { get; set; } = true;
        public bool EnableCookies { get; set; } = true;
        public bool BlockPopups { get; set; } = true;
        public bool EnableHardwareAcceleration { get; set; } = true;
        public bool EnableAISecurity { get; set; } = true;
        public bool EnableGPUAcceleration { get; set; } = true;
        public int MaxTabs { get; set; } = 50;
        public bool AutoSaveTabs { get; set; } = true;
        public string DownloadPath { get; set; } = "";
        public bool ShowStatusBar { get; set; } = true;
        public bool EnableExtensions { get; set; } = true;
        public string Theme { get; set; } = "ULTRA";
    }
}

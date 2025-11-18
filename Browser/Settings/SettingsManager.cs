using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;

namespace CoresBrowser.Settings
{
    // ADDED: Settings management system
    public static class SettingsManager
    {
        private static Dictionary<string, object> _settings;
        private static string _settingsPath;

        public static void Initialize()
        {
            _settingsPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, 
                "Settings", "browser-settings.json");
            
            LoadSettings();
        }

        private static void LoadSettings()
        {
            _settings = new Dictionary<string, object>();

            if (File.Exists(_settingsPath))
            {
                try
                {
                    var json = File.ReadAllText(_settingsPath);
                    _settings = JsonConvert.DeserializeObject<Dictionary<string, object>>(json) 
                        ?? new Dictionary<string, object>();
                }
                catch
                {
                    _settings = new Dictionary<string, object>();
                }
            }

            // ADDED: Set default values
            SetDefault("HomePage", "https://www.google.com");
            SetDefault("SearchEngine", "https://www.google.com/search?q=");
            SetDefault("EnableJavaScript", true);
            SetDefault("EnableCookies", true);
            SetDefault("BlockPopups", true);
        }

        private static void SetDefault(string key, object value)
        {
            if (!_settings.ContainsKey(key))
            {
                _settings[key] = value;
            }
        }

        public static T GetSetting<T>(string key, T defaultValue = default(T))
        {
            if (_settings.ContainsKey(key))
            {
                try
                {
                    return JsonConvert.DeserializeObject<T>(_settings[key].ToString());
                }
                catch
                {
                    return defaultValue;
                }
            }
            return defaultValue;
        }

        public static void SetSetting(string key, object value)
        {
            _settings[key] = value;
        }

        public static void SaveAll()
        {
            try
            {
                var directory = Path.GetDirectoryName(_settingsPath);
                if (!Directory.Exists(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                var json = JsonConvert.SerializeObject(_settings, Formatting.Indented);
                File.WriteAllText(_settingsPath, json);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Failed to save settings: {ex.Message}");
            }
        }
    }
}


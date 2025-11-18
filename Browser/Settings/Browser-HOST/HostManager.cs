using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using Newtonsoft.Json;

namespace CoresBrowser.Settings.Browser_HOST
{
    // ADDED: Host management for browser
    public static class HostManager
    {
        private static Dictionary<string, string> _hostMappings;
        private static string _hostFilePath;

        public static void Initialize()
        {
            _hostFilePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, 
                "Settings", "Browser-HOST", "hosts.json");
            LoadHosts();
        }

        private static void LoadHosts()
        {
            _hostMappings = new Dictionary<string, string>();

            if (File.Exists(_hostFilePath))
            {
                try
                {
                    var json = File.ReadAllText(_hostFilePath);
                    _hostMappings = JsonConvert.DeserializeObject<Dictionary<string, string>>(json) 
                        ?? new Dictionary<string, string>();
                }
                catch
                {
                    _hostMappings = new Dictionary<string, string>();
                }
            }
        }

        public static string ResolveHost(string hostname)
        {
            if (_hostMappings.ContainsKey(hostname))
            {
                return _hostMappings[hostname];
            }
            return hostname;
        }

        public static void AddHostMapping(string hostname, string ip)
        {
            _hostMappings[hostname] = ip;
            SaveHosts();
        }

        public static void SaveHosts()
        {
            try
            {
                var directory = Path.GetDirectoryName(_hostFilePath);
                if (!Directory.Exists(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                var json = JsonConvert.SerializeObject(_hostMappings, Formatting.Indented);
                File.WriteAllText(_hostFilePath, json);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Failed to save hosts: {ex.Message}");
            }
        }
    }
}


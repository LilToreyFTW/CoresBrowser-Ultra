using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;

namespace CoresBrowser.Settings.Browser_PORTFORWARDS
{
    // ADDED: Port forwarding management
    public class PortForwardRule
    {
        public string Name { get; set; }
        public int LocalPort { get; set; }
        public string RemoteHost { get; set; }
        public int RemotePort { get; set; }
        public bool Enabled { get; set; }
    }

    public static class PortForwardManager
    {
        private static List<PortForwardRule> _rules;
        private static string _rulesFilePath;

        public static void Initialize()
        {
            _rulesFilePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, 
                "Settings", "Browser-PORTFORWARDS", "port-forwards.json");
            LoadRules();
        }

        private static void LoadRules()
        {
            _rules = new List<PortForwardRule>();

            if (File.Exists(_rulesFilePath))
            {
                try
                {
                    var json = File.ReadAllText(_rulesFilePath);
                    _rules = JsonConvert.DeserializeObject<List<PortForwardRule>>(json) 
                        ?? new List<PortForwardRule>();
                }
                catch
                {
                    _rules = new List<PortForwardRule>();
                }
            }
        }

        public static List<PortForwardRule> GetRules()
        {
            return _rules;
        }

        public static void AddRule(PortForwardRule rule)
        {
            _rules.Add(rule);
            SaveRules();
        }

        public static void RemoveRule(PortForwardRule rule)
        {
            _rules.Remove(rule);
            SaveRules();
        }

        private static void SaveRules()
        {
            try
            {
                var directory = Path.GetDirectoryName(_rulesFilePath);
                if (!Directory.Exists(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                var json = JsonConvert.SerializeObject(_rules, Formatting.Indented);
                File.WriteAllText(_rulesFilePath, json);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Failed to save port forward rules: {ex.Message}");
            }
        }
    }
}


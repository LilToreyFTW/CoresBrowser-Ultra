using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;

namespace CoresBrowser.DefaultLoad.Highend_security_monitoring_owners_only
{
    // ADDED: High-end security monitoring system
    public class SecurityStatus
    {
        public string Status { get; set; }
        public int ThreatsBlocked { get; set; }
        public List<string> BlockedUrls { get; set; }
    }

    public static class SecurityMonitor
    {
        private static List<string> _blockedDomains;
        private static List<string> _maliciousPatterns;
        private static int _threatsBlocked = 0;
        private static string _securityDataPath;

        public static void Initialize()
        {
            _securityDataPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, 
                "DefaultLoad", "Highend-security-monitoring(owners-only)", "security-data.json");
            LoadSecurityData();
        }

        private static void LoadSecurityData()
        {
            _blockedDomains = new List<string>();
            _maliciousPatterns = new List<string>();

            if (File.Exists(_securityDataPath))
            {
                try
                {
                    var json = File.ReadAllText(_securityDataPath);
                    var data = JsonConvert.DeserializeObject<SecurityData>(json);
                    _blockedDomains = data?.BlockedDomains ?? new List<string>();
                    _maliciousPatterns = data?.MaliciousPatterns ?? new List<string>();
                }
                catch
                {
                    _blockedDomains = new List<string>();
                    _maliciousPatterns = new List<string>();
                }
            }

            // ADDED: Default security patterns
            _maliciousPatterns.AddRange(new[]
            {
                "phishing",
                "malware",
                "trojan",
                "virus",
                "exploit"
            });
        }

        public static bool CheckUrl(string url)
        {
            if (string.IsNullOrWhiteSpace(url)) return false;

            try
            {
                var uri = new Uri(url);
                var host = uri.Host.ToLower();

                // ADDED: Check blocked domains
                if (_blockedDomains.Any(domain => host.Contains(domain)))
                {
                    _threatsBlocked++;
                    LogThreat(url, "Blocked domain");
                    return false;
                }

                // ADDED: Check malicious patterns
                if (_maliciousPatterns.Any(pattern => url.ToLower().Contains(pattern)))
                {
                    _threatsBlocked++;
                    LogThreat(url, "Malicious pattern detected");
                    return false;
                }

                return true;
            }
            catch
            {
                return false;
            }
        }

        private static void LogThreat(string url, string reason)
        {
            var logPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, 
                "DefaultLoad", "Highend-security-monitoring(owners-only)", "threat-log.txt");
            
            try
            {
                var logEntry = $"[{DateTime.Now}] Blocked: {url} - Reason: {reason}\n";
                File.AppendAllText(logPath, logEntry);
            }
            catch
            {
                // Ignore logging errors
            }
        }

        public static SecurityStatus GetSecurityStatus()
        {
            return new SecurityStatus
            {
                Status = "Active",
                ThreatsBlocked = _threatsBlocked,
                BlockedUrls = _blockedDomains
            };
        }

        public static void AddBlockedDomain(string domain)
        {
            if (!_blockedDomains.Contains(domain))
            {
                _blockedDomains.Add(domain);
                SaveSecurityData();
            }
        }

        private static void SaveSecurityData()
        {
            try
            {
                var directory = Path.GetDirectoryName(_securityDataPath);
                if (!Directory.Exists(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                var data = new SecurityData
                {
                    BlockedDomains = _blockedDomains,
                    MaliciousPatterns = _maliciousPatterns
                };

                var json = JsonConvert.SerializeObject(data, Formatting.Indented);
                File.WriteAllText(_securityDataPath, json);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Failed to save security data: {ex.Message}");
            }
        }

        public static void Shutdown()
        {
            SaveSecurityData();
        }
    }

    // ADDED: Security data model
    internal class SecurityData
    {
        public List<string> BlockedDomains { get; set; }
        public List<string> MaliciousPatterns { get; set; }
    }
}


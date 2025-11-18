using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;

namespace CoresBrowser.Settings.Browser_Requests
{
    // ADDED: Request management and logging
    public class RequestLog
    {
        public string Url { get; set; }
        public string Method { get; set; }
        public int StatusCode { get; set; }
        public DateTime Timestamp { get; set; }
        public long ResponseSize { get; set; }
    }

    public static class RequestManager
    {
        private static List<RequestLog> _requestLogs;
        private static string _logsFilePath;
        private static int _maxLogs = 10000;

        public static void Initialize()
        {
            _logsFilePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, 
                "Settings", "Browser-Requests", "request-logs.json");
            LoadLogs();
        }

        private static void LoadLogs()
        {
            _requestLogs = new List<RequestLog>();

            if (File.Exists(_logsFilePath))
            {
                try
                {
                    var json = File.ReadAllText(_logsFilePath);
                    _requestLogs = JsonConvert.DeserializeObject<List<RequestLog>>(json) 
                        ?? new List<RequestLog>();
                }
                catch
                {
                    _requestLogs = new List<RequestLog>();
                }
            }
        }

        public static void LogRequest(string url, string method, int statusCode, long responseSize)
        {
            var log = new RequestLog
            {
                Url = url,
                Method = method,
                StatusCode = statusCode,
                Timestamp = DateTime.Now,
                ResponseSize = responseSize
            };

            _requestLogs.Add(log);

            // ADDED: Limit log size
            if (_requestLogs.Count > _maxLogs)
            {
                _requestLogs.RemoveAt(0);
            }
        }

        public static List<RequestLog> GetLogs()
        {
            return _requestLogs;
        }

        public static void ClearLogs()
        {
            _requestLogs.Clear();
            SaveLogs();
        }

        public static void SaveLogs()
        {
            try
            {
                var directory = Path.GetDirectoryName(_logsFilePath);
                if (!Directory.Exists(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                var json = JsonConvert.SerializeObject(_requestLogs, Formatting.Indented);
                File.WriteAllText(_logsFilePath, json);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Failed to save request logs: {ex.Message}");
            }
        }
    }
}


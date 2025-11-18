using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;

namespace UltraChromiumBrowser.Services
{
    public class HistoryService : IDisposable
    {
        private readonly string _historyFilePath;
        private List<HistoryEntry> _history;
        private bool _isInitialized;

        public bool IsInitialized => _isInitialized;
        public IReadOnlyList<HistoryEntry> History => _history.AsReadOnly();

        public HistoryService()
        {
            var appDataPath = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            var historyDir = Path.Combine(appDataPath, "CoresBrowser", "ULTRA", "History");
            Directory.CreateDirectory(historyDir);
            _historyFilePath = Path.Combine(historyDir, "history.json");

            _history = new List<HistoryEntry>();
        }

        public async Task InitializeAsync()
        {
            if (_isInitialized)
                return;

            try
            {
                await LoadHistoryAsync();
                _isInitialized = true;
            }
            catch (Exception ex)
            {
                _history = new List<HistoryEntry>();
                _isInitialized = true;
                System.Diagnostics.Debug.WriteLine($"History loading failed: {ex.Message}");
            }
        }

        private async Task LoadHistoryAsync()
        {
            if (File.Exists(_historyFilePath))
            {
                var json = await File.ReadAllTextAsync(_historyFilePath);
                _history = JsonSerializer.Deserialize<List<HistoryEntry>>(json) ?? new List<HistoryEntry>();
            }
        }

        private async Task SaveHistoryAsync()
        {
            var json = JsonSerializer.Serialize(_history, new JsonSerializerOptions
            {
                WriteIndented = true
            });
            await File.WriteAllTextAsync(_historyFilePath, json);
        }

        public async Task AddHistoryEntryAsync(string url, string title, DateTime timestamp)
        {
            var entry = new HistoryEntry
            {
                Url = url,
                Title = title,
                Timestamp = timestamp,
                VisitCount = 1
            };

            // Check if URL already exists
            var existingEntry = _history.FirstOrDefault(h => h.Url == url);
            if (existingEntry != null)
            {
                existingEntry.Timestamp = timestamp;
                existingEntry.VisitCount++;
                existingEntry.Title = title; // Update title in case it changed
            }
            else
            {
                _history.Insert(0, entry); // Add to beginning

                // Limit history size
                if (_history.Count > 10000)
                {
                    _history = _history.Take(10000).ToList();
                }
            }

            await SaveHistoryAsync();
        }

        public async Task<List<HistoryEntry>> SearchHistoryAsync(string query, int maxResults = 50)
        {
            if (string.IsNullOrWhiteSpace(query))
                return _history.Take(maxResults).ToList();

            var results = _history
                .Where(h => h.Url.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                           h.Title.Contains(query, StringComparison.OrdinalIgnoreCase))
                .OrderByDescending(h => h.Timestamp)
                .Take(maxResults)
                .ToList();

            return results;
        }

        public async Task ClearHistoryAsync()
        {
            _history.Clear();
            await SaveHistoryAsync();
        }

        public async Task DeleteHistoryEntryAsync(string url)
        {
            _history.RemoveAll(h => h.Url == url);
            await SaveHistoryAsync();
        }

        public async Task ShutdownAsync()
        {
            if (_isInitialized)
            {
                await SaveHistoryAsync();
                _isInitialized = false;
            }
        }

        public void Dispose()
        {
            ShutdownAsync().Wait();
        }
    }

    public class HistoryEntry
    {
        public string Url { get; set; }
        public string Title { get; set; }
        public DateTime Timestamp { get; set; }
        public int VisitCount { get; set; }
    }
}

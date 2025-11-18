using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Threading;

namespace UltraChromiumBrowser.Services
{
    public class GTA6MonitorService : IDisposable
    {
        private readonly HttpClient _httpClient;
        private readonly System.Timers.Timer _monitorTimer;
        private readonly List<GTA6Update> _updates;
        private DateTime _lastCheckTime;
        private bool _isMonitoring;

        public bool IsMonitoring => _isMonitoring;
        public IReadOnlyList<GTA6Update> LatestUpdates => _updates.Take(10).ToList().AsReadOnly();

        public event EventHandler<GTA6UpdateEventArgs> NewUpdateFound;
        public event EventHandler<GTA6UpdateEventArgs> UpdateDetected;

        // Search queries for GTA 6 news
        private readonly string[] _searchQueries = new[]
        {
            "GTA 6 release date updates",
            "Grand Theft Auto VI news",
            "GTA 6 gameplay features",
            "Rockstar Games GTA 6 announcements",
            "GTA 6 trailer updates",
            "Grand Theft Auto 6 leaks",
            "GTA 6 map location",
            "GTA 6 characters story",
            "Rockstar GTA 6 development",
            "GTA 6 pre-order information"
        };

        // Official sources to prioritize
        private readonly string[] _officialSources = new[]
        {
            "rockstargames.com",
            "rockstargames.com/newswire",
            "twitter.com/rockstargames",
            "youtube.com/rockstargames"
        };

        public GTA6MonitorService()
        {
            _httpClient = new HttpClient();
            _httpClient.DefaultRequestHeaders.UserAgent.ParseAdd("CoresBrowser-ULTRA-GTA6Monitor/1.0");
            _httpClient.Timeout = TimeSpan.FromSeconds(30);

            _updates = new List<GTA6Update>();
            _lastCheckTime = DateTime.UtcNow.AddDays(-14); // Start checking from 2 weeks ago

            // Set up timer to check every 7-14 days (weekly to bi-weekly)
            _monitorTimer = new System.Timers.Timer(TimeSpan.FromDays(7).TotalMilliseconds); // Check weekly
            _monitorTimer.Elapsed += MonitorTimer_Elapsed;
            _monitorTimer.AutoReset = true;
        }

        public void StartMonitoring()
        {
            if (_isMonitoring)
                return;

            _isMonitoring = true;
            _monitorTimer.Start();

            // Perform initial check
            _ = Task.Run(async () => await PerformBackgroundSearchAsync());
        }

        public void StopMonitoring()
        {
            _isMonitoring = false;
            _monitorTimer.Stop();
        }

        private async void MonitorTimer_Elapsed(object sender, System.Timers.ElapsedEventArgs e)
        {
            if (!_isMonitoring)
                return;

            // Perform background search
            await PerformBackgroundSearchAsync();
        }

        private async Task PerformBackgroundSearchAsync()
        {
            try
            {
                System.Diagnostics.Debug.WriteLine("GTA6 Monitor: Starting background search for updates...");

                var newUpdates = new List<GTA6Update>();

                // Check official Rockstar Games newswire
                var officialUpdate = await CheckOfficialRockstarNewswireAsync();
                if (officialUpdate != null && !_updates.Any(u => u.Url == officialUpdate.Url))
                {
                    newUpdates.Add(officialUpdate);
                }

                // Perform web searches for GTA 6 news
                foreach (var query in _searchQueries.Take(3)) // Check top 3 queries per cycle
                {
                    var searchResults = await SearchGTA6NewsAsync(query);
                    foreach (var result in searchResults)
                    {
                        if (!_updates.Any(u => u.Url == result.Url) && 
                            result.PublishedDate > _lastCheckTime)
                        {
                            newUpdates.Add(result);
                        }
                    }

                    // Small delay between searches to be respectful
                    await Task.Delay(2000);
                }

                // Process new updates
                foreach (var update in newUpdates.OrderByDescending(u => u.PublishedDate))
                {
                    _updates.Insert(0, update); // Add to beginning
                    UpdateDetected?.Invoke(this, new GTA6UpdateEventArgs(update));

                    // If it's a significant update, trigger notification
                    if (IsSignificantUpdate(update))
                    {
                        NewUpdateFound?.Invoke(this, new GTA6UpdateEventArgs(update));
                    }
                }

                // Keep only last 50 updates
                if (_updates.Count > 50)
                {
                    _updates.RemoveRange(50, _updates.Count - 50);
                }

                _lastCheckTime = DateTime.UtcNow;
                System.Diagnostics.Debug.WriteLine($"GTA6 Monitor: Found {newUpdates.Count} new updates. Total: {_updates.Count}");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"GTA6 Monitor error: {ex.Message}");
            }
        }

        private async Task<GTA6Update> CheckOfficialRockstarNewswireAsync()
        {
            try
            {
                var url = "https://www.rockstargames.com/newswire/article/ak3ak31a49a221/grand-theft-auto-vi-is-now-set-to-launch-november-19-2026";
                var response = await _httpClient.GetAsync(url);

                if (response.IsSuccessStatusCode)
                {
                    var html = await response.Content.ReadAsStringAsync();
                    
                    // Extract title and content
                    var titleMatch = Regex.Match(html, @"<title>(.*?)</title>", RegexOptions.IgnoreCase);
                    var title = titleMatch.Success ? titleMatch.Groups[1].Value : "GTA 6 Official Update";

                    // Check for date patterns
                    var dateMatch = Regex.Match(html, @"(\d{1,2}[/-]\d{1,2}[/-]\d{2,4})", RegexOptions.IgnoreCase);
                    var publishedDate = dateMatch.Success 
                        ? DateTime.TryParse(dateMatch.Groups[1].Value, out var dt) ? dt : DateTime.UtcNow
                        : DateTime.UtcNow;

                    return new GTA6Update
                    {
                        Title = title,
                        Url = url,
                        Description = "Official Rockstar Games newswire update about GTA 6",
                        PublishedDate = publishedDate,
                        Source = "Rockstar Games Official",
                        IsOfficial = true,
                        Priority = UpdatePriority.High
                    };
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Failed to check Rockstar newswire: {ex.Message}");
            }

            return null;
        }

        private async Task<List<GTA6Update>> SearchGTA6NewsAsync(string query)
        {
            var results = new List<GTA6Update>();

            try
            {
                // Use a search API or scrape search results
                // For now, we'll create a simulated search result
                // In production, you'd use Google Custom Search API, Bing Search API, or similar

                // Simulated search result (replace with actual API call)
                var searchUrl = $"https://www.google.com/search?q={Uri.EscapeDataString(query)}&tbm=nws";
                
                // Note: In production, use proper search APIs like:
                // - Google Custom Search API
                // - Bing Web Search API
                // - NewsAPI.org
                // - SerpAPI

                // For now, return empty list as we need proper API keys
                // This is a placeholder structure
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"GTA6 search error for '{query}': {ex.Message}");
            }

            return results;
        }

        private bool IsSignificantUpdate(GTA6Update update)
        {
            // Determine if update is significant based on keywords
            var significantKeywords = new[]
            {
                "release date", "launch", "trailer", "gameplay", "announcement",
                "pre-order", "features", "map", "characters", "story", "multiplayer"
            };

            var titleLower = update.Title.ToLower();
            var descLower = update.Description.ToLower();

            return significantKeywords.Any(keyword => 
                titleLower.Contains(keyword) || descLower.Contains(keyword)) ||
                update.IsOfficial ||
                update.Priority == UpdatePriority.High;
        }

        public List<GTA6Update> GetUpdatesSince(DateTime since)
        {
            return _updates.Where(u => u.PublishedDate >= since).ToList();
        }

        public GTA6Update GetLatestUpdate()
        {
            return _updates.OrderByDescending(u => u.PublishedDate).FirstOrDefault();
        }

        public void Dispose()
        {
            StopMonitoring();
            _httpClient?.Dispose();
        }
    }

    public class GTA6Update
    {
        public string Title { get; set; }
        public string Url { get; set; }
        public string Description { get; set; }
        public DateTime PublishedDate { get; set; }
        public string Source { get; set; }
        public bool IsOfficial { get; set; }
        public UpdatePriority Priority { get; set; }
        public string ImageUrl { get; set; }
    }

    public enum UpdatePriority
    {
        Low,
        Medium,
        High,
        Critical
    }

    public class GTA6UpdateEventArgs : EventArgs
    {
        public GTA6Update Update { get; }

        public GTA6UpdateEventArgs(GTA6Update update)
        {
            Update = update;
        }
    }
}

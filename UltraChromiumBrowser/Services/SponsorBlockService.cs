using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;
using System.Web;
using System.Security.Cryptography;
using System.Text;

namespace UltraChromiumBrowser.Services
{
    public class SponsorBlockService : IDisposable
    {
        private readonly HttpClient _httpClient;
        private readonly string _apiBaseUrl = "https://sponsor.ajay.app/api";
        private bool _isInitialized;
        private bool _isEnabled = true;

        public bool IsEnabled
        {
            get => _isEnabled;
            set
            {
                _isEnabled = value;
                if (!_isEnabled)
                {
                    _activeSegments.Clear();
                }
            }
        }

        public event EventHandler<SponsorSegmentEventArgs> SegmentsLoaded;
        public event EventHandler<SponsorSkippedEventArgs> SegmentSkipped;

        // Cache for segments to avoid repeated API calls
        private readonly Dictionary<string, List<SponsorSegment>> _segmentsCache = new();
        private readonly Dictionary<string, DateTime> _cacheTimestamps = new();
        private readonly TimeSpan _cacheDuration = TimeSpan.FromMinutes(30);

        // Currently active segments for the playing video
        private List<SponsorSegment> _activeSegments = new();

        public SponsorBlockService()
        {
            _httpClient = new HttpClient();
            _httpClient.DefaultRequestHeaders.UserAgent.ParseAdd("CoresBrowser-ULTRA/1.0 (SponsorBlock Integration)");
        }

        public async Task InitializeAsync()
        {
            if (_isInitialized)
                return;

            // Pre-load common categories
            _isInitialized = true;
        }

        /// <summary>
        /// Load sponsor segments for a YouTube video
        /// </summary>
        public async Task<List<SponsorSegment>> LoadSegmentsAsync(string videoId, string[] categories = null)
        {
            if (string.IsNullOrEmpty(videoId) || !_isEnabled)
                return new List<SponsorSegment>();

            // Check cache first
            if (_segmentsCache.TryGetValue(videoId, out var cachedSegments) &&
                _cacheTimestamps.TryGetValue(videoId, out var cacheTime) &&
                DateTime.Now - cacheTime < _cacheDuration)
            {
                _activeSegments = cachedSegments;
                SegmentsLoaded?.Invoke(this, new SponsorSegmentEventArgs(videoId, cachedSegments));
                return cachedSegments;
            }

            try
            {
                // Use privacy-focused API with hash prefix for better privacy
                var hashPrefix = GetSha256HashPrefix(videoId, 4); // 4 characters is recommended

                var requestUrl = $"{_apiBaseUrl}/skipSegments/{hashPrefix}?category=sponsor";

                // Add additional categories if specified
                if (categories != null && categories.Length > 0)
                {
                    foreach (var category in categories.Where(c => c != "sponsor"))
                    {
                        requestUrl += $"&category={Uri.EscapeDataString(category)}";
                    }
                }

                var response = await _httpClient.GetAsync(requestUrl);
                response.EnsureSuccessStatusCode();

                var json = await response.Content.ReadAsStringAsync();
                var segmentsResponse = JsonSerializer.Deserialize<List<SponsorVideoResponse>>(json);

                if (segmentsResponse != null)
                {
                    // Find the matching video (since hash prefix might return multiple)
                    var videoResponse = segmentsResponse.FirstOrDefault(v => v.VideoID == videoId);

                    if (videoResponse != null && videoResponse.Segments != null)
                    {
                        var segments = videoResponse.Segments
                            .Where(s => s.Locked != 1) // Skip locked segments
                            .Select(s => new SponsorSegment
                            {
                                SegmentId = s.UUID,
                                StartTime = s.Segment[0],
                                EndTime = s.Segment[1],
                                Category = s.Category,
                                Votes = s.Votes,
                                VideoDuration = s.VideoDuration
                            })
                            .OrderBy(s => s.StartTime)
                            .ToList();

                        // Cache the results
                        _segmentsCache[videoId] = segments;
                        _cacheTimestamps[videoId] = DateTime.Now;
                        _activeSegments = segments;

                        SegmentsLoaded?.Invoke(this, new SponsorSegmentEventArgs(videoId, segments));
                        return segments;
                    }
                }

                // Cache empty result to avoid repeated requests
                _segmentsCache[videoId] = new List<SponsorSegment>();
                _cacheTimestamps[videoId] = DateTime.Now;
                _activeSegments = new List<SponsorSegment>();

                return new List<SponsorSegment>();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"SponsorBlock API error for video {videoId}: {ex.Message}");
                return new List<SponsorSegment>();
            }
        }

        /// <summary>
        /// Check if current time is within a sponsor segment
        /// </summary>
        public SponsorSegment GetCurrentSegment(double currentTime)
        {
            if (!_isEnabled || _activeSegments == null)
                return null;

            return _activeSegments.FirstOrDefault(s =>
                currentTime >= s.StartTime && currentTime < s.EndTime);
        }

        /// <summary>
        /// Get the next sponsor segment after current time
        /// </summary>
        public SponsorSegment GetNextSegment(double currentTime)
        {
            if (!_isEnabled || _activeSegments == null)
                return null;

            return _activeSegments.FirstOrDefault(s => s.StartTime > currentTime);
        }

        /// <summary>
        /// Skip to the end of current sponsor segment
        /// </summary>
        public double? SkipCurrentSegment(double currentTime)
        {
            var currentSegment = GetCurrentSegment(currentTime);
            if (currentSegment != null)
            {
                SegmentSkipped?.Invoke(this, new SponsorSkippedEventArgs(currentSegment, currentTime));
                return currentSegment.EndTime;
            }
            return null;
        }

        /// <summary>
        /// Submit a new sponsor segment (for advanced users)
        /// </summary>
        public async Task<bool> SubmitSegmentAsync(string videoId, double startTime, double endTime,
            string category = "sponsor", string userId = null)
        {
            if (string.IsNullOrEmpty(userId))
            {
                // Generate a random user ID for submissions
                userId = GenerateRandomUserId();
            }

            try
            {
                var submitData = new
                {
                    videoID = videoId,
                    startTime = startTime,
                    endTime = endTime,
                    category = category,
                    userID = userId,
                    userAgent = "CoresBrowser-ULTRA/1.0",
                    videoDuration = 0 // Will be retrieved from YouTube API
                };

                var json = JsonSerializer.Serialize(submitData);
                var content = new StringContent(json, Encoding.UTF8, "application/json");

                var response = await _httpClient.PostAsync($"{_apiBaseUrl}/skipSegments", content);

                if (response.IsSuccessStatusCode)
                {
                    // Clear cache for this video to force reload
                    _segmentsCache.Remove(videoId);
                    _cacheTimestamps.Remove(videoId);
                    return true;
                }

                return false;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"SponsorBlock submit error: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// Vote on a sponsor segment
        /// </summary>
        public async Task<bool> VoteOnSegmentAsync(string segmentId, int voteType, string userId = null)
        {
            if (string.IsNullOrEmpty(userId))
            {
                userId = GenerateRandomUserId();
            }

            try
            {
                var voteData = new
                {
                    UUID = segmentId,
                    userID = userId,
                    type = voteType // 1 for upvote, 0 for downvote
                };

                var json = JsonSerializer.Serialize(voteData);
                var content = new StringContent(json, Encoding.UTF8, "application/json");

                var response = await _httpClient.PostAsync($"{_apiBaseUrl}/voteOnSponsorTime", content);
                return response.IsSuccessStatusCode;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"SponsorBlock vote error: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// Get user statistics
        /// </summary>
        public async Task<UserStats> GetUserStatsAsync(string userId)
        {
            try
            {
                var response = await _httpClient.GetAsync($"{_apiBaseUrl}/userStats?userID={Uri.EscapeDataString(userId)}");
                response.EnsureSuccessStatusCode();

                var json = await response.Content.ReadAsStringAsync();
                return JsonSerializer.Deserialize<UserStats>(json);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"SponsorBlock user stats error: {ex.Message}");
                return null;
            }
        }

        /// <summary>
        /// Clear all cached segments
        /// </summary>
        public void ClearCache()
        {
            _segmentsCache.Clear();
            _cacheTimestamps.Clear();
            _activeSegments.Clear();
        }

        /// <summary>
        /// Check if a URL is a YouTube video and extract video ID
        /// </summary>
        public static string ExtractYouTubeVideoId(string url)
        {
            if (string.IsNullOrEmpty(url))
                return null;

            try
            {
                var uri = new Uri(url);
                var query = HttpUtility.ParseQueryString(uri.Query);

                // Standard YouTube URLs
                if (uri.Host.Contains("youtube.com"))
                {
                    var videoId = query["v"];
                    if (!string.IsNullOrEmpty(videoId))
                        return videoId;
                }
                // YouTube Shorts
                else if (uri.Host.Contains("youtu.be"))
                {
                    return uri.AbsolutePath.TrimStart('/');
                }

                return null;
            }
            catch
            {
                return null;
            }
        }

        private string GetSha256HashPrefix(string input, int length)
        {
            using var sha256 = SHA256.Create();
            var hash = sha256.ComputeHash(Encoding.UTF8.GetBytes(input));
            var hashString = BitConverter.ToString(hash).Replace("-", "").ToLower();
            return hashString.Substring(0, Math.Min(length * 2, hashString.Length));
        }

        private string GenerateRandomUserId()
        {
            // Generate a random 32-character user ID
            const string chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789";
            var random = new Random();
            return new string(Enumerable.Repeat(chars, 32)
                .Select(s => s[random.Next(s.Length)]).ToArray());
        }

        public void Dispose()
        {
            _httpClient.Dispose();
            ClearCache();
        }
    }

    // Data models matching SponsorBlock API
    public class SponsorSegment
    {
        public string SegmentId { get; set; }
        public double StartTime { get; set; }
        public double EndTime { get; set; }
        public string Category { get; set; }
        public int Votes { get; set; }
        public double VideoDuration { get; set; }

        public double Duration => EndTime - StartTime;

        public override string ToString()
        {
            return $"{Category}: {StartTime:F1}s - {EndTime:F1}s ({Duration:F1}s)";
        }
    }

    public class SponsorVideoResponse
    {
        public string VideoID { get; set; }
        public List<SponsorSegmentData> Segments { get; set; }
    }

    public class SponsorSegmentData
    {
        public double[] Segment { get; set; } // [start, end]
        public string UUID { get; set; }
        public string Category { get; set; }
        public int Locked { get; set; }
        public int Votes { get; set; }
        public double VideoDuration { get; set; }
        public string Description { get; set; }
    }

    public class UserStats
    {
        public int UserID { get; set; }
        public double ViewCount { get; set; }
        public double TotalSubmissions { get; set; }
        public double MinutesSaved { get; set; }
    }

    // Event args
    public class SponsorSegmentEventArgs : EventArgs
    {
        public string VideoId { get; }
        public List<SponsorSegment> Segments { get; }

        public SponsorSegmentEventArgs(string videoId, List<SponsorSegment> segments)
        {
            VideoId = videoId;
            Segments = segments;
        }
    }

    public class SponsorSkippedEventArgs : EventArgs
    {
        public SponsorSegment Segment { get; }
        public double SkippedFromTime { get; }

        public SponsorSkippedEventArgs(SponsorSegment segment, double skippedFromTime)
        {
            Segment = segment;
            SkippedFromTime = skippedFromTime;
        }
    }
}

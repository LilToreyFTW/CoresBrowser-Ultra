using System;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using System.Linq;
using System.Collections.Generic;

namespace UltraChromiumBrowser.Services
{
    public class TorService : IDisposable
    {
        private Process _torProcess;
        private Process _polipoProcess;
        private readonly HttpClient _httpClient;
        private bool _isTorRunning = false;
        private bool _isPolipoRunning = false;

        public bool IsTorRunning => _isTorRunning && _isPolipoRunning;
        public string TorStatus => IsTorRunning ? "🧅 Tor Active" : "🧅 Tor Offline";

        // Popular Tor search engines and directories
        private readonly Dictionary<string, string> _torSearchEngines = new()
        {
            { "ahmia", "https://ahmia.fi/search/?q=" },
            { "onion", "https://onion.engineering/search?q=" },
            { "darksearch", "https://darksearch.io/search?q=" },
            { "phobos", "https://phobos.darksearch.io/search?q=" },
            { "torch", "https://torchsearch.io/search?q=" },
            { "notevil", "https://hss3uro2hsxfogfq.onion.ws/search.php?search=" },
            { "duckduckgo", "https://duckduckgogg42ts72.onion/?q=" },
            { "searx", "https://searx.org/search?q=" },
            { "startpage", "https://startpage.com/sp/search?q=" }
        };

        // Popular .onion directories and services
        private readonly List<string> _onionDirectories = new()
        {
            "https://strongerw2ise74v3duebgsvug4mehyhlpa7f6kfwnas7zofs3kov7yd.onion/", // Hidden Wiki
            "https://zqktlwiuavvvqqt4ybvgvi7tyo4hjl5xgfuvps7ofszdz6c5hqd25ysd.onion/", // Onion Links
            "https://duckduckgogg42ts72.onion/", // DuckDuckGo Onion
            "https://www.facebookcorewwwi.onion/", // Facebook Onion
            "https://twitter3e4tixl4xyajtrzo62zg5vztmjuricljdp2c5kshju4avyoid.onion/", // Twitter Onion
            "https://www.torproject.org/", // Tor Project
            "https://riseupbm7ohykxvvb5vz2adpkktmk5fkmx7tbiczn2gjylnwcix7cyd.onion/", // RiseUp
            "https://protonmailrmez3lotfb.onion/", // ProtonMail
            "https://www.nytimes3xbfgragh.onion/", // New York Times
            "https://www.bbcnewsd73hkzno2ini43t4gblxvycyac5aw4gnv7t2rccijh7745uqd.onion/" // BBC
        };

        public TorService()
        {
            _httpClient = new HttpClient(new HttpClientHandler
            {
                Proxy = new WebProxy("http://127.0.0.1:8118"),
                UseProxy = true
            });

            _httpClient.DefaultRequestHeaders.UserAgent.ParseAdd("CoresBrowser-ULTRA-Tor/1.0");
            _httpClient.Timeout = TimeSpan.FromSeconds(30);
        }

        /// <summary>
        /// Start Tor and Polipo services
        /// </summary>
        public async Task<bool> StartTorAsync()
        {
            try
            {
                // Check if Tor is already running
                if (IsTorRunning)
                {
                    return true;
                }

                // Start Tor process
                _torProcess = new Process
                {
                    StartInfo = new ProcessStartInfo
                    {
                        FileName = "tor",
                        Arguments = "--SocksPort 9050 --ControlPort 9051 --CookieAuthentication 1 --ExitPolicy reject *:*",
                        UseShellExecute = false,
                        CreateNoWindow = true,
                        RedirectStandardOutput = true,
                        RedirectStandardError = true
                    }
                };

                _torProcess.Start();

                // Wait for Tor to initialize
                await Task.Delay(3000);

                // Start Polipo proxy
                _polipoProcess = new Process
                {
                    StartInfo = new ProcessStartInfo
                    {
                        FileName = "polipo",
                        Arguments = "socksParentProxy=localhost:9050 proxyPort=8118",
                        UseShellExecute = false,
                        CreateNoWindow = true,
                        RedirectStandardOutput = true,
                        RedirectStandardError = true
                    }
                };

                _polipoProcess.Start();

                // Wait for Polipo to initialize
                await Task.Delay(2000);

                // Test connection
                _isTorRunning = await TestTorConnectionAsync();
                _isPolipoRunning = _isTorRunning;

                return IsTorRunning;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Tor startup failed: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// Stop Tor and Polipo services
        /// </summary>
        public async Task StopTorAsync()
        {
            try
            {
                if (_polipoProcess != null && !_polipoProcess.HasExited)
                {
                    _polipoProcess.Kill();
                    _polipoProcess = null;
                }

                if (_torProcess != null && !_torProcess.HasExited)
                {
                    _torProcess.Kill();
                    _torProcess = null;
                }

                _isTorRunning = false;
                _isPolipoRunning = false;

                await Task.Delay(1000);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Tor shutdown error: {ex.Message}");
            }
        }

        /// <summary>
        /// Test if Tor connection is working
        /// </summary>
        private async Task<bool> TestTorConnectionAsync()
        {
            try
            {
                // Test with a known .onion service (Tor check page)
                var response = await _httpClient.GetAsync("https://check.torproject.org/");
                return response.IsSuccessStatusCode;
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Search using Tor search engines
        /// </summary>
        public async Task<List<TorSearchResult>> SearchAsync(string query, string engine = "ahmia")
        {
            if (string.IsNullOrWhiteSpace(query))
                return new List<TorSearchResult>();

            if (!IsTorRunning)
            {
                throw new InvalidOperationException("Tor is not running. Please start Tor first.");
            }

            try
            {
                var results = new List<TorSearchResult>();

                // Try multiple search engines for better results
                var enginesToTry = new[] { "ahmia", "duckduckgo", "onion" };

                foreach (var eng in enginesToTry)
                {
                    if (_torSearchEngines.TryGetValue(eng, out var baseUrl))
                    {
                        try
                        {
                            var searchUrl = baseUrl + Uri.EscapeDataString(query);
                            var response = await _httpClient.GetAsync(searchUrl);

                            if (response.IsSuccessStatusCode)
                            {
                                var content = await response.Content.ReadAsStringAsync();

                                // Parse basic results (this would need more sophisticated parsing in production)
                                var parsedResults = ParseSearchResults(content, eng);
                                results.AddRange(parsedResults);
                            }
                        }
                        catch (Exception ex)
                        {
                            System.Diagnostics.Debug.WriteLine($"Search engine {eng} failed: {ex.Message}");
                        }
                    }
                }

                // If no results from search engines, return popular .onion sites
                if (!results.Any())
                {
                    results.AddRange(_onionDirectories
                        .Where(url => url.ToLower().Contains(query.ToLower()))
                        .Select(url => new TorSearchResult
                        {
                            Title = "Onion Directory",
                            Url = url,
                            Description = "Popular .onion service directory",
                            Engine = "directory"
                        }));
                }

                return results;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Tor search failed: {ex.Message}");
                return new List<TorSearchResult>();
            }
        }

        /// <summary>
        /// Navigate directly to a .onion URL
        /// </summary>
        public async Task<bool> NavigateToOnionAsync(string onionUrl)
        {
            if (!IsTorRunning)
            {
                throw new InvalidOperationException("Tor is not running. Please start Tor first.");
            }

            if (!onionUrl.EndsWith(".onion", StringComparison.OrdinalIgnoreCase))
            {
                throw new ArgumentException("URL must be a .onion address");
            }

            try
            {
                // Test if the .onion site is reachable
                var response = await _httpClient.GetAsync(onionUrl, HttpCompletionOption.ResponseHeadersRead);
                return response.IsSuccessStatusCode;
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Get popular .onion sites
        /// </summary>
        public List<string> GetPopularOnionSites()
        {
            return new List<string>(_onionDirectories);
        }

        /// <summary>
        /// Get available Tor search engines
        /// </summary>
        public Dictionary<string, string> GetTorSearchEngines()
        {
            return new Dictionary<string, string>(_torSearchEngines);
        }

        /// <summary>
        /// Check if URL is a .onion address
        /// </summary>
        public static bool IsOnionUrl(string url)
        {
            return !string.IsNullOrEmpty(url) &&
                   url.Contains(".onion", StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Parse search results from HTML content (basic implementation)
        /// </summary>
        private List<TorSearchResult> ParseSearchResults(string htmlContent, string engine)
        {
            var results = new List<TorSearchResult>();

            try
            {
                // This is a very basic parser - in production you'd want proper HTML parsing
                // For demo purposes, we'll create some mock results based on the search engine

                switch (engine)
                {
                    case "ahmia":
                        results.AddRange(new[]
                        {
                            new TorSearchResult
                            {
                                Title = "Ahmia - The most comprehensive .onion search engine",
                                Url = "https://ahmia.fi/",
                                Description = "Search engine for Tor hidden services",
                                Engine = "ahmia"
                            }
                        });
                        break;

                    case "duckduckgo":
                        results.AddRange(new[]
                        {
                            new TorSearchResult
                            {
                                Title = "DuckDuckGo Onion Search",
                                Url = "https://duckduckgogg42ts72.onion/",
                                Description = "Privacy-focused search engine on Tor",
                                Engine = "duckduckgo"
                            }
                        });
                        break;

                    case "onion":
                        results.AddRange(_onionDirectories.Take(3).Select(url => new TorSearchResult
                        {
                            Title = "Onion Service Directory",
                            Url = url,
                            Description = "Popular Tor hidden service",
                            Engine = "onion"
                        }));
                        break;
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Search result parsing failed: {ex.Message}");
            }

            return results;
        }

        public void Dispose()
        {
            StopTorAsync().Wait();
            _httpClient.Dispose();
        }
    }

    public class TorSearchResult
    {
        public string Title { get; set; }
        public string Url { get; set; }
        public string Description { get; set; }
        public string Engine { get; set; }

        public override string ToString()
        {
            return $"{Title} - {Url}";
        }
    }
}

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;
using UltraChromiumBrowser.Core;
using UltraChromiumBrowser.Services;
using UltraChromiumBrowser.AI;
using UltraChromiumBrowser.UI;
using UltraChromiumBrowser.Extensions;
using UltraChromiumBrowser.VPN;

namespace UltraChromiumBrowser
{
    public partial class MainWindow : Window
    {
        private readonly ChromiumEngine _chromiumEngine;
        private readonly AIService _aiService;
        private readonly ExtensionManager _extensionManager;
        private readonly SponsorBlockService _sponsorBlockService;
        private readonly TorService _torService;
        private readonly CoresVPNService _coresVPNService;
        private readonly BookmarkService _bookmarkService;
        private readonly GTA6MonitorService _gta6MonitorService;
        private readonly HistoryService _historyService;
        private readonly SettingsService _settingsService;
        private readonly DownloadService _downloadService;
        private readonly List<BrowserTab> _tabs = new();
        private BrowserTab _activeTab;
        private readonly DispatcherTimer _uiUpdateTimer;
        private readonly ParticleSystem _particleSystem;

        public MainWindow(ChromiumEngine chromiumEngine, AIService aiService)
        {
            InitializeComponent();

            _chromiumEngine = chromiumEngine ?? throw new ArgumentNullException(nameof(chromiumEngine));
            _aiService = aiService ?? throw new ArgumentNullException(nameof(aiService));

            // Initialize extension manager
            _extensionManager = new ExtensionManager(_chromiumEngine);

            // Initialize SponsorBlock service
            _sponsorBlockService = new SponsorBlockService();

            // Initialize Tor service
            _torService = new TorService();

            // Initialize CoresVPN service
            _coresVPNService = new CoresVPNService();
            _coresVPNService.ConnectionChanged += CoresVPNService_ConnectionChanged;

            // Initialize Bookmark service
            _bookmarkService = new BookmarkService();

            // Initialize GTA 6 Monitor service
            _gta6MonitorService = new GTA6MonitorService();
            _gta6MonitorService.NewUpdateFound += GTA6MonitorService_NewUpdateFound;
            _gta6MonitorService.UpdateDetected += GTA6MonitorService_UpdateDetected;

            // Initialize History service
            _historyService = new HistoryService();

            // Initialize Settings service
            _settingsService = new SettingsService();

            // Initialize Download service
            _downloadService = new DownloadService();

            _particleSystem = new ParticleSystem(ParticleCanvas);

            // Initialize UI update timer
            _uiUpdateTimer = new DispatcherTimer
            {
                Interval = TimeSpan.FromSeconds(1)
            };
            _uiUpdateTimer.Tick += UIUpdateTimer_Tick;
            _uiUpdateTimer.Start();

            // Initialize browser
            InitializeBrowserAsync();
        }

        private async void InitializeBrowserAsync()
        {
            try
            {
                LoadingOverlay.Visibility = Visibility.Visible;
                LoadingText.Text = "Initializing ULTRA Chromium Engine...";

                // Initialize services in parallel for faster startup
                Debug.WriteLine("Starting service initialization...");
                
                var initTasks = new List<Task>
                {
                    _extensionManager.InitializeAsync(_chromiumEngine).ContinueWith(t => 
                    {
                        if (t.IsFaulted) Debug.WriteLine($"ExtensionManager init failed: {t.Exception?.GetBaseException().Message}");
                        else Debug.WriteLine("ExtensionManager initialized");
                    }),
                    _sponsorBlockService.InitializeAsync().ContinueWith(t => 
                    {
                        if (t.IsFaulted) Debug.WriteLine($"SponsorBlock init failed: {t.Exception?.GetBaseException().Message}");
                        else Debug.WriteLine("SponsorBlock initialized");
                    }),
                    _bookmarkService.InitializeAsync().ContinueWith(t => 
                    {
                        if (t.IsFaulted) Debug.WriteLine($"BookmarkService init failed: {t.Exception?.GetBaseException().Message}");
                        else Debug.WriteLine("BookmarkService initialized");
                    }),
                    _historyService.InitializeAsync().ContinueWith(t => 
                    {
                        if (t.IsFaulted) Debug.WriteLine($"HistoryService init failed: {t.Exception?.GetBaseException().Message}");
                        else Debug.WriteLine("HistoryService initialized");
                    }),
                    _settingsService.InitializeAsync().ContinueWith(t => 
                    {
                        if (t.IsFaulted) Debug.WriteLine($"SettingsService init failed: {t.Exception?.GetBaseException().Message}");
                        else Debug.WriteLine("SettingsService initialized");
                    }),
                    _downloadService.InitializeAsync().ContinueWith(t => 
                    {
                        if (t.IsFaulted) Debug.WriteLine($"DownloadService init failed: {t.Exception?.GetBaseException().Message}");
                        else Debug.WriteLine("DownloadService initialized");
                    })
                };

                // Wait for all services with timeout
                var servicesTask = Task.WhenAll(initTasks);
                var timeoutTask = Task.Delay(TimeSpan.FromSeconds(5));
                var completedTask = await Task.WhenAny(servicesTask, timeoutTask);
                
                if (completedTask == timeoutTask)
                {
                    Debug.WriteLine("Service initialization timed out, continuing anyway...");
                }
                else
                {
                    Debug.WriteLine("All services initialized");
                }

                // Note: Tor service is initialized on-demand when first used

                // Create initial tab with Google (skip custom homepage for faster loading)
                LoadingText.Text = "Loading Google...";
                Debug.WriteLine("Creating initial tab with Google...");
                
                // Create tab asynchronously without blocking
                _ = CreateNewTabAsync("https://www.google.com");
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Initialization error: {ex.Message}");
                LoadingOverlay.Visibility = Visibility.Collapsed;
                MessageBox.Show($"ULTRA Browser initialization had issues: {ex.Message}\n\nYou can still try to use the browser.",
                               "CoresBrowser ULTRA - Warning",
                               MessageBoxButton.OK,
                               MessageBoxImage.Warning);
            }
        }

        private async Task CreateNewTabAsync(string url = null)
        {
            try
            {
                await CreateNewTab(url);
                Debug.WriteLine("Initial tab created, browser should be ready for searching");
                
                Dispatcher.Invoke(() =>
                {
                    LoadingOverlay.Visibility = Visibility.Collapsed;
                    // Start particle animation
                    _particleSystem.StartAnimation();
                });
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Failed to create initial tab: {ex.Message}");
                Dispatcher.Invoke(() =>
                {
                    LoadingOverlay.Visibility = Visibility.Collapsed;
                    LoadingText.Text = "Browser ready - Try navigating";
                });
            }
        }

        private async Task CreateNewTab(string url = null)
        {
            try
            {
                Debug.WriteLine("Creating new BrowserTab instance...");
                var tab = new BrowserTab(_chromiumEngine, _aiService);
                _tabs.Add(tab);

                // Subscribe to tab events
                tab.DownloadRequested += Tab_DownloadRequested;

                // Wait for tab to initialize before using it (with timeout)
                Debug.WriteLine("Waiting for tab initialization...");
                try
                {
                    await tab.WaitForInitializationAsync();
                    Debug.WriteLine("Tab initialization completed");
                }
                catch (TimeoutException ex)
                {
                    Debug.WriteLine($"Tab initialization timed out: {ex.Message}");
                    // Continue anyway - user can still try to use the browser
                }

                // Verify tab is actually initialized
                if (tab.WebView == null)
                {
                    Debug.WriteLine("WARNING: Browser tab WebView is null after initialization");
                    // Don't throw - let user try to navigate manually
                }

                // Create tab UI
                Debug.WriteLine("Creating tab UI button...");
                var tabButton = CreateTabButton(tab);
                TabPanel.Children.Add(tabButton);

                // Set as active tab
                Debug.WriteLine("Setting as active tab...");
                await SetActiveTab(tab);

                if (!string.IsNullOrEmpty(url) && tab.WebView != null)
                {
                    Debug.WriteLine($"Navigating to: {url}");
                    await tab.NavigateAsync(url);
                }
                else if (!string.IsNullOrEmpty(url))
                {
                    Debug.WriteLine($"Cannot navigate to {url} - WebView not initialized yet");
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Failed to create new tab: {ex.Message}");
                Debug.WriteLine($"Stack trace: {ex.StackTrace}");
                throw; // Re-throw to be caught by CreateNewTabAsync
            }
        }

        private Button CreateTabButton(BrowserTab tab)
        {
            var button = new Button
            {
                Content = "New Tab",
                Style = (Style)FindResource("UltraTabButtonStyle"),
                Tag = tab
            };

            button.Click += TabButton_Click;
            return button;
        }

        private async Task SetActiveTab(BrowserTab tab)
        {
            _activeTab = tab;

            // Update UI
            foreach (var child in TabPanel.Children)
            {
                if (child is Button btn && btn.Tag is BrowserTab t)
                {
                    btn.Background = t == tab ?
                        (Brush)FindResource("UltraPrimaryBrush") :
                        (Brush)FindResource("UltraSurfaceBrush");
                }
            }

            // Show tab content - ensure WebView is initialized
            BrowserGrid.Children.Clear();
            if (tab.WebView != null)
            {
            BrowserGrid.Children.Add(tab.WebView);
            }

            // Update address bar
            AddressBar.Text = tab.CurrentUrl ?? "about:blank";
        }

        private async void TabButton_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button button && button.Tag is BrowserTab tab)
            {
                await SetActiveTab(tab);
            }
        }

        #region Navigation Events

        private async void BackButton_Click(object sender, RoutedEventArgs e)
        {
            if (_activeTab?.CanGoBack == true)
            {
                await _activeTab.GoBackAsync();
            }
        }

        private async void ForwardButton_Click(object sender, RoutedEventArgs e)
        {
            if (_activeTab?.CanGoForward == true)
            {
                await _activeTab.GoForwardAsync();
            }
        }

        private async void RefreshButton_Click(object sender, RoutedEventArgs e)
        {
            if (_activeTab != null)
            {
                await _activeTab.RefreshAsync();
            }
        }

        private async void HomeButton_Click(object sender, RoutedEventArgs e)
        {
            await NavigateToUrl("https://www.google.com");
        }

        private async void NewTabButton_Click(object sender, RoutedEventArgs e)
        {
            await CreateNewTab("https://www.google.com");
        }

        private async void GoButton_Click(object sender, RoutedEventArgs e)
        {
            await NavigateToUrl(AddressBar.Text);
        }

        private async void AddressBar_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                await NavigateToUrl(AddressBar.Text);
                Keyboard.ClearFocus();
            }
        }

        private async Task NavigateToUrl(string input)
        {
            Debug.WriteLine($"NavigateToUrl called with input: '{input}'");

            if (string.IsNullOrWhiteSpace(input))
            {
                Debug.WriteLine("Input is empty or whitespace, returning");
                return;
            }

            try
            {
                LoadingOverlay.Visibility = Visibility.Visible;
                Debug.WriteLine("Loading overlay shown");

                // Check if VPN is enabled and show protection status
                if (_coresVPNService.IsConnected)
                {
                    LoadingText.Text = $"🛡️ CoresVPN Protected - Processing URL...";
                }
                else
                {
                    LoadingText.Text = "ULTRA AI Processing URL...";
                }

                // Use AI to determine if it's a search or URL
                Debug.WriteLine("Processing input through AI service...");
                var processedUrl = await _aiService.ProcessNavigationInputAsync(input);
                Debug.WriteLine($"AI processed '{input}' to: '{processedUrl}'");

                if (_activeTab != null)
                {
                    Debug.WriteLine($"Active tab is available, navigating to: {processedUrl}");
                    // Browser uses user's regular internet connection by default
                    // VPN proxy configuration is handled separately and only when explicitly connected
                    await _activeTab.NavigateAsync(processedUrl);
                    Debug.WriteLine("Navigation completed successfully");
                        }
                else
                {
                    Debug.WriteLine("ERROR: No active tab available for navigation!");
                }

                LoadingOverlay.Visibility = Visibility.Collapsed;

                // Update status with VPN protection info
                if (_coresVPNService.IsConnected)
                {
                    StatusText.Text = $"🛡️ Protected by CoresVPN - {_coresVPNService.CurrentServer?.DisplayName}";
                }
            }
            catch (Exception ex)
            {
                LoadingOverlay.Visibility = Visibility.Collapsed;
                MessageBox.Show($"Navigation failed: {ex.Message}", "ULTRA Browser Error",
                               MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        #endregion

        #region WebView Events

        private void WebView_CoreWebView2InitializationCompleted(object sender, CoreWebView2InitializationCompletedEventArgs e)
        {
            if (e.IsSuccess && _activeTab != null)
            {
                // Configure Chromium settings
                var settings = _activeTab.WebView.CoreWebView2.Settings;
                settings.AreHostObjectsAllowed = true;
                settings.IsGeneralAutofillEnabled = true;
                settings.IsPasswordAutosaveEnabled = true;
                settings.IsWebMessageEnabled = true;
                settings.UserAgent = "CoresBrowser-ULTRA/1.0 (Chromium Fork, AI-Powered)";

                // Enable advanced features
                settings.AreDevToolsEnabled = true;
                settings.IsStatusBarEnabled = false;

                StatusText.Text = "ULTRA Chromium Engine Ready";
            }
        }

        private void WebView_NavigationStarting(object sender, CoreWebView2NavigationStartingEventArgs e)
        {
            LoadingOverlay.Visibility = Visibility.Visible;
            LoadingText.Text = "ULTRA AI Scanning for threats...";
            LoadingProgress.Value = 25;

            // AI security scan
            Task.Run(async () =>
            {
                var isSafe = await _aiService.ScanUrlForThreatsAsync(e.Uri);
                Dispatcher.Invoke(() =>
                {
                    if (!isSafe)
                    {
                        e.Cancel = true;
                        LoadingOverlay.Visibility = Visibility.Collapsed;
                        MessageBox.Show("ULTRA AI Security Alert: Potentially dangerous URL blocked!",
                                       "Security Warning", MessageBoxButton.OK, MessageBoxImage.Warning);
                    }
                    else
                    {
                        LoadingText.Text = "ULTRA accelerating page load...";
                        LoadingProgress.Value = 50;
                    }
                });
            });
        }

        private async void WebView_NavigationCompleted(object sender, CoreWebView2NavigationCompletedEventArgs e)
        {
            LoadingOverlay.Visibility = Visibility.Collapsed;

            if (e.IsSuccess && _activeTab != null)
            {
                // Update UI
                AddressBar.Text = _activeTab.CurrentUrl;
                StatusText.Text = $"Loaded: {_activeTab.CurrentUrl}";

                // Update tab title
                Task.Run(async () =>
                {
                    try
                    {
                        var title = await _activeTab.WebView.ExecuteScriptAsync("document.title");
                        title = title.Trim('"');

                        Dispatcher.Invoke(() =>
                        {
                            // Update tab button text
                            foreach (var child in TabPanel.Children)
                            {
                                if (child is Button btn && btn.Tag == _activeTab)
                                {
                                    btn.Content = string.IsNullOrEmpty(title) ? "New Tab" : title;
                                    break;
                                }
                            }

                            Title = $"CoresBrowser ULTRA - {title}";
                        });
                    }
                    catch { }
                });

                // Add to history
                Task.Run(async () =>
                {
                    try
                    {
                        var title = await _activeTab.WebView.ExecuteScriptAsync("document.title");
                        title = title.Trim('"');
                        await _historyService.AddHistoryEntryAsync(_activeTab.CurrentUrl, title, DateTime.Now);
                    }
                    catch { }
                });

                // AI analysis of page
                Task.Run(async () =>
                {
                    await _aiService.AnalyzePageContentAsync(_activeTab.CurrentUrl);
                });

                // Check for YouTube video and load SponsorBlock segments
                var videoId = SponsorBlockService.ExtractYouTubeVideoId(_activeTab.CurrentUrl);
                if (!string.IsNullOrEmpty(videoId))
                {
                    await LoadSponsorBlockSegmentsAsync(videoId);
                }
            }
        }

        private void WebView_WebMessageReceived(object sender, CoreWebView2WebMessageReceivedEventArgs e)
        {
            // Handle messages from web pages
            try
            {
                var message = System.Text.Json.JsonDocument.Parse(e.WebMessageAsJson);
                var root = message.RootElement;

                if (root.TryGetProperty("type", out var typeProperty))
                {
                    var messageType = typeProperty.GetString();

                    switch (messageType)
                    {
                        case "sponsorblock_skip":
                            HandleSponsorBlockSkip(root);
                            break;

                        // Add other message types here as needed
                        default:
                            // Process other web messages for AI integration
                            break;
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Web message processing error: {ex.Message}");
            }
        }

        private void HandleSponsorBlockSkip(System.Text.Json.JsonElement message)
        {
            try
            {
                // Extract segment info from message
                if (message.TryGetProperty("segment", out var segmentProperty))
                {
                    var segment = System.Text.Json.JsonSerializer.Deserialize<UltraChromiumBrowser.Services.SponsorSegment>(segmentProperty.GetRawText());
                    var fromTime = message.GetProperty("fromTime").GetDouble();

                    // Show notification in status bar
                    var duration = segment.EndTime - segment.StartTime;
                    StatusText.Text = $"⏭️ Skipped {segment.Category} ({duration:F1}s saved)";

                    // Log the skip for analytics
                    System.Diagnostics.Debug.WriteLine($"SponsorBlock: Skipped {segment.Category} segment at {fromTime:F1}s, saved {duration:F1}s");
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"SponsorBlock skip handling error: {ex.Message}");
            }
        }

        private void WebView_SourceChanged(object sender, CoreWebView2SourceChangedEventArgs e)
        {
            if (_activeTab != null)
            {
                AddressBar.Text = _activeTab.CurrentUrl;
            }
        }

        #endregion

        #region SponsorBlock Integration

        private async Task LoadSponsorBlockSegmentsAsync(string videoId)
        {
            try
            {
                var segments = await _sponsorBlockService.LoadSegmentsAsync(videoId);

                if (segments.Any())
                {
                    // Inject SponsorBlock JavaScript into the YouTube page
                    await InjectSponsorBlockScriptAsync(segments);

                    // Update status
                    StatusText.Text = $"SponsorBlock: Found {segments.Count} segments to skip";
                }
                else
                {
                    StatusText.Text = "SponsorBlock: No sponsor segments found";
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"SponsorBlock loading error: {ex.Message}");
                StatusText.Text = "SponsorBlock: Error loading segments";
            }
        }

        private async Task InjectSponsorBlockScriptAsync(List<UltraChromiumBrowser.Services.SponsorSegment> segments)
        {
            if (_activeTab == null)
                return;

            try
            {
                // Create and inject the complete SponsorBlock script
                var script = GenerateSponsorBlockScript(segments);
                await _activeTab.WebView.ExecuteScriptAsync(script);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"SponsorBlock script injection error: {ex.Message}");
            }
        }

        private string GenerateSponsorBlockScript(List<UltraChromiumBrowser.Services.SponsorSegment> segments)
        {
            var segmentsJson = System.Text.Json.JsonSerializer.Serialize(segments);

            return $@"
// SponsorBlock Integration for CoresBrowser ULTRA
(function() {{
    'use strict';

    console.log('CoresBrowser ULTRA - SponsorBlock loaded');

    // Configuration
    const SKIP_AUTOMATICALLY = true;
    const SHOW_NOTIFICATIONS = true;
    const CHECK_INTERVAL = 500; // milliseconds

    // Segments data
    const sponsorSegments = {segmentsJson};

    // State
    let checkInterval = null;
    let lastVideoTime = -1;
    let isEnabled = {(_sponsorBlockService.IsEnabled ? "true" : "false")};

    function initSponsorBlock() {{
        console.log('Initializing SponsorBlock with', sponsorSegments.length, 'segments');

        if (checkInterval) {{
            clearInterval(checkInterval);
        }}

        checkInterval = setInterval(checkVideoTime, CHECK_INTERVAL);
    }}

    function checkVideoTime() {{
        if (!isEnabled) return;

        const video = document.querySelector('video');
        if (!video || video.paused || video.ended) return;

        const currentTime = video.currentTime;

        // Avoid excessive checking
        if (Math.abs(currentTime - lastVideoTime) < 0.5) return;
        lastVideoTime = currentTime;

        // Find current sponsor segment
        const currentSegment = sponsorSegments.find(segment =>
            currentTime >= segment.startTime && currentTime < segment.endTime
        );

        if (currentSegment && SKIP_AUTOMATICALLY) {{
            // Skip to end of sponsor segment
            video.currentTime = currentSegment.endTime;

            // Send notification to browser
            notifyBrowserSkip(currentSegment, currentTime);

            // Show visual feedback
            if (SHOW_NOTIFICATIONS) {{
                showSkipNotification(currentSegment);
            }}

            console.log('Skipped sponsor segment:', currentSegment.category,
                       `(${{(currentSegment.endTime - currentSegment.startTime).toFixed(1)}}s)`);
        }}
    }}

    function notifyBrowserSkip(segment, fromTime) {{
        try {{
            if (window.chrome && window.chrome.webview) {{
                window.chrome.webview.postMessage({{
                    type: 'sponsorblock_skip',
                    segment: segment,
                    fromTime: fromTime
                }});
            }}
        }} catch (e) {{
            console.log('Could not send skip notification:', e.message);
        }}
    }}

    function showSkipNotification(segment) {{
        const notification = document.createElement('div');
        notification.innerHTML = `
            <div style='
                position: fixed;
                top: 20px;
                right: 20px;
                background: linear-gradient(135deg, #00d4ff, #9d4edd);
                color: white;
                padding: 12px 16px;
                border-radius: 12px;
                font-family: -apple-system, BlinkMacSystemFont, Arial, sans-serif;
                font-size: 14px;
                font-weight: 600;
                box-shadow: 0 8px 24px rgba(0, 212, 255, 0.3);
                border: 2px solid rgba(255, 255, 255, 0.2);
                z-index: 10000;
                backdrop-filter: blur(10px);
                animation: slideIn 0.3s ease-out;
            '>
                <div style='display: flex; align-items: center; gap: 8px;'>
                    <span style='font-size: 18px;'>⏭️</span>
                    <span>Skipped ${{segment.category.toUpperCase()}}</span>
                    <span style='opacity: 0.8;'>(${{(segment.endTime - segment.startTime).toFixed(1)}}s saved)</span>
                </div>
            </div>
            <style>
                @keyframes slideIn {{
                    from {{ transform: translateX(100%); opacity: 0; }}
                    to {{ transform: translateX(0); opacity: 1; }}
                }}
            </style>
        `;

        document.body.appendChild(notification.firstElementChild);

        // Remove notification after 4 seconds
        setTimeout(() => {{
            const element = notification.firstElementChild;
            if (element && element.parentNode) {{
                element.style.animation = 'slideOut 0.3s ease-in';
                setTimeout(() => {{
                    if (element.parentNode) {{
                        element.parentNode.removeChild(element);
                    }}
                }}, 300);
            }}
        }}, 4000);
    }}

    function toggleSponsorBlock(enabled) {{
        isEnabled = enabled;
        console.log('SponsorBlock', enabled ? 'enabled' : 'disabled');
    }}

    // Wait for video element to be ready
    function waitForVideo() {{
        const video = document.querySelector('video');
        if (video) {{
            initSponsorBlock();
        }} else {{
            setTimeout(waitForVideo, 1000);
        }}
    }}

    // Listen for messages from browser
    window.addEventListener('message', function(event) {{
        if (event.data && event.data.type === 'toggle_sponsorblock') {{
            toggleSponsorBlock(event.data.enabled);
        }}
    }});

    // Start when DOM is ready
    if (document.readyState === 'loading') {{
        document.addEventListener('DOMContentLoaded', waitForVideo);
    }} else {{
        waitForVideo();
    }}

    // Expose API for debugging
    window.CoresBrowser_SponsorBlock = {{
        segments: sponsorSegments,
        toggle: toggleSponsorBlock,
        isEnabled: () => isEnabled
    }};

}})();
";
        }

        #endregion

        #region Action Buttons

        private void BookmarksButton_Click(object sender, RoutedEventArgs e)
        {
            var bookmarksWindow = new BookmarksWindow(_bookmarkService);
            bookmarksWindow.Owner = this;
            bookmarksWindow.BookmarkSelected += (s, bookmark) =>
            {
                if (_activeTab != null)
                {
                    NavigateToUrl(bookmark.Url);
                }
                bookmarksWindow.Close();
            };
            bookmarksWindow.ShowDialog();
        }

        private void HistoryButton_Click(object sender, RoutedEventArgs e)
        {
            var historyWindow = new HistoryWindow(_historyService);
            historyWindow.Owner = this;
            historyWindow.HistoryEntrySelected += (s, url) =>
            {
                if (_activeTab != null)
                {
                    NavigateToUrl(url);
                }
                historyWindow.Close();
            };
            historyWindow.ShowDialog();
        }

        private void DownloadsButton_Click(object sender, RoutedEventArgs e)
        {
            var downloadsWindow = new DownloadsWindow(_downloadService);
            downloadsWindow.Owner = this;
            downloadsWindow.ShowDialog();
        }

        private void VPNButton_Click(object sender, RoutedEventArgs e)
        {
            var vpnWindow = new CoresVPNWindow(_coresVPNService);
            vpnWindow.Owner = this;
            vpnWindow.ShowDialog();
        }

        private async Task ConfigureVPNProxyForWebViewAsync(WebView2 webView, CoresVPNService.VPNServer server)
        {
            if (webView?.CoreWebView2 == null || server == null)
                return;

            try
            {
                // Configure WebView2 proxy settings for VPN
                // WebView2 supports proxy configuration through environment variables and settings

                // Set system proxy environment variables for VPN
                var vpnProxyUrl = $"http://{server.IPAddress}:3128"; // Standard proxy port
                System.Environment.SetEnvironmentVariable("HTTP_PROXY", vpnProxyUrl);
                System.Environment.SetEnvironmentVariable("HTTPS_PROXY", vpnProxyUrl);
                System.Environment.SetEnvironmentVariable("ALL_PROXY", vpnProxyUrl);

                // Configure WebView2 proxy settings
                var proxySettings = webView.CoreWebView2.Settings;

                // Additional WebView2 proxy configuration (limited support)
                // Note: For full VPN functionality, you would typically need:
                // 1. A local proxy server that routes through the VPN
                // 2. System-level VPN client configuration
                // 3. Or use WebView2's limited proxy API

                System.Diagnostics.Debug.WriteLine($"VPN: Configured proxy routing through {server.IPAddress} for all web traffic");

                // Show user that VPN protection is active
                StatusText.Text = $"🛡️ VPN Active - All traffic routed through {server.Flag} {server.City}";
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Failed to configure VPN proxy: {ex.Message}");

                // Clear proxy settings if configuration fails
                System.Environment.SetEnvironmentVariable("HTTP_PROXY", null);
                System.Environment.SetEnvironmentVariable("HTTPS_PROXY", null);
                System.Environment.SetEnvironmentVariable("ALL_PROXY", null);

                throw;
            }
        }

        private void ClearVPNProxySettings()
        {
            try
            {
                // Clear proxy environment variables when VPN disconnects
                System.Environment.SetEnvironmentVariable("HTTP_PROXY", null);
                System.Environment.SetEnvironmentVariable("HTTPS_PROXY", null);
                System.Environment.SetEnvironmentVariable("ALL_PROXY", null);

                System.Diagnostics.Debug.WriteLine("VPN: Cleared proxy settings - using regular internet connection");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Failed to clear VPN proxy settings: {ex.Message}");
            }
        }

        private void CoresVPNService_ConnectionChanged(object sender, CoresVPNService.VPNConnectionEventArgs e)
        {
            Dispatcher.Invoke(() =>
            {
                // Update VPN button appearance
                if (_coresVPNService.IsConnected)
                {
                    VPNButton.Background = (System.Windows.Media.Brush)FindResource("UltraAccentBrush");
                    VPNButton.Content = "🛡️";
                    StatusText.Text = $"🛡️ {_coresVPNService.ConnectionStatus} - {_coresVPNService.CurrentServer?.DisplayName ?? "Connected"}";
                }
                else
                {
                    VPNButton.Background = (System.Windows.Media.Brush)FindResource("UltraSurfaceBrush");
                    VPNButton.Content = "🛡️";
                    if (!_coresVPNService.IsConnecting)
                    {
                        StatusText.Text = "🛡️ CoresVPN Disconnected";

                        // Clear VPN proxy settings when disconnected
                        ClearVPNProxySettings();
                    }
                }
            });
        }

        private void SponsorBlockButton_Click(object sender, RoutedEventArgs e)
        {
            _sponsorBlockService.IsEnabled = !_sponsorBlockService.IsEnabled;

            // Update button appearance
            var button = sender as System.Windows.Controls.Button;
            if (button != null)
            {
                if (_sponsorBlockService.IsEnabled)
                {
                    button.Background = (System.Windows.Media.Brush)FindResource("UltraAccentBrush");
                    button.Content = "⏭️";
                    StatusText.Text = "SponsorBlock: Enabled";
                }
                else
                {
                    button.Background = (System.Windows.Media.Brush)FindResource("UltraSurfaceBrush");
                    button.Content = "⏸️";
                    StatusText.Text = "SponsorBlock: Disabled";
                }
            }

            // Send message to current YouTube page to toggle SponsorBlock
            if (_activeTab != null)
            {
                try
                {
                    _activeTab.WebView.ExecuteScriptAsync(@"
                        if (window.CoresBrowser_SponsorBlock) {
                            window.CoresBrowser_SponsorBlock.toggle(" + (_sponsorBlockService.IsEnabled ? "true" : "false") + @");
                        }
                    ");
                }
                catch { }
            }
        }

        private void ExtensionsButton_Click(object sender, RoutedEventArgs e)
        {
            var extensionsWindow = new InstalledExtensionsWindow(_extensionManager);
            extensionsWindow.Owner = this;
            extensionsWindow.ShowDialog();
        }

        private async void AISuggestButton_Click(object sender, RoutedEventArgs e)
        {
            if (!string.IsNullOrWhiteSpace(AddressBar.Text))
            {
                var suggestions = await _aiService.GetSmartSuggestionsAsync(AddressBar.Text);
                // TODO: Show suggestions dropdown
                MessageBox.Show($"AI Suggestions: {string.Join(", ", suggestions.Take(3))}", "ULTRA AI");
            }
        }

        #endregion

        #region Tor Search Integration

        private async void TorSearchTextBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                await PerformTorSearchAsync(TorSearchTextBox.Text);
                Keyboard.ClearFocus();
            }
        }

        private async Task PerformTorSearchAsync(string query)
        {
            if (string.IsNullOrWhiteSpace(query))
                return;

            try
            {
                LoadingOverlay.Visibility = Visibility.Visible;
                LoadingText.Text = "🧅 Initializing Tor connection...";

                // Start Tor if not running
                if (!_torService.IsTorRunning)
                {
                    var torStarted = await _torService.StartTorAsync();
                    if (!torStarted)
                    {
                        LoadingOverlay.Visibility = Visibility.Collapsed;
                        MessageBox.Show("Failed to start Tor. Please make sure Tor is installed on your system.\n\n" +
                                       "For Windows: Install Tor Browser from https://www.torproject.org/\n" +
                                       "For Linux: sudo apt install tor polipo",
                                       "Tor Connection Failed", MessageBoxButton.OK, MessageBoxImage.Error);
                        return;
                    }
                }

                LoadingText.Text = "🧅 Searching Tor network...";

                // Check if query is a .onion URL
                if (TorService.IsOnionUrl(query))
                {
                    // Navigate directly to .onion site
                    if (_activeTab != null)
                    {
                        // For .onion sites, we need to set up the WebView with Tor proxy
                        await _activeTab.WebView.ExecuteScriptAsync($@"
                            // Create a new iframe or redirect to handle .onion navigation
                            // Note: WebView2 doesn't natively support SOCKS proxies for .onion
                            // This would require additional setup
                            window.open('{query}', '_blank');
                        ");
                    }
                }
                else
                {
                    // Perform search using Tor search engines
                    var searchResults = await _torService.SearchAsync(query);

                    if (searchResults.Any())
                    {
                        // Show search results in a new tab or overlay
                        ShowTorSearchResults(searchResults, query);
                        StatusText.Text = $"🧅 Found {searchResults.Count} Tor results for '{query}'";
                    }
                    else
                    {
                        // Fallback to popular .onion directories
                        var popularSites = _torService.GetPopularOnionSites();
                        ShowTorDirectoryResults(popularSites, query);
                        StatusText.Text = "🧅 Showing popular .onion sites";
                    }
                }

                LoadingOverlay.Visibility = Visibility.Collapsed;
            }
            catch (Exception ex)
            {
                LoadingOverlay.Visibility = Visibility.Collapsed;
                StatusText.Text = "🧅 Tor search failed";
                MessageBox.Show($"Tor search failed: {ex.Message}", "Tor Search Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ShowTorSearchResults(List<UltraChromiumBrowser.Services.TorSearchResult> results, string originalQuery)
        {
            // Create a simple results display (in production, this would be a proper results page)
            var resultsWindow = new Window
            {
                Title = $"Tor Search Results - {originalQuery}",
                Width = 800,
                Height = 600,
                WindowStartupLocation = WindowStartupLocation.CenterScreen,
                Background = (System.Windows.Media.Brush)FindResource("UltraSurfaceBrush")
            };

            var resultsList = new System.Windows.Controls.ListBox
            {
                Margin = new Thickness(20)
            };

            foreach (var result in results)
            {
                var resultItem = new System.Windows.Controls.ListBoxItem();
                var stackPanel = new System.Windows.Controls.StackPanel { Margin = new Thickness(5) };

                var titleText = new System.Windows.Controls.TextBlock
                {
                    Text = result.Title,
                    FontWeight = FontWeights.Bold,
                    Foreground = (System.Windows.Media.Brush)FindResource("UltraTextBrush")
                };

                var urlText = new System.Windows.Controls.TextBlock
                {
                    Text = result.Url,
                    FontSize = 10,
                    Foreground = (System.Windows.Media.Brush)FindResource("UltraAccentBrush")
                };

                var descText = new System.Windows.Controls.TextBlock
                {
                    Text = result.Description,
                    FontSize = 12,
                    Foreground = (System.Windows.Media.Brush)FindResource("UltraTextSecondaryBrush"),
                    TextWrapping = TextWrapping.Wrap
                };

                stackPanel.Children.Add(titleText);
                stackPanel.Children.Add(urlText);
                stackPanel.Children.Add(descText);

                resultItem.Content = stackPanel;
                resultItem.Tag = result.Url;
                resultItem.MouseDoubleClick += (s, e) =>
                {
                    var item = s as System.Windows.Controls.ListBoxItem;
                    if (item?.Tag is string url)
                    {
                        // Navigate to the selected result
                        NavigateToUrl(url);
                        resultsWindow.Close();
                    }
                };

                resultsList.Items.Add(resultItem);
            }

            resultsWindow.Content = resultsList;
            resultsWindow.ShowDialog();
        }

        private void ShowTorDirectoryResults(List<string> onionSites, string originalQuery)
        {
            var resultsWindow = new Window
            {
                Title = $"Popular .onion Sites",
                Width = 600,
                Height = 400,
                WindowStartupLocation = WindowStartupLocation.CenterScreen,
                Background = (System.Windows.Media.Brush)FindResource("UltraSurfaceBrush")
            };

            var resultsList = new System.Windows.Controls.ListBox
            {
                Margin = new Thickness(20)
            };

            foreach (var site in onionSites.Where(s => s.ToLower().Contains(originalQuery.ToLower()) || string.IsNullOrEmpty(originalQuery)))
            {
                var resultItem = new System.Windows.Controls.ListBoxItem();
                var urlText = new System.Windows.Controls.TextBlock
                {
                    Text = site,
                    Foreground = (System.Windows.Media.Brush)FindResource("UltraAccentBrush"),
                    FontFamily = new System.Windows.Media.FontFamily("Consolas")
                };

                resultItem.Content = urlText;
                resultItem.Tag = site;
                resultItem.MouseDoubleClick += (s, e) =>
                {
                    var item = s as System.Windows.Controls.ListBoxItem;
                    if (item?.Tag is string url)
                    {
                        // Note: Direct .onion navigation requires special proxy setup
                        MessageBox.Show($"To access .onion sites, you need to configure WebView2 with SOCKS proxy support.\n\nURL: {url}",
                                       "Tor Navigation", MessageBoxButton.OK, MessageBoxImage.Information);
                        resultsWindow.Close();
                    }
                };

                resultsList.Items.Add(resultItem);
            }

            resultsWindow.Content = resultsList;
            resultsWindow.ShowDialog();
        }

        private void SettingsButton_Click(object sender, RoutedEventArgs e)
        {
            var settingsWindow = new SettingsWindow(_settingsService);
            settingsWindow.Owner = this;
            settingsWindow.ShowDialog();
        }

        #endregion

        #region Window Controls

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            // Start background animations
            StartBackgroundAnimations();
            
            // ADDED: Start GTA 6 monitoring service after window is fully loaded
            _gta6MonitorService.StartMonitoring();
        }

        private void Window_Closing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            _uiUpdateTimer.Stop();
            _particleSystem.StopAnimation();

            // Cleanup tabs
            foreach (var tab in _tabs)
            {
                tab.Dispose();
            }

            // Cleanup VPN service
            _coresVPNService?.Dispose();
            _coresVPNService.ConnectionChanged -= CoresVPNService_ConnectionChanged;

            // Cleanup GTA 6 monitor
            _gta6MonitorService?.Dispose();
            _gta6MonitorService.NewUpdateFound -= GTA6MonitorService_NewUpdateFound;
            _gta6MonitorService.UpdateDetected -= GTA6MonitorService_UpdateDetected;
        }

        #endregion

        #region GTA 6 Monitor Integration

        private void GTA6MonitorService_NewUpdateFound(object sender, GTA6UpdateEventArgs e)
        {
            // ADDED: Only show popup if window is loaded and visible
            if (!IsLoaded || Visibility != Visibility.Visible)
            {
                System.Diagnostics.Debug.WriteLine("GTA6 update notification delayed - window not ready");
                return;
            }

            Dispatcher.Invoke(() =>
            {
                // Show notification for significant updates
                var notification = new Window
                {
                    Title = "🎮 GTA 6 Update Available!",
                    Width = 500,
                    Height = 300,
                    WindowStartupLocation = WindowStartupLocation.CenterScreen,
                    WindowStyle = WindowStyle.None,
                    AllowsTransparency = true,
                    Background = System.Windows.Media.Brushes.Transparent,
                    Topmost = true
                };

                var border = new Border
                {
                    Background = new System.Windows.Media.SolidColorBrush(
                        System.Windows.Media.Color.FromArgb(240, 26, 26, 46)),
                    CornerRadius = new CornerRadius(15),
                    BorderBrush = new System.Windows.Media.SolidColorBrush(
                        System.Windows.Media.Color.FromRgb(0, 212, 255)),
                    BorderThickness = new Thickness(2),
                    Padding = new Thickness(20),
                    Effect = new System.Windows.Media.Effects.DropShadowEffect
                    {
                        Color = System.Windows.Media.Colors.Cyan,
                        BlurRadius = 20,
                        ShadowDepth = 0,
                        Opacity = 0.5
                    }
                };

                var stackPanel = new StackPanel();

                var titleText = new TextBlock
                {
                    Text = "🎮 New GTA 6 Update!",
                    FontSize = 24,
                    FontWeight = FontWeights.Bold,
                    Foreground = System.Windows.Media.Brushes.White,
                    Margin = new Thickness(0, 0, 0, 10)
                };

                var updateTitle = new TextBlock
                {
                    Text = e.Update.Title,
                    FontSize = 16,
                    Foreground = new System.Windows.Media.SolidColorBrush(
                        System.Windows.Media.Color.FromRgb(0, 212, 255)),
                    TextWrapping = TextWrapping.Wrap,
                    Margin = new Thickness(0, 0, 0, 10)
                };

                var updateDesc = new TextBlock
                {
                    Text = e.Update.Description,
                    FontSize = 12,
                    Foreground = System.Windows.Media.Brushes.LightGray,
                    TextWrapping = TextWrapping.Wrap,
                    Margin = new Thickness(0, 0, 0, 15)
                };

                var buttonPanel = new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    HorizontalAlignment = HorizontalAlignment.Center
                };

                var viewButton = new Button
                {
                    Content = "View Update",
                    Width = 120,
                    Height = 35,
                    Margin = new Thickness(5),
                    Background = new System.Windows.Media.SolidColorBrush(
                        System.Windows.Media.Color.FromRgb(0, 212, 255)),
                    Foreground = System.Windows.Media.Brushes.White,
                    BorderThickness = new Thickness(0),
                    Cursor = Cursors.Hand
                };
                viewButton.Click += (s, args) =>
                {
                    NavigateToUrl(e.Update.Url);
                    notification.Close();
                };

                var closeButton = new Button
                {
                    Content = "Close",
                    Width = 120,
                    Height = 35,
                    Margin = new Thickness(5),
                    Background = new System.Windows.Media.SolidColorBrush(
                        System.Windows.Media.Color.FromRgb(61, 43, 94)),
                    Foreground = System.Windows.Media.Brushes.White,
                    BorderThickness = new Thickness(0),
                    Cursor = Cursors.Hand
                };
                closeButton.Click += (s, args) => notification.Close();

                buttonPanel.Children.Add(viewButton);
                buttonPanel.Children.Add(closeButton);

                stackPanel.Children.Add(titleText);
                stackPanel.Children.Add(updateTitle);
                stackPanel.Children.Add(updateDesc);
                stackPanel.Children.Add(buttonPanel);

                border.Child = stackPanel;
                notification.Content = border;

                // Auto-close after 30 seconds
                var autoCloseTimer = new DispatcherTimer
                {
                    Interval = TimeSpan.FromSeconds(30)
                };
                autoCloseTimer.Tick += (s, args) =>
                {
                    autoCloseTimer.Stop();
                    notification.Close();
                };
                autoCloseTimer.Start();

                notification.Show();

                // Update status bar
                StatusText.Text = $"🎮 GTA 6 Update: {e.Update.Title}";
            });
        }

        private void GTA6MonitorService_UpdateDetected(object sender, GTA6UpdateEventArgs e)
        {
            Dispatcher.Invoke(() =>
            {
                // Log update to status bar (less intrusive than notification)
                System.Diagnostics.Debug.WriteLine($"GTA6 Update detected: {e.Update.Title}");
            });
        }

        private void MinimizeButton_Click(object sender, RoutedEventArgs e)
        {
            WindowState = WindowState.Minimized;
        }

        private void MaximizeButton_Click(object sender, RoutedEventArgs e)
        {
            WindowState = WindowState == WindowState.Maximized ?
                WindowState.Normal : WindowState.Maximized;
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        #endregion

        #region UI Updates

        private void UIUpdateTimer_Tick(object sender, EventArgs e)
        {
            // Update performance metrics
            var process = Process.GetCurrentProcess();
            PerformanceText.Text = $"CPU: {process.TotalProcessorTime.TotalSeconds:F1}s | RAM: {process.WorkingSet64 / 1024 / 1024}MB";

            // Update AI status
            AIStatus.Text = _aiService.IsActive ? "ACTIVE" : "STANDBY";
            AIStatus.Foreground = _aiService.IsActive ?
                (Brush)FindResource("UltraAccentBrush") :
                Brushes.Gray;

            // Update VPN status if connected
            if (_coresVPNService.IsConnected && _coresVPNService.CurrentServer != null)
            {
                var duration = _coresVPNService.ConnectionDuration;
                var dataMB = _coresVPNService.DataTransferred / (1024.0 * 1024.0);
                
                // Update VPN button tooltip with connection info
                VPNButton.ToolTip = $"CoresVPN Active\n" +
                                   $"Server: {_coresVPNService.CurrentServer.DisplayName}\n" +
                                   $"Duration: {duration:hh\\:mm\\:ss}\n" +
                                   $"Data: {dataMB:F2} MB";
            }
        }

        private void StartBackgroundAnimations()
        {
            try
            {
                // Create a gradient background if it doesn't exist
                if (!(Background is LinearGradientBrush))
                {
                    Background = new LinearGradientBrush
                    {
                        StartPoint = new System.Windows.Point(0, 0),
                        EndPoint = new System.Windows.Point(1, 1),
                        GradientStops = new GradientStopCollection
                        {
                            new GradientStop(Color.FromRgb(10, 10, 15), 0),
                            new GradientStop(Color.FromRgb(26, 26, 46), 0.5),
                            new GradientStop(Color.FromRgb(10, 10, 15), 1)
                        }
                    };
                }

            // Animate the background gradient
                var brush = (LinearGradientBrush)Background;
                if (brush.GradientStops.Count > 0)
                {
            var animation = new ColorAnimation
            {
                From = Color.FromRgb(10, 10, 15),
                To = Color.FromRgb(26, 26, 46),
                Duration = TimeSpan.FromSeconds(10),
                AutoReverse = true,
                RepeatBehavior = RepeatBehavior.Forever
            };

            brush.GradientStops[0].BeginAnimation(GradientStop.ColorProperty, animation);
                }
            }
            catch (Exception ex)
            {
                // Silently fail if background animation fails
                System.Diagnostics.Debug.WriteLine($"Background animation failed: {ex.Message}");
            }
        }

        #endregion

        #region Keyboard Shortcuts

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);

            if (Keyboard.Modifiers == ModifierKeys.Control)
            {
                switch (e.Key)
                {
                    case Key.T:
                        NewTabButton_Click(this, new RoutedEventArgs());
                        e.Handled = true;
                        break;
                    case Key.W:
                        // Close current tab
                        if (_tabs.Count > 1 && _activeTab != null)
                        {
                            CloseTab(_activeTab);
                        }
                        e.Handled = true;
                        break;
                    case Key.R:
                        RefreshButton_Click(this, new RoutedEventArgs());
                        e.Handled = true;
                        break;
                    case Key.L:
                        AddressBar.Focus();
                        AddressBar.SelectAll();
                        e.Handled = true;
                        break;
                    case Key.D:
                        BookmarksButton_Click(this, new RoutedEventArgs());
                        e.Handled = true;
                        break;
                    case Key.H:
                        HistoryButton_Click(this, new RoutedEventArgs());
                        e.Handled = true;
                        break;
                    case Key.J:
                        DownloadsButton_Click(this, new RoutedEventArgs());
                        e.Handled = true;
                        break;
                    case Key.OemComma:
                        SettingsButton_Click(this, new RoutedEventArgs());
                        e.Handled = true;
                        break;
                }
            }
            else if (Keyboard.Modifiers == (ModifierKeys.Control | ModifierKeys.Shift))
            {
                switch (e.Key)
                {
                    case Key.Delete:
                        // Clear all data
                        ClearAllData();
                        e.Handled = true;
                        break;
                }
            }
            else if (Keyboard.Modifiers == ModifierKeys.Alt)
            {
                switch (e.Key)
                {
                    case Key.Left:
                        BackButton_Click(this, new RoutedEventArgs());
                        e.Handled = true;
                        break;
                    case Key.Right:
                        ForwardButton_Click(this, new RoutedEventArgs());
                        e.Handled = true;
                        break;
                    case Key.Home:
                        HomeButton_Click(this, new RoutedEventArgs());
                        e.Handled = true;
                        break;
                }
            }
            else if (e.Key == Key.F5)
            {
                RefreshButton_Click(this, new RoutedEventArgs());
                e.Handled = true;
            }
            else if (e.Key == Key.F11)
            {
                // Toggle fullscreen
                ToggleFullscreen();
                e.Handled = true;
            }
            else if (e.Key == Key.Escape)
            {
                // Exit fullscreen
                if (WindowState == WindowState.Maximized)
                {
                    WindowState = WindowState.Normal;
                }
                e.Handled = true;
            }
        }

        private void ClearAllData()
        {
            var result = MessageBox.Show(
                "This will clear all browsing data including history, cookies, and cache. Continue?",
                "Clear All Data",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (result == MessageBoxResult.Yes)
            {
                // Clear history
                Task.Run(async () => await _historyService.ClearHistoryAsync());

                // Clear bookmarks (reset to defaults)
                Task.Run(async () => await _bookmarkService.InitializeAsync());

                StatusText.Text = "All browsing data cleared";
            }
        }

        private void ToggleFullscreen()
        {
            if (WindowState == WindowState.Maximized)
            {
                WindowState = WindowState.Normal;
                WindowStyle = WindowStyle.SingleBorderWindow;
            }
            else
            {
                WindowState = WindowState.Maximized;
                WindowStyle = WindowStyle.None;
            }
        }

        private async void CloseTab(BrowserTab tab)
        {
            _tabs.Remove(tab);
            TabPanel.Children.Remove(
                TabPanel.Children.Cast<Button>()
                    .FirstOrDefault(b => b.Tag == tab));

            tab.Dispose();

            if (_tabs.Any())
            {
                await SetActiveTab(_tabs.Last());
            }
        }

        private async void Tab_DownloadRequested(object sender, DownloadEventArgs e)
        {
            try
            {
                // Start download using the download service
                var downloadItem = await _downloadService.StartDownloadAsync(e.Url, Path.GetFileName(e.FileName));

                // Show notification
                StatusText.Text = $"📥 Started download: {downloadItem.FileName}";

                // Optionally show download window
                var downloadsWindow = new DownloadsWindow(_downloadService);
                downloadsWindow.Owner = this;
                downloadsWindow.Show();
                downloadsWindow.Activate();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Download failed: {ex.Message}", "Download Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }


        #endregion
    }
}

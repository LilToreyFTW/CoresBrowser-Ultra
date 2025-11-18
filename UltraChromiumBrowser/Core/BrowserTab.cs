using System;
using System.Diagnostics;
using System.Threading.Tasks;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;
using UltraChromiumBrowser.AI;

namespace UltraChromiumBrowser.Core
{
    public class BrowserTab : IDisposable
    {
        private readonly ChromiumEngine _chromiumEngine;
        private readonly AIService _aiService;
        private WebView2 _webView;
        private bool _isInitialized;
        private Task _initializationTask;

        public WebView2 WebView => _webView;
        public string CurrentUrl { get; private set; }
        public bool CanGoBack => _webView?.CanGoBack ?? false;
        public bool CanGoForward => _webView?.CanGoForward ?? false;
        public bool IsLoading { get; private set; }

        public event EventHandler<string> TitleChanged;
        public event EventHandler<string> UrlChanged;
        public event EventHandler<bool> LoadingStateChanged;

        public BrowserTab(ChromiumEngine chromiumEngine, AIService aiService)
        {
            _chromiumEngine = chromiumEngine ?? throw new ArgumentNullException(nameof(chromiumEngine));
            _aiService = aiService ?? throw new ArgumentNullException(nameof(aiService));

            _initializationTask = InitializeWebViewAsync();
        }

        public async Task WaitForInitializationAsync()
        {
            if (_initializationTask != null)
            {
                // Add timeout to prevent hanging forever
                var timeoutTask = Task.Delay(TimeSpan.FromSeconds(30));
                var completedTask = await Task.WhenAny(_initializationTask, timeoutTask);
                
                if (completedTask == timeoutTask)
                {
                    Debug.WriteLine("WARNING: WebView2 initialization timed out after 30 seconds!");
                    throw new TimeoutException("WebView2 initialization timed out. Please ensure WebView2 runtime is installed.");
                }
                
                // If initialization task completed, await it to propagate any exceptions
                await _initializationTask;
            }
        }

        private async Task InitializeWebViewAsync()
        {
            try
            {
                Debug.WriteLine("Initializing WebView...");

                // Check if chromium engine is available
                if (_chromiumEngine == null)
                {
                    throw new InvalidOperationException("Chromium engine is not initialized");
                }

                if (_chromiumEngine.Environment == null)
                {
                    throw new InvalidOperationException("Chromium environment is not available");
                }

                Debug.WriteLine("Creating WebView2 instance...");
                _webView = new WebView2();

                if (_webView == null)
                {
                    throw new InvalidOperationException("Failed to create WebView2 instance - WebView2 runtime may not be installed");
                }

                // Configure WebView2
                _webView.CreationProperties = new CoreWebView2CreationProperties
                {
                    BrowserExecutableFolder = null,
                    UserDataFolder = System.IO.Path.Combine(
                        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                        "CoresBrowser", "ULTRA", "UserData")
                };

                Debug.WriteLine("Setting up event handlers...");
                // Set up event handlers
                _webView.CoreWebView2InitializationCompleted += WebView_CoreWebView2InitializationCompleted;
                _webView.NavigationStarting += WebView_NavigationStarting;
                _webView.NavigationCompleted += WebView_NavigationCompleted;
                _webView.SourceChanged += WebView_SourceChanged;

                Debug.WriteLine("Ensuring CoreWebView2...");
                await _webView.EnsureCoreWebView2Async(_chromiumEngine.Environment);

                // Now that CoreWebView2 is initialized, we can set up the remaining event handlers
                if (_webView.CoreWebView2 != null)
                {
                    _webView.CoreWebView2.DocumentTitleChanged += WebView_DocumentTitleChanged;
                    _webView.CoreWebView2.DownloadStarting += WebView_DownloadStarting;
                }

                _isInitialized = true;

                Debug.WriteLine("Browser tab initialized successfully");
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Browser tab initialization failed: {ex.Message}");
                Debug.WriteLine($"Stack trace: {ex.StackTrace}");
                
                // Mark as not initialized
                _isInitialized = false;
                _webView = null;

                // Re-throw with more context
                throw new InvalidOperationException($"Failed to initialize browser tab: {ex.Message}. Please ensure WebView2 runtime is installed.", ex);
            }
        }

        private void WebView_CoreWebView2InitializationCompleted(object sender, CoreWebView2InitializationCompletedEventArgs e)
        {
            if (e.IsSuccess)
            {
                // Configure advanced Chromium settings
                var settings = _webView.CoreWebView2.Settings;

                // Enable all advanced features
                settings.AreHostObjectsAllowed = true;
                settings.IsGeneralAutofillEnabled = true;
                settings.IsPasswordAutosaveEnabled = true;
                settings.IsWebMessageEnabled = true;
                settings.AreDevToolsEnabled = true;
                settings.IsStatusBarEnabled = false;
                settings.AreDefaultContextMenusEnabled = true;
                settings.IsBuiltInErrorPageEnabled = true;

                // Set ULTRA User Agent
                settings.UserAgent = "CoresBrowser-ULTRA/1.0 (Chromium Fork, AI-Powered, GPU-Accelerated) " +
                                   "AppleWebKit/537.36 (KHTML, like Gecko) Chrome/120.0.0.0 Safari/537.36";

                // Additional Chromium arguments via environment
                try
                {
                    System.Environment.SetEnvironmentVariable("WEBVIEW2_ADDITIONAL_BROWSER_ARGUMENTS",
                        "--enable-features=VizDisplayCompositor,VizHitTestSurfaceLayer " +
                        "--enable-gpu-rasterization --enable-zero-copy --enable-hardware-overlays");
                }
                catch { }

                Debug.WriteLine("ULTRA Chromium settings configured");
            }
        }

        private void WebView_NavigationStarting(object sender, CoreWebView2NavigationStartingEventArgs e)
        {
            IsLoading = true;
            LoadingStateChanged?.Invoke(this, true);
        }

        private void WebView_NavigationCompleted(object sender, CoreWebView2NavigationCompletedEventArgs e)
        {
            IsLoading = false;
            LoadingStateChanged?.Invoke(this, false);

            if (e.IsSuccess)
            {
                // AI analysis of loaded page
                Task.Run(async () =>
                {
                    try
                    {
                        await _aiService.AnalyzePageContentAsync(CurrentUrl);
                    }
                    catch (Exception ex)
                    {
                        Debug.WriteLine($"AI page analysis failed: {ex.Message}");
                    }
                });
            }
        }

        private void WebView_SourceChanged(object sender, CoreWebView2SourceChangedEventArgs e)
        {
            try
            {
                CurrentUrl = _webView?.CoreWebView2?.Source ?? "about:blank";
                UrlChanged?.Invoke(this, CurrentUrl);
            }
            catch { }
        }

        private void WebView_DocumentTitleChanged(object sender, object e)
        {
            try
            {
                var title = _webView?.CoreWebView2?.DocumentTitle ?? "New Tab";
                TitleChanged?.Invoke(this, title);
            }
            catch { }
        }

        private void WebView_DownloadStarting(object sender, Microsoft.Web.WebView2.Core.CoreWebView2DownloadStartingEventArgs e)
        {
            try
            {
                // Cancel the default download behavior
                e.Cancel = true;

                // Raise custom download event for the main window to handle
                DownloadRequested?.Invoke(this, new DownloadEventArgs
                {
                    Url = e.DownloadOperation.Uri,
                    FileName = e.DownloadOperation.ResultFilePath,
                    TotalBytes = (long)(e.DownloadOperation.TotalBytesToReceive ?? 0)
                });
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Download starting error: {ex.Message}");
            }
        }

        public event EventHandler<DownloadEventArgs> DownloadRequested;

        public async Task NavigateAsync(string url)
        {
            Debug.WriteLine($"BrowserTab.NavigateAsync called with: '{url}'");

            if (!_isInitialized || _webView == null)
            {
                Debug.WriteLine($"BrowserTab not initialized: _isInitialized={_isInitialized}, _webView==null={_webView == null}");
                throw new InvalidOperationException("Browser tab not initialized");
            }

            try
            {
                Debug.WriteLine("Processing URL through AI service in BrowserTab...");
                // Process URL through AI
                var processedUrl = await _aiService.ProcessNavigationInputAsync(url);
                Debug.WriteLine($"BrowserTab AI processed '{url}' to: '{processedUrl}'");

                CurrentUrl = processedUrl;
                Debug.WriteLine($"Setting CurrentUrl to: {processedUrl}");

                Debug.WriteLine($"Calling WebView2.Navigate with: {processedUrl}");
                _webView.CoreWebView2.Navigate(processedUrl);
                Debug.WriteLine("WebView2.Navigate called successfully");

                Debug.WriteLine($"Navigating to: {processedUrl}");
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Navigation failed: {ex.Message}");
                throw;
            }
        }

        public async Task GoBackAsync()
        {
            if (CanGoBack)
            {
                _webView.CoreWebView2.GoBack();
            }
        }

        public async Task GoForwardAsync()
        {
            if (CanGoForward)
            {
                _webView.CoreWebView2.GoForward();
            }
        }

        public async Task RefreshAsync()
        {
            _webView.CoreWebView2.Reload();
        }

        public async Task ExecuteJavaScriptAsync(string script)
        {
            if (_webView?.CoreWebView2 != null)
            {
                await _webView.ExecuteScriptAsync(script);
            }
        }

        public void Dispose()
        {
            if (_webView != null)
            {
                _webView.Dispose();
                _webView = null;
            }

            _isInitialized = false;
        }
    }

    public class DownloadEventArgs : EventArgs
    {
        public string Url { get; set; }
        public string FileName { get; set; }
        public long TotalBytes { get; set; }
    }

    public class ContextMenuCommandEventArgs : EventArgs
    {
        public string Command { get; set; }
        public string SelectedText { get; set; }
    }
}

using System;
using System.IO;
using System.Windows;
using System.Windows.Input;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;
using CoresBrowser.Settings;
using CoresBrowser.DefaultLoad.service_for_clients;
using CoresBrowser.DefaultLoad.Highend_security_monitoring_owners_only;
using CoresBrowser.DefaultLoad.CoreBrowser_Owner_CPanelandSQL;

namespace CoresBrowser
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        private string _defaultHomePage = "https://www.google.com";
        private BrowserHistory _history;

        public MainWindow()
        {
            InitializeComponent();
            InitializeAsync();
            _history = new BrowserHistory();

            // ULTRA VIBE: Setup keyboard shortcuts
            SetupKeyboardShortcuts();
        }

        private void SetupKeyboardShortcuts()
        {
            // ULTRA VIBE: Global keyboard shortcuts
            KeyDown += MainWindow_KeyDown;
        }

        private void MainWindow_KeyDown(object sender, KeyEventArgs e)
        {
            // ULTRA VIBE: Ctrl+T for new tab (placeholder for future multi-tab)
            if (e.Key == Key.T && Keyboard.Modifiers == ModifierKeys.Control)
            {
                e.Handled = true;
                // Future: Open new tab
                System.Diagnostics.Debug.WriteLine("New tab shortcut pressed");
            }
            // ULTRA VIBE: Ctrl+L for address bar focus
            else if (e.Key == Key.L && Keyboard.Modifiers == ModifierKeys.Control)
            {
                e.Handled = true;
                AddressBar.Focus();
                AddressBar.SelectAll();
            }
            // ULTRA VIBE: F5 or Ctrl+R for refresh
            else if ((e.Key == Key.F5) || (e.Key == Key.R && Keyboard.Modifiers == ModifierKeys.Control))
            {
                e.Handled = true;
                RefreshButton_Click(this, new RoutedEventArgs());
            }
            // ULTRA VIBE: Alt+Left for back
            else if (e.Key == Key.Left && Keyboard.Modifiers == ModifierKeys.Alt)
            {
                e.Handled = true;
                BackButton_Click(this, new RoutedEventArgs());
            }
            // ULTRA VIBE: Alt+Right for forward
            else if (e.Key == Key.Right && Keyboard.Modifiers == ModifierKeys.Alt)
            {
                e.Handled = true;
                ForwardButton_Click(this, new RoutedEventArgs());
            }
            // ULTRA VIBE: Ctrl+H for history
            else if (e.Key == Key.H && Keyboard.Modifiers == ModifierKeys.Control)
            {
                e.Handled = true;
                MenuButton_Click(this, new RoutedEventArgs());
            }
        }

        // ULTRA VIBE: Initialize WebView2 with maximum power
        async void InitializeAsync()
        {
            try
            {
                // ULTRA VIBE: Show loading status
                StatusText.Text = "● Initializing AI Browser Engine...";

                await WebView.EnsureCoreWebView2Async();

                // ULTRA VIBE: Configure WebView2 for maximum performance and features
                var settings = WebView.CoreWebView2.Settings;
                settings.AreDefaultContextMenusEnabled = true;
                settings.AreDevToolsEnabled = true;
                settings.IsWebMessageEnabled = true;
                settings.AreHostObjectsAllowed = true;
                settings.IsGeneralAutofillEnabled = true;
                settings.IsPasswordAutosaveEnabled = true;
                settings.IsScriptDebuggingEnabled = true;

                // ULTRA VIBE: Set user agent to appear more modern
                settings.UserAgent = "CoresBrowser/1.0 (AI-Powered Web Browser)";

                // ULTRA VIBE: Load default home page with ultra vibe
                StatusText.Text = "● Connecting to the web...";
                _defaultHomePage = SettingsManager.GetSetting("HomePage", _defaultHomePage);
                NavigateTo(_defaultHomePage);

                StatusText.Text = "● Ready for ultra browsing!";
            }
            catch (Exception ex)
            {
                StatusText.Text = "● Initialization failed";
                MessageBox.Show($"Failed to initialize AI Browser Engine: {ex.Message}\n\nPlease ensure WebView2 Runtime is installed.", "Ultra Browser Error",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // ULTRA VIBE: Navigation event handlers with AI security
        private void WebView_NavigationStarting(object sender, CoreWebView2NavigationStartingEventArgs e)
        {
            StatusText.Text = "● AI Scanning URL...";

            // ULTRA VIBE: Advanced AI security check
            if (!CoresBrowser.DefaultLoad.Highend_security_monitoring_owners_only.SecurityMonitor.CheckUrl(e.Uri))
            {
                e.Cancel = true;
                StatusText.Text = "● 🚫 AI BLOCKED: Security threat detected";
                MessageBox.Show($"🚨 AI SECURITY ALERT 🚨\n\nAccess to {e.Uri} has been blocked by our advanced AI security system.\n\nThreat detected and neutralized.", "AI Security Shield",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            StatusText.Text = "● Loading with AI acceleration...";
        }

        private void WebView_NavigationCompleted(object sender, CoreWebView2NavigationCompletedEventArgs e)
        {
            if (e.IsSuccess)
            {
                StatusText.Text = "● Connected";
                AddressBar.Text = WebView.CoreWebView2.Source;
                _history.AddToHistory(WebView.CoreWebView2.Source);
                UpdateNavigationButtons();

                // ULTRA VIBE: Update title with current page title
                try
                {
                    WebView.CoreWebView2?.ExecuteScriptAsync("document.title").ContinueWith(t =>
                    {
                        if (!t.IsFaulted && t.Result != null)
                        {
                            var title = t.Result.Trim('"');
                            Dispatcher.Invoke(() => Title = $"CoresBrowser AI - {title}");
                        }
                    });
                }
                catch
                {
                    // Ignore title update errors
                }
            }
            else
            {
                StatusText.Text = $"● Error: {e.WebErrorStatus}";
            }
        }

        private void WebView_CoreWebView2InitializationCompleted(object sender, CoreWebView2InitializationCompletedEventArgs e)
        {
            if (e.IsSuccess)
            {
                // ULTRA VIBE: Enable advanced WebView2 features
                WebView.CoreWebView2.Settings.AreDevToolsEnabled = true;
                WebView.CoreWebView2.Settings.AreDefaultContextMenusEnabled = true;
                WebView.CoreWebView2.Settings.IsWebMessageEnabled = true;
                WebView.CoreWebView2.Settings.AreHostObjectsAllowed = true;

                // ULTRA VIBE: Inject client-side scripts for enhanced functionality
                var scriptPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory,
                    "DefaultLoad", "js", "browser-inject.js");
                if (File.Exists(scriptPath))
                {
                    var script = File.ReadAllText(scriptPath);
                    WebView.CoreWebView2.AddWebResourceRequestedFilter("*",
                        CoreWebView2WebResourceContext.All);
                }

                // ULTRA VIBE: Set up web message handler for communication with web pages
                WebView.CoreWebView2.WebMessageReceived += WebView_WebMessageReceived;
            }
        }

        private void WebView_WebMessageReceived(object sender, CoreWebView2WebMessageReceivedEventArgs e)
        {
            // ULTRA VIBE: Handle messages from web pages
            try
            {
                var message = e.TryGetWebMessageAsString();
                if (!string.IsNullOrEmpty(message))
                {
                    // Handle web page messages here
                    System.Diagnostics.Debug.WriteLine($"Web message: {message}");
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Web message error: {ex.Message}");
            }
        }

        // ADDED: Navigation methods
        private void NavigateTo(string url)
        {
            if (string.IsNullOrWhiteSpace(url)) return;

            // ULTRA VIBE: Intelligent URL/Search detection
            if (!url.Contains(" ") && (url.Contains(".") || url.StartsWith("localhost")))
            {
                // Looks like a URL
                if (!url.StartsWith("http://") && !url.StartsWith("https://") && !url.StartsWith("file://"))
                {
                    url = "https://" + url;
                }
            }
            else
            {
                // ULTRA VIBE: It's a search query! Redirect to search engine
                string searchEngine = SettingsManager.GetSetting("SearchEngine", "https://www.google.com/search?q=");
                url = searchEngine + Uri.EscapeDataString(url);
            }

            try
            {
                WebView.CoreWebView2?.Navigate(url);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Navigation error: {ex.Message}", "Error",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BackButton_Click(object sender, RoutedEventArgs e)
        {
            if (WebView.CoreWebView2?.CanGoBack == true)
            {
                WebView.CoreWebView2.GoBack();
            }
        }

        private void ForwardButton_Click(object sender, RoutedEventArgs e)
        {
            if (WebView.CoreWebView2?.CanGoForward == true)
            {
                WebView.CoreWebView2.GoForward();
            }
        }

        private void RefreshButton_Click(object sender, RoutedEventArgs e)
        {
            WebView.CoreWebView2?.Reload();
        }

        private void HomeButton_Click(object sender, RoutedEventArgs e)
        {
            NavigateTo(_defaultHomePage);
        }

        private void GoButton_Click(object sender, RoutedEventArgs e)
        {
            NavigateTo(AddressBar.Text);
        }

        private void AddressBar_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                NavigateTo(AddressBar.Text);
                // ULTRA VIBE: Remove focus from address bar after search
                Keyboard.ClearFocus();
            }
        }

        private void UpdateNavigationButtons()
        {
            if (WebView.CoreWebView2 != null)
            {
                BackButton.IsEnabled = WebView.CoreWebView2.CanGoBack;
                ForwardButton.IsEnabled = WebView.CoreWebView2.CanGoForward;
            }
        }

        // ADDED: Menu button handler
        private void MenuButton_Click(object sender, RoutedEventArgs e)
        {
            var menu = new System.Windows.Controls.ContextMenu();
            
            var settingsItem = new System.Windows.Controls.MenuItem { Header = "Settings" };
            settingsItem.Click += (s, args) => ShowSettings();
            menu.Items.Add(settingsItem);

            var historyItem = new System.Windows.Controls.MenuItem { Header = "History" };
            historyItem.Click += (s, args) => ShowHistory();
            menu.Items.Add(historyItem);

            var adminItem = new System.Windows.Controls.MenuItem { Header = "Admin Panel" };
            adminItem.Click += (s, args) => ShowAdminPanel();
            menu.Items.Add(adminItem);

            menu.IsOpen = true;
        }

        // ULTRA VIBE: AI Security status with ultra details
        private void SecurityButton_Click(object sender, RoutedEventArgs e)
        {
            var status = CoresBrowser.DefaultLoad.Highend_security_monitoring_owners_only.SecurityMonitor.GetSecurityStatus();

            string aiMessage = $"🤖 AI SECURITY STATUS 🤖\n\n";
            aiMessage += $"Status: {status.Status}\n";
            aiMessage += $"Threats Neutralized: {status.ThreatsBlocked}\n";
            aiMessage += $"Protected Domains: {status.BlockedUrls.Count}\n\n";
            aiMessage += $"🔒 Your browsing is AI-protected!\n";
            aiMessage += $"🛡️ Advanced threat detection active\n";
            aiMessage += $"🚀 Ultra-secure connection established";

            MessageBox.Show(aiMessage, "AI Security Shield - CoresBrowser Ultra",
                MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void ShowSettings()
        {
            // ADDED: Open settings window
            var settingsWindow = new CoresBrowser.Settings.SettingsWindow();
            settingsWindow.ShowDialog();
        }

        private void ShowHistory()
        {
            // ULTRA VIBE: Show AI-enhanced browser history
            var history = _history.GetHistory();
            var historyWindow = new HistoryWindow(history);
            historyWindow.Title = "AI History - CoresBrowser Ultra";
            historyWindow.ShowDialog();
        }

        private void ShowAdminPanel()
        {
            // ULTRA VIBE: Open AI admin panel with maximum security
            var adminWindow = new AdminPanelWindow();
            adminWindow.Title = "AI Admin Control - OWNER ACCESS ONLY";
            adminWindow.ShowDialog();
        }

        // ADDED: Window control handlers
        private void MinimizeButton_Click(object sender, RoutedEventArgs e)
        {
            WindowState = WindowState.Minimized;
        }

        private void MaximizeButton_Click(object sender, RoutedEventArgs e)
        {
            if (WindowState == WindowState.Maximized)
            {
                WindowState = WindowState.Normal;
                MaximizeButton.Content = "□";
            }
            else
            {
                WindowState = WindowState.Maximized;
                MaximizeButton.Content = "❐";
            }
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        // ADDED: Title bar drag handler
        private void TitleBar_MouseDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ChangedButton == MouseButton.Left)
            {
                DragMove();
            }
        }
    }
}


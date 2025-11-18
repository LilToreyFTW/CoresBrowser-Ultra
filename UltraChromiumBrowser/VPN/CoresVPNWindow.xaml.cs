using System;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using UltraChromiumBrowser.Services;

namespace UltraChromiumBrowser.VPN
{
    public partial class CoresVPNWindow : Window
    {
        private readonly CoresVPNService _vpnService;
        private readonly DispatcherTimer _statsTimer;
        private DateTime _connectionStartTime;

        public CoresVPNWindow(CoresVPNService vpnService)
        {
            InitializeComponent();

            _vpnService = vpnService ?? throw new ArgumentNullException(nameof(vpnService));

            // Setup stats update timer
            _statsTimer = new DispatcherTimer
            {
                Interval = TimeSpan.FromSeconds(1)
            };
            _statsTimer.Tick += StatsTimer_Tick;

            // Subscribe to VPN events
            _vpnService.ConnectionChanged += VPNService_ConnectionChanged;

            UpdateUI();
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            // Check if user is already authenticated
            if (_vpnService.IsAuthenticated)
            {
                ShowMainContent();
            }
            else
            {
                ShowAuthPanel();
            }

            // Populate server list
            var servers = _vpnService.GetAvailableServers();
            ServerComboBox.ItemsSource = servers;
            ServerComboBox.DisplayMemberPath = "DisplayName";

            // Select best server by default
            var bestServer = servers.OrderBy(s => s.Ping).ThenBy(s => s.Load).FirstOrDefault();
            if (bestServer != null)
            {
                ServerComboBox.SelectedItem = bestServer;
            }

            UpdateUI();
        }

        private async void ConnectButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (_vpnService.IsConnected)
                {
                    // Disconnect
                    await _vpnService.DisconnectAsync();
                    _statsTimer.Stop();
                }
                else
                {
                    // Connect
                    var selectedServer = ServerComboBox.SelectedItem as CoresVPNService.VPNServer;
                    ConnectButton.Content = "Connecting...";
                    ConnectButton.IsEnabled = false;

                    var connected = await _vpnService.ConnectAsync(selectedServer);

                    if (connected)
                    {
                        _connectionStartTime = DateTime.Now;
                        _statsTimer.Start();
                    }
                    else
                    {
                        MessageBox.Show("Failed to connect to VPN. Please try again.", 
                                       "Connection Failed", MessageBoxButton.OK, MessageBoxImage.Error);
                    }

                    ConnectButton.IsEnabled = true;
                }

                UpdateUI();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"VPN connection error: {ex.Message}", 
                               "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                ConnectButton.IsEnabled = true;
                UpdateUI();
            }
        }

        private async void ServerComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (ServerComboBox.SelectedItem is CoresVPNService.VPNServer server && _vpnService.IsConnected)
            {
                // Reconnect with new server
                await _vpnService.DisconnectAsync();
                await Task.Delay(500);
                await _vpnService.ConnectAsync(server);
                _connectionStartTime = DateTime.Now;
            }
        }

        private void VPNService_ConnectionChanged(object sender, CoresVPNService.VPNConnectionEventArgs e)
        {
            Dispatcher.Invoke(() =>
            {
                UpdateUI();
            });
        }


        private async void UpdateUI()
        {
            if (_vpnService.IsConnected)
            {
                ConnectButton.Content = "Disconnect";
                ConnectButton.Background = System.Windows.Media.Brushes.DarkRed;
                StatusPanel.Visibility = Visibility.Visible;
                ServerComboBox.Visibility = Visibility.Visible;
                StatusText.Text = "🛡️ Connected";
                StatusText.Foreground = System.Windows.Media.Brushes.LimeGreen;

                if (_vpnService.CurrentServer != null)
                {
                    ServerText.Text = $"Server: {_vpnService.CurrentServer.DisplayName}";
                    await UpdateIPAddress();
                }
            }
            else if (_vpnService.IsConnecting)
            {
                ConnectButton.Content = "Connecting...";
                ConnectButton.IsEnabled = false;
                StatusPanel.Visibility = Visibility.Visible;
                StatusText.Text = "🔄 Connecting...";
                StatusText.Foreground = System.Windows.Media.Brushes.Orange;
            }
            else
            {
                ConnectButton.Content = "Start 7-day free trial";
                ConnectButton.Background = new System.Windows.Media.SolidColorBrush(
                    System.Windows.Media.Color.FromRgb(61, 43, 94));
                StatusPanel.Visibility = Visibility.Collapsed;
                ServerComboBox.Visibility = Visibility.Visible;
            }
        }

        private async Task UpdateIPAddress()
        {
            try
            {
                var ip = await _vpnService.GetCurrentIPAsync();
                IPText.Text = $"IP: {ip}";
            }
            catch
            {
                IPText.Text = "IP: Unknown";
            }
        }

        private void StatsTimer_Tick(object sender, EventArgs e)
        {
            if (_vpnService.IsConnected)
            {
                var duration = DateTime.Now - _connectionStartTime;
                var dataMB = _vpnService.DataTransferred / (1024.0 * 1024.0);

                StatsText.Text = $"Duration: {duration:hh\\:mm\\:ss} | Data: {dataMB:F2} MB";
            }
        }

        // AUTHENTICATION METHODS
        private async void LoginButton_Click(object sender, RoutedEventArgs e)
        {
            var username = UsernameTextBox.Text?.Trim();
            var password = PasswordBox.Password;

            if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(password))
            {
                AuthStatusText.Text = "❌ Please enter username and password";
                return;
            }

            LoginButton.IsEnabled = false;
            LoginButton.Content = "🔄 LOGGING IN...";

            try
            {
                var success = await _vpnService.LoginAsync(username, password);

                if (success)
                {
                    AuthStatusText.Text = "✅ Login successful!";
                    await Task.Delay(1000); // Show success message
                    ShowMainContent();
                    UpdateUserInfo();
                }
                else
                {
                    AuthStatusText.Text = "❌ Invalid username or password";
                }
            }
            catch (Exception ex)
            {
                AuthStatusText.Text = $"❌ Login error: {ex.Message}";
            }
            finally
            {
                LoginButton.IsEnabled = true;
                LoginButton.Content = "🔑 LOGIN";
            }
        }

        private void LogoutButton_Click(object sender, RoutedEventArgs e)
        {
            _vpnService.Logout();
            ShowAuthPanel();
            ClearUserInfo();
        }

        private void ShowAuthPanel()
        {
            AuthPanel.Visibility = Visibility.Visible;
            MainContent.Visibility = Visibility.Collapsed;
            AuthStatusText.Text = "";
            UsernameTextBox.Text = "";
            PasswordBox.Password = "";
        }

        private void ShowMainContent()
        {
            AuthPanel.Visibility = Visibility.Collapsed;
            MainContent.Visibility = Visibility.Visible;

            // Launch the main VPN window with global map
            var mainWindow = new MainVPNWindow(_vpnService);
            mainWindow.Show();
            this.Close(); // Close the auth window
        }

        private void UpdateUserInfo()
        {
            if (_vpnService.CurrentUser != null)
            {
                var user = _vpnService.CurrentUser;
                UserInfoText.Text = $"👤 User: {user.Username}";
                AccountTypeText.Text = $"💎 Account: {user.AccountType}";
                LicenseKeyText.Text = $"🔑 License: {user.LicenseKey}";
            }
        }

        private void ClearUserInfo()
        {
            UserInfoText.Text = "👤 User: Loading...";
            AccountTypeText.Text = "💎 Account: Loading...";
            LicenseKeyText.Text = "🔑 License: Loading...";
        }

        private void ExistingUserLink_MouseLeftButtonDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            // Show login/activation window
            MessageBox.Show("CoresVPN Account Management\n\n" +
                           "Enter your CoresVPN activation key or sign in to your account.",
                           "CoresVPN Account", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        protected override void OnClosed(EventArgs e)
        {
            base.OnClosed(e);

            _statsTimer.Stop();
            _vpnService.ConnectionChanged -= VPNService_ConnectionChanged;
        }
    }
}

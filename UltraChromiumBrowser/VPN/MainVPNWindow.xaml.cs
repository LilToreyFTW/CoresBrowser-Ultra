using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
using UltraChromiumBrowser.Services;

namespace UltraChromiumBrowser.VPN
{
    public partial class MainVPNWindow : Window
    {
        private readonly CoresVPNService _vpnService;
        private readonly DispatcherTimer _statsTimer;
        private readonly DispatcherTimer _speedUpdateTimer;
        private DateTime _connectionStartTime;
        private readonly Dictionary<string, Ellipse> _serverMarkers = new Dictionary<string, Ellipse>();
        private readonly Dictionary<string, Border> _serverListItems = new Dictionary<string, Border>();
        private CoresVPNService.VPNServer _selectedServer;

        public MainVPNWindow(CoresVPNService vpnService)
        {
            InitializeComponent();

            _vpnService = vpnService ?? throw new ArgumentNullException(nameof(vpnService));

            // Setup timers
            _statsTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
            _statsTimer.Tick += StatsTimer_Tick;

            _speedUpdateTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(30) };
            _speedUpdateTimer.Tick += SpeedUpdateTimer_Tick;

            // Subscribe to VPN events
            _vpnService.ConnectionChanged += VPNService_ConnectionChanged;
            _vpnService.ServerSpeedsUpdated += VPNService_ServerSpeedsUpdated;

            UpdateUI();
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            // Initialize the map
            InitializeMap();

            // Populate server list
            PopulateServerList();

            // Start periodic speed updates
            _speedUpdateTimer.Start();

            // Update user info
            UpdateUserInfo();
            UpdateStats();

            // Select best server by default
            SelectBestServer();
        }

        private void InitializeMap()
        {
            var servers = _vpnService.GetAvailableServers();

            foreach (var server in servers)
            {
                CreateServerMarker(server);
            }
        }

        private void CreateServerMarker(CoresVPNService.VPNServer server)
        {
            // Canvas dimensions
            double mapWidth = MapCanvas.ActualWidth;
            double mapHeight = MapCanvas.ActualHeight;

            if (mapWidth == 0 || mapHeight == 0)
            {
                // Use default dimensions if canvas not yet sized
                mapWidth = 800;
                mapHeight = 400;
            }

            // Simple equirectangular projection (plate carrée)
            double x = (server.Longitude + 180) * (mapWidth / 360);
            double y = (90 - server.Latitude) * (mapHeight / 180);

            // Ensure markers stay within bounds with some margin
            x = Math.Max(10, Math.Min(mapWidth - 10, x));
            y = Math.Max(10, Math.Min(mapHeight - 10, y));

            // Create marker
            var marker = new Ellipse
            {
                Width = server.IsPremium ? 14 : 10,
                Height = server.IsPremium ? 14 : 10,
                Fill = GetServerColor(server),
                Stroke = Brushes.White,
                StrokeThickness = 2,
                Opacity = 0.9,
                Tag = server,
                Cursor = Cursors.Hand,
                ToolTip = $"{server.Flag} {server.City}, {server.Name}\nPing: {server.Ping}ms | Load: {server.Load}%\nRegion: {server.Region}"
            };

            // Add glow effect for premium servers
            if (server.IsPremium)
            {
                marker.Effect = new System.Windows.Media.Effects.DropShadowEffect
                {
                    Color = Colors.Cyan,
                    BlurRadius = 8,
                    ShadowDepth = 0,
                    Opacity = 0.7
                };
            }

            // Position marker
            Canvas.SetLeft(marker, x - marker.Width / 2);
            Canvas.SetTop(marker, y - marker.Height / 2);

            // Add click handler
            marker.MouseLeftButtonDown += ServerMarker_Click;

            // Add to canvas
            MapCanvas.Children.Add(marker);
            _serverMarkers[server.Id] = marker;
        }

        private Brush GetServerColor(CoresVPNService.VPNServer server)
        {
            if (_vpnService.IsConnected && _vpnService.CurrentServer?.Id == server.Id)
                return Brushes.LimeGreen; // Connected server

            if (_selectedServer?.Id == server.Id)
                return Brushes.Yellow; // Selected server

            if (server.Load < 30) return Brushes.Green;       // Low load
            if (server.Load < 60) return Brushes.Orange;      // Medium load
            return Brushes.Red;                               // High load
        }

        private void ServerMarker_Click(object sender, MouseButtonEventArgs e)
        {
            if (sender is Ellipse marker && marker.Tag is CoresVPNService.VPNServer server)
            {
                SelectServer(server);
            }
        }

        private void MapCanvas_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            // Deselect current server when clicking on empty map area
            if (_selectedServer != null)
            {
                DeselectCurrentServer();
            }
        }

        private void PopulateServerList(string selectedRegion = null)
        {
            ServerListPanel.Children.Clear();

            var servers = _vpnService.GetAvailableServers();

            // Filter by selected region if specified
            if (!string.IsNullOrEmpty(selectedRegion) && selectedRegion != "ALL REGIONS")
            {
                // Map UI region names to actual region names
                var regionMap = new Dictionary<string, string>
                {
                    ["NORTH AMERICA"] = "North America",
                    ["SOUTH AMERICA"] = "South America",
                    ["EUROPE"] = "Europe",
                    ["ASIA"] = "Asia",
                    ["AFRICA"] = "Africa",
                    ["OCEANIA"] = "Oceania"
                };

                if (regionMap.TryGetValue(selectedRegion, out var actualRegion))
                {
                    servers = servers.Where(s => s.Region.Contains(actualRegion, StringComparison.OrdinalIgnoreCase)).ToList();
                }
            }

            var orderedServers = servers
                .OrderBy(s => s.Region)
                .ThenBy(s => s.Country)
                .ThenBy(s => s.City);

            string currentRegion = null;

            foreach (var server in orderedServers)
            {
                // Add region header if changed
                if (currentRegion != server.Region)
                {
                    currentRegion = server.Region;
                    AddRegionHeader(currentRegion);
                }

                AddServerListItem(server);
            }
        }

        private void AddRegionHeader(string region)
        {
            var header = new Border
            {
                Background = new SolidColorBrush(Color.FromRgb(45, 27, 78)),
                CornerRadius = new CornerRadius(5),
                Margin = new Thickness(0, 5, 0, 5),
                Padding = new Thickness(10, 5, 10, 5)
            };

            var headerText = new TextBlock
            {
                Text = $"🌍 {region.ToUpper()}",
                Foreground = Brushes.Cyan,
                FontSize = 12,
                FontWeight = FontWeights.Bold,
                HorizontalAlignment = HorizontalAlignment.Center
            };

            header.Child = headerText;
            ServerListPanel.Children.Add(header);
        }

        private void AddServerListItem(CoresVPNService.VPNServer server)
        {
            var item = new Border
            {
                Background = new SolidColorBrush(Color.FromRgb(26, 26, 26)),
                BorderBrush = new SolidColorBrush(Color.FromRgb(255, 74, 124)),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Margin = new Thickness(0, 2, 0, 2),
                Padding = new Thickness(10),
                Cursor = Cursors.Hand,
                Tag = server
            };

            item.MouseLeftButtonDown += ServerListItem_Click;
            item.MouseEnter += (s, e) => item.Background = new SolidColorBrush(Color.FromRgb(45, 27, 78));
            item.MouseLeave += (s, e) => item.Background = new SolidColorBrush(Color.FromRgb(26, 26, 26));

            var grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            // Flag and location
            var flagText = new TextBlock
            {
                Text = server.Flag,
                FontSize = 16,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 10, 0)
            };

            // Server info
            var infoStack = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            var nameText = new TextBlock
            {
                Text = $"{server.City}, {server.Name}",
                Foreground = Brushes.White,
                FontSize = 12,
                FontWeight = FontWeights.Bold
            };
            var statsText = new TextBlock
            {
                Text = $"Ping: {server.Ping}ms | Load: {server.Load}% | {server.Status}",
                Foreground = Brushes.Gray,
                FontSize = 10
            };
            infoStack.Children.Add(nameText);
            infoStack.Children.Add(statsText);

            // Premium indicator
            var premiumIndicator = new Border
            {
                Width = 8,
                Height = 8,
                Background = server.IsPremium ? Brushes.Gold : Brushes.Transparent,
                CornerRadius = new CornerRadius(4),
                VerticalAlignment = VerticalAlignment.Center
            };

            Grid.SetColumn(flagText, 0);
            Grid.SetColumn(infoStack, 1);
            Grid.SetColumn(premiumIndicator, 2);

            grid.Children.Add(flagText);
            grid.Children.Add(infoStack);
            grid.Children.Add(premiumIndicator);

            item.Child = grid;
            ServerListPanel.Children.Add(item);
            _serverListItems[server.Id] = item;
        }

        private void ServerListItem_Click(object sender, MouseButtonEventArgs e)
        {
            if (sender is Border item && item.Tag is CoresVPNService.VPNServer server)
            {
                SelectServer(server);
            }
        }

        private void SelectServer(CoresVPNService.VPNServer server)
        {
            DeselectCurrentServer();

            _selectedServer = server;
            UpdateServerMarkers();
            UpdateServerListItems();

            // Scroll to selected server in list
            if (_serverListItems.TryGetValue(server.Id, out var listItem))
            {
                listItem.BringIntoView();
            }
        }

        private void DeselectCurrentServer()
        {
            _selectedServer = null;
            UpdateServerMarkers();
            UpdateServerListItems();
        }

        private void SelectBestServer()
        {
            var bestServer = _vpnService.GetAvailableServers()
                .OrderBy(s => s.Ping)
                .ThenBy(s => s.Load)
                .FirstOrDefault();

            if (bestServer != null)
            {
                SelectServer(bestServer);
            }
        }

        private async void ConnectDisconnectButton_Click(object sender, RoutedEventArgs e)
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
                    if (_selectedServer == null)
                    {
                        MessageBox.Show("Please select a server first.", "No Server Selected",
                                      MessageBoxButton.OK, MessageBoxImage.Information);
                        return;
                    }

                    ConnectDisconnectButton.Content = "🔄 CONNECTING...";
                    ConnectDisconnectButton.IsEnabled = false;

                    var connected = await _vpnService.ConnectAsync(_selectedServer);

                    if (connected)
                    {
                        _connectionStartTime = DateTime.Now;
                        _statsTimer.Start();
                    }
                    else
                    {
                        MessageBox.Show("Failed to connect to VPN. Please try again.", "Connection Failed",
                                      MessageBoxButton.OK, MessageBoxImage.Error);
                    }

                    ConnectDisconnectButton.IsEnabled = true;
                }

                UpdateUI();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"VPN connection error: {ex.Message}",
                              "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                ConnectDisconnectButton.IsEnabled = true;
                UpdateUI();
            }
        }

        private void RegionSelector_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (RegionSelector.SelectedItem is ComboBoxItem selectedItem)
            {
                var selectedText = selectedItem.Content.ToString();
                var region = selectedText.Replace("🌍 ", "").Replace("🌎 ", "").Replace("🇪🇺 ", "").Replace("🌏 ", "").Replace("🇦🇺 ", "");
                PopulateServerList(region);
            }
        }

        private async void BestServerButton_Click(object sender, RoutedEventArgs e)
        {
            SelectBestServer();

            if (!_vpnService.IsConnected && _selectedServer != null)
            {
                await _vpnService.ConnectAsync(_selectedServer);
                UpdateUI();
            }
        }

        private void VPNService_ConnectionChanged(object sender, CoresVPNService.VPNConnectionEventArgs e)
        {
            Dispatcher.Invoke(() =>
            {
                UpdateUI();
                UpdateServerMarkers();
            });
        }

        private void VPNService_ServerSpeedsUpdated(object sender, EventArgs e)
        {
            Dispatcher.Invoke(() =>
            {
                UpdateServerMarkers();
                UpdateServerListItems();
            });
        }

        private void UpdateUI()
        {
            if (_vpnService.IsConnected)
            {
                ConnectDisconnectButton.Content = "🔌 DISCONNECT";
                ConnectDisconnectButton.Background = Brushes.DarkRed;
                ConnectionStatusText.Text = "🛡️ CONNECTED";
                ConnectionStatusText.Foreground = Brushes.LimeGreen;

                if (_vpnService.CurrentServer != null)
                {
                    ServerInfoText.Text = $"{_vpnService.CurrentServer.Flag} {_vpnService.CurrentServer.City}";
                }
            }
            else if (_vpnService.IsConnecting)
            {
                ConnectDisconnectButton.Content = "🔄 CONNECTING...";
                ConnectDisconnectButton.IsEnabled = false;
                ConnectionStatusText.Text = "🔄 CONNECTING";
                ConnectionStatusText.Foreground = Brushes.Orange;
            }
            else
            {
                ConnectDisconnectButton.Content = "🔗 CONNECT";
                ConnectDisconnectButton.Background = new SolidColorBrush(Color.FromRgb(0, 170, 0));
                ConnectDisconnectButton.IsEnabled = true;
                ConnectionStatusText.Text = "🛡️ DISCONNECTED";
                ConnectionStatusText.Foreground = new SolidColorBrush(Color.FromRgb(255, 68, 68));
                ServerInfoText.Text = "No Server";
            }
        }

        private void UpdateServerMarkers()
        {
            foreach (var marker in _serverMarkers.Values)
            {
                if (marker.Tag is CoresVPNService.VPNServer server)
                {
                    marker.Fill = GetServerColor(server);
                }
            }
        }

        private void UpdateServerListItems()
        {
            foreach (var item in _serverListItems.Values)
            {
                if (item.Tag is CoresVPNService.VPNServer server)
                {
                    var isSelected = _selectedServer?.Id == server.Id;
                    var isConnected = _vpnService.IsConnected && _vpnService.CurrentServer?.Id == server.Id;

                    if (isConnected)
                    {
                        item.BorderBrush = Brushes.LimeGreen;
                        item.Background = new SolidColorBrush(Color.FromRgb(0, 40, 0));
                    }
                    else if (isSelected)
                    {
                        item.BorderBrush = Brushes.Yellow;
                        item.Background = new SolidColorBrush(Color.FromRgb(40, 40, 0));
                    }
                    else
                    {
                        item.BorderBrush = new SolidColorBrush(Color.FromRgb(255, 74, 124));
                        item.Background = new SolidColorBrush(Color.FromRgb(26, 26, 26));
                    }
                }
            }
        }

        private void UpdateUserInfo()
        {
            if (_vpnService.CurrentUser != null)
            {
                var user = _vpnService.CurrentUser;
                UserInfoText.Text = $"👤 {user.Username}";
                AccountTypeText.Text = user.AccountType;
            }
        }

        private async void UpdateStats()
        {
            try
            {
                var ip = await _vpnService.GetCurrentIPAsync();
                CurrentIPText.Text = $"IP: {ip}";
            }
            catch
            {
                CurrentIPText.Text = "IP: Unknown";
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

        private void SpeedUpdateTimer_Tick(object sender, EventArgs e)
        {
            UpdateStats();
        }

        private void SettingsButton_Click(object sender, RoutedEventArgs e)
        {
            MessageBox.Show("VPN Settings will be available in a future update.",
                          "Settings", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void LogoutButton_Click(object sender, RoutedEventArgs e)
        {
            if (MessageBox.Show("Are you sure you want to logout?",
                              "Logout", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
            {
                _vpnService.Logout();
                var authWindow = new CoresVPNWindow(_vpnService);
                authWindow.Show();
                Close();
            }
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        protected override void OnClosed(EventArgs e)
        {
            base.OnClosed(e);

            _statsTimer.Stop();
            _speedUpdateTimer.Stop();
            _vpnService.ConnectionChanged -= VPNService_ConnectionChanged;
            _vpnService.ServerSpeedsUpdated -= VPNService_ServerSpeedsUpdated;
        }
    }
}

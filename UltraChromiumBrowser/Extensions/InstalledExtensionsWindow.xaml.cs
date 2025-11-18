using System;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace UltraChromiumBrowser.Extensions
{
    public partial class InstalledExtensionsWindow : Window
    {
        private readonly ExtensionManager _extensionManager;

        public InstalledExtensionsWindow(ExtensionManager extensionManager)
        {
            InitializeComponent();

            _extensionManager = extensionManager ?? throw new ArgumentNullException(nameof(extensionManager));

            // Subscribe to extension events
            _extensionManager.ExtensionInstalled += OnExtensionInstalled;
            _extensionManager.ExtensionUninstalled += OnExtensionUninstalled;

            LoadExtensions();
        }

        private void LoadExtensions()
        {
            ExtensionsStackPanel.Children.Clear();

            var extensions = _extensionManager.InstalledExtensions.Values.ToList();

            if (extensions.Count == 0)
            {
                EmptyStateBorder.Visibility = Visibility.Visible;
                ExtensionsScrollViewer.Visibility = Visibility.Collapsed;
            }
            else
            {
                EmptyStateBorder.Visibility = Visibility.Collapsed;
                ExtensionsScrollViewer.Visibility = Visibility.Visible;

                foreach (var extension in extensions)
                {
                    var extensionItem = CreateExtensionItem(extension);
                    ExtensionsStackPanel.Children.Add(extensionItem);
                }
            }

            ExtensionsCountText.Text = $"{extensions.Count} extensions installed";
        }

        private Border CreateExtensionItem(InstalledExtension extension)
        {
            var item = new Border
            {
                Margin = new Thickness(0, 0, 0, 10),
                CornerRadius = new CornerRadius(8),
                Background = (System.Windows.Media.Brush)FindResource("UltraSurfaceBrush"),
                BorderBrush = (System.Windows.Media.Brush)FindResource("UltraPrimaryBrush"),
                BorderThickness = new Thickness(1)
            };

            item.Effect = new System.Windows.Media.Effects.DropShadowEffect
            {
                Color = System.Windows.Media.Color.FromRgb(0, 212, 255),
                BlurRadius = 8,
                ShadowDepth = 1,
                Opacity = 0.2
            };

            var grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(60) }); // Icon
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) }); // Content
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(120) }); // Actions

            // Icon
            var iconBorder = new Border
            {
                Width = 40,
                Height = 40,
                CornerRadius = new CornerRadius(20),
                Background = extension.IsEnabled ?
                    (System.Windows.Media.Brush)FindResource("UltraAccentBrush") :
                    (System.Windows.Media.Brush)FindResource("UltraTextSecondaryBrush"),
                Margin = new Thickness(10)
            };

            var iconText = new TextBlock
            {
                Text = extension.IsEnabled ? "✓" : "✗",
                FontSize = 20,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Foreground = System.Windows.Media.Brushes.White
            };
            iconBorder.Child = iconText;
            Grid.SetColumn(iconBorder, 0);
            grid.Children.Add(iconBorder);

            // Content
            var contentStack = new StackPanel
            {
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(10, 0, 0, 0)
            };

            var nameText = new TextBlock
            {
                Text = extension.Manifest.Name,
                FontSize = 16,
                FontWeight = FontWeights.Bold,
                Foreground = (System.Windows.Media.Brush)FindResource("UltraTextBrush")
            };

            var descriptionText = new TextBlock
            {
                Text = extension.Manifest.Description,
                FontSize = 12,
                Foreground = (System.Windows.Media.Brush)FindResource("UltraTextSecondaryBrush"),
                TextWrapping = TextWrapping.Wrap,
                MaxWidth = 400
            };

            var versionText = new TextBlock
            {
                Text = $"Version {extension.Manifest.Version} by {extension.Manifest.Author}",
                FontSize = 10,
                Foreground = (System.Windows.Media.Brush)FindResource("UltraAccentBrush")
            };

            contentStack.Children.Add(nameText);
            contentStack.Children.Add(descriptionText);
            contentStack.Children.Add(versionText);
            Grid.SetColumn(contentStack, 1);
            grid.Children.Add(contentStack);

            // Actions
            var actionsStack = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Right,
                Margin = new Thickness(0, 0, 10, 0)
            };

            // Enable/Disable button
            var toggleButton = new Button
            {
                Content = extension.IsEnabled ? "Disable" : "Enable",
                Width = 70,
                Height = 30,
                FontSize = 11,
                Tag = extension,
                Margin = new Thickness(0, 0, 5, 0)
            };
            toggleButton.Click += ToggleButton_Click;
            toggleButton.Style = (Style)FindResource("UltraButtonStyle");
            actionsStack.Children.Add(toggleButton);

            // Uninstall button
            var uninstallButton = new Button
            {
                Content = "Uninstall",
                Width = 75,
                Height = 30,
                FontSize = 11,
                Tag = extension,
                Background = System.Windows.Media.Brushes.DarkRed,
                Foreground = System.Windows.Media.Brushes.White
            };
            uninstallButton.Click += UninstallButton_Click;
            uninstallButton.Style = (Style)FindResource("UltraButtonStyle");
            actionsStack.Children.Add(uninstallButton);

            Grid.SetColumn(actionsStack, 2);
            grid.Children.Add(actionsStack);

            item.Child = grid;

            // Hover effect
            item.MouseEnter += (s, e) =>
            {
                item.BorderBrush = (System.Windows.Media.Brush)FindResource("UltraAccentBrush");
                item.Effect = new System.Windows.Media.Effects.DropShadowEffect
                {
                    Color = System.Windows.Media.Color.FromRgb(157, 78, 221),
                    BlurRadius = 12,
                    ShadowDepth = 1,
                    Opacity = 0.4
                };
            };

            item.MouseLeave += (s, e) =>
            {
                item.BorderBrush = (System.Windows.Media.Brush)FindResource("UltraPrimaryBrush");
                item.Effect = new System.Windows.Media.Effects.DropShadowEffect
                {
                    Color = System.Windows.Media.Color.FromRgb(0, 212, 255),
                    BlurRadius = 8,
                    ShadowDepth = 1,
                    Opacity = 0.2
                };
            };

            return item;
        }

        private async void ToggleButton_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button button && button.Tag is InstalledExtension extension)
            {
                try
                {
                    button.IsEnabled = false;
                    button.Content = "Working...";

                    if (extension.IsEnabled)
                    {
                        await _extensionManager.DisableExtensionAsync(extension.Manifest.Id);
                        button.Content = "Enable";
                        StatusText.Text = $"Disabled {extension.Manifest.Name}";
                    }
                    else
                    {
                        await _extensionManager.EnableExtensionAsync(extension.Manifest.Id);
                        button.Content = "Disable";
                        StatusText.Text = $"Enabled {extension.Manifest.Name}";
                    }

                    button.IsEnabled = true;

                    // Update icon
                    var parent = VisualTreeHelper.GetParent(button) as StackPanel;
                    if (parent != null)
                    {
                        var grid = VisualTreeHelper.GetParent(parent) as Grid;
                        if (grid != null)
                        {
                            var iconBorder = grid.Children[0] as Border;
                            if (iconBorder != null && iconBorder.Child is TextBlock iconText)
                            {
                                iconText.Text = extension.IsEnabled ? "✓" : "✗";
                                iconBorder.Background = extension.IsEnabled ?
                                    (System.Windows.Media.Brush)FindResource("UltraAccentBrush") :
                                    (System.Windows.Media.Brush)FindResource("UltraTextSecondaryBrush");
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    button.IsEnabled = true;
                    button.Content = extension.IsEnabled ? "Disable" : "Enable";
                    MessageBox.Show($"Failed to toggle extension: {ex.Message}",
                                   "Extension Error", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private async void UninstallButton_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button button && button.Tag is InstalledExtension extension)
            {
                var result = MessageBox.Show(
                    $"Are you sure you want to uninstall '{extension.Manifest.Name}'?\n\nThis action cannot be undone.",
                    "Confirm Uninstallation",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Question);

                if (result == MessageBoxResult.Yes)
                {
                    try
                    {
                        button.IsEnabled = false;
                        button.Content = "Uninstalling...";

                        var uninstallResult = await _extensionManager.UninstallExtensionAsync(extension.Manifest.Id);

                        if (uninstallResult.Success)
                        {
                            StatusText.Text = $"Successfully uninstalled {extension.Manifest.Name}";
                            LoadExtensions(); // Refresh the list
                        }
                        else
                        {
                            button.IsEnabled = true;
                            button.Content = "Uninstall";
                            MessageBox.Show($"Uninstallation failed: {uninstallResult.Message}",
                                           "Uninstallation Error", MessageBoxButton.OK, MessageBoxImage.Error);
                        }
                    }
                    catch (Exception ex)
                    {
                        button.IsEnabled = true;
                        button.Content = "Uninstall";
                        MessageBox.Show($"Uninstallation failed: {ex.Message}",
                                       "Uninstallation Error", MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                }
            }
        }

        private void OnExtensionInstalled(object sender, InstalledExtension extension)
        {
            Dispatcher.Invoke(() => LoadExtensions());
        }

        private void OnExtensionUninstalled(object sender, InstalledExtension extension)
        {
            Dispatcher.Invoke(() => LoadExtensions());
        }

        private void MarketplaceButton_Click(object sender, RoutedEventArgs e)
        {
            var marketplaceWindow = new ExtensionMarketplaceWindow(_extensionManager);
            marketplaceWindow.Owner = this;
            marketplaceWindow.ShowDialog();
        }

        private void BrowseButton_Click(object sender, RoutedEventArgs e)
        {
            var marketplaceWindow = new ExtensionMarketplaceWindow(_extensionManager);
            marketplaceWindow.Owner = this;
            marketplaceWindow.ShowDialog();
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        protected override void OnClosed(EventArgs e)
        {
            base.OnClosed(e);

            // Unsubscribe from events
            _extensionManager.ExtensionInstalled -= OnExtensionInstalled;
            _extensionManager.ExtensionUninstalled -= OnExtensionUninstalled;
        }
    }
}

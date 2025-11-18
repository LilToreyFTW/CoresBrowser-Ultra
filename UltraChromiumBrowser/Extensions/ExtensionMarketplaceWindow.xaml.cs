using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;

namespace UltraChromiumBrowser.Extensions
{
    public partial class ExtensionMarketplaceWindow : Window
    {
        private readonly ExtensionManager _extensionManager;
        private List<MarketplaceExtension> _allExtensions;
        private List<MarketplaceExtension> _filteredExtensions;

        public ExtensionMarketplaceWindow(ExtensionManager extensionManager)
        {
            InitializeComponent();

            _extensionManager = extensionManager ?? throw new ArgumentNullException(nameof(extensionManager));
            _allExtensions = new List<MarketplaceExtension>();
            _filteredExtensions = new List<MarketplaceExtension>();
        }

        private async void Window_Loaded(object sender, RoutedEventArgs e)
        {
            await LoadExtensionsAsync();
        }

        private async Task LoadExtensionsAsync()
        {
            try
            {
                LoadingOverlay.Visibility = Visibility.Visible;
                StatusText.Text = "Discovering amazing extensions...";

                _allExtensions = await _extensionManager.GetMarketplaceExtensionsAsync();
                _filteredExtensions = new List<MarketplaceExtension>(_allExtensions);

                await DisplayExtensionsAsync(_filteredExtensions);

                ExtensionsCountText.Text = $"{_allExtensions.Count} extensions available";
                LoadingOverlay.Visibility = Visibility.Collapsed;
                StatusText.Text = "Ready to explore extensions!";
            }
            catch (Exception ex)
            {
                LoadingOverlay.Visibility = Visibility.Collapsed;
                StatusText.Text = $"Failed to load extensions: {ex.Message}";
                MessageBox.Show($"Failed to load extensions: {ex.Message}",
                               "Extension Marketplace Error",
                               MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async Task DisplayExtensionsAsync(List<MarketplaceExtension> extensions)
        {
            ExtensionsWrapPanel.Children.Clear();

            foreach (var extension in extensions)
            {
                var extensionCard = await CreateExtensionCardAsync(extension);
                ExtensionsWrapPanel.Children.Add(extensionCard);
            }
        }

        private async Task<Border> CreateExtensionCardAsync(MarketplaceExtension extension)
        {
            var card = new Border
            {
                Width = 280,
                Height = 200,
                Margin = new Thickness(10),
                CornerRadius = new CornerRadius(10),
                Background = (System.Windows.Media.Brush)FindResource("UltraSurfaceBrush"),
                BorderBrush = (System.Windows.Media.Brush)FindResource("UltraPrimaryBrush"),
                BorderThickness = new Thickness(1)
            };

            card.Effect = new System.Windows.Media.Effects.DropShadowEffect
            {
                Color = System.Windows.Media.Color.FromRgb(0, 212, 255),
                BlurRadius = 10,
                ShadowDepth = 2,
                Opacity = 0.3
            };

            // Card content
            var grid = new Grid();
            grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(60) }); // Icon area
            grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) }); // Content
            grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(40) }); // Actions

            // Icon
            var iconBorder = new Border
            {
                Width = 48,
                Height = 48,
                CornerRadius = new CornerRadius(24),
                Background = (System.Windows.Media.Brush)FindResource("UltraPrimaryBrush"),
                Margin = new Thickness(15, 10, 0, 0),
                HorizontalAlignment = HorizontalAlignment.Left
            };

            var iconText = new TextBlock
            {
                Text = "⚙️",
                FontSize = 24,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            iconBorder.Child = iconText;
            Grid.SetRow(iconBorder, 0);
            grid.Children.Add(iconBorder);

            // Title and author
            var titleStack = new StackPanel
            {
                Margin = new Thickness(75, 10, 15, 0),
                VerticalAlignment = VerticalAlignment.Top
            };

            var titleText = new TextBlock
            {
                Text = extension.Name,
                FontSize = 16,
                FontWeight = FontWeights.Bold,
                Foreground = (System.Windows.Media.Brush)FindResource("UltraTextBrush")
            };

            var authorText = new TextBlock
            {
                Text = $"by {extension.Author}",
                FontSize = 12,
                Foreground = (System.Windows.Media.Brush)FindResource("UltraTextSecondaryBrush")
            };

            titleStack.Children.Add(titleText);
            titleStack.Children.Add(authorText);
            Grid.SetRow(titleStack, 0);
            grid.Children.Add(titleStack);

            // Description
            var descriptionText = new TextBlock
            {
                Text = extension.Description,
                FontSize = 12,
                Foreground = (System.Windows.Media.Brush)FindResource("UltraTextSecondaryBrush"),
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(15, 0, 15, 10),
                MaxHeight = 60
            };
            Grid.SetRow(descriptionText, 1);
            grid.Children.Add(descriptionText);

            // Stats and Install button
            var actionGrid = new Grid
            {
                Margin = new Thickness(15, 0, 15, 10)
            };
            actionGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            actionGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(100) });

            // Stats
            var statsStack = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                VerticalAlignment = VerticalAlignment.Center
            };

            var downloadsText = new TextBlock
            {
                Text = $"{FormatDownloads(extension.Downloads)} downloads",
                FontSize = 10,
                Foreground = (System.Windows.Media.Brush)FindResource("UltraAccentBrush")
            };

            var ratingText = new TextBlock
            {
                Text = $"⭐ {extension.Rating:F1}",
                FontSize = 10,
                Foreground = (System.Windows.Media.Brush)FindResource("UltraSecondaryBrush"),
                Margin = new Thickness(10, 0, 0, 0)
            };

            statsStack.Children.Add(downloadsText);
            statsStack.Children.Add(ratingText);
            Grid.SetColumn(statsStack, 0);
            actionGrid.Children.Add(statsStack);

            // Install button
            var installButton = new Button
            {
                Content = _extensionManager.InstalledExtensions.ContainsKey(extension.Id) ? "✓ Installed" : "Install",
                Width = 80,
                Height = 28,
                FontSize = 11,
                FontWeight = FontWeights.Bold,
                IsEnabled = !_extensionManager.InstalledExtensions.ContainsKey(extension.Id),
                Tag = extension
            };

            installButton.Click += InstallButton_Click;
            installButton.Style = (Style)FindResource("UltraButtonStyle");

            if (_extensionManager.InstalledExtensions.ContainsKey(extension.Id))
            {
                installButton.Background = (System.Windows.Media.Brush)FindResource("UltraAccentBrush");
            }

            Grid.SetColumn(installButton, 1);
            actionGrid.Children.Add(installButton);

            Grid.SetRow(actionGrid, 2);
            grid.Children.Add(actionGrid);

            card.Child = grid;

            // Hover effect
            card.MouseEnter += (s, e) =>
            {
                card.BorderBrush = (System.Windows.Media.Brush)FindResource("UltraAccentBrush");
                card.Effect = new System.Windows.Media.Effects.DropShadowEffect
                {
                    Color = System.Windows.Media.Color.FromRgb(157, 78, 221),
                    BlurRadius = 15,
                    ShadowDepth = 2,
                    Opacity = 0.5
                };
            };

            card.MouseLeave += (s, e) =>
            {
                card.BorderBrush = (System.Windows.Media.Brush)FindResource("UltraPrimaryBrush");
                card.Effect = new System.Windows.Media.Effects.DropShadowEffect
                {
                    Color = System.Windows.Media.Color.FromRgb(0, 212, 255),
                    BlurRadius = 10,
                    ShadowDepth = 2,
                    Opacity = 0.3
                };
            };

            return card;
        }

        private string FormatDownloads(int downloads)
        {
            if (downloads >= 1000000)
                return $"{downloads / 1000000.0:F1}M";
            if (downloads >= 1000)
                return $"{downloads / 1000.0:F1}K";
            return downloads.ToString();
        }

        private async void InstallButton_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button button && button.Tag is MarketplaceExtension extension)
            {
                try
                {
                    button.IsEnabled = false;
                    button.Content = "Installing...";

                    var result = await _extensionManager.InstallExtensionAsync(extension);

                    if (result.Success)
                    {
                        button.Content = "✓ Installed";
                        button.Background = (System.Windows.Media.Brush)FindResource("UltraAccentBrush");
                        StatusText.Text = $"Successfully installed {extension.Name}";
                    }
                    else
                    {
                        button.Content = "Install Failed";
                        button.IsEnabled = true;
                        MessageBox.Show($"Installation failed: {result.Message}",
                                       "Installation Error", MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                }
                catch (Exception ex)
                {
                    button.Content = "Install Failed";
                    button.IsEnabled = true;
                    MessageBox.Show($"Installation failed: {ex.Message}",
                                   "Installation Error", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void SearchTextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            FilterExtensions();
        }

        private void CategoryComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            FilterExtensions();
        }

        private void FilterExtensions()
        {
            var searchText = SearchTextBox.Text?.ToLower() ?? "";
            var selectedCategory = (CategoryComboBox.SelectedItem as ComboBoxItem)?.Content.ToString() ?? "All Categories";

            _filteredExtensions = _allExtensions.Where(ext =>
            {
                var matchesSearch = string.IsNullOrEmpty(searchText) ||
                                  ext.Name.ToLower().Contains(searchText) ||
                                  ext.Description.ToLower().Contains(searchText) ||
                                  ext.Author.ToLower().Contains(searchText) ||
                                  (ext.Tags != null && ext.Tags.Any(tag => tag.ToLower().Contains(searchText)));

                var matchesCategory = selectedCategory == "All Categories" ||
                                    (ext.Tags != null && ext.Tags.Any(tag =>
                                        tag.ToLower().Contains(selectedCategory.ToLower().Replace(" & ", " ").Replace("&", ""))));

                return matchesSearch && matchesCategory;
            }).ToList();

            DisplayExtensionsAsync(_filteredExtensions).Wait();
            ExtensionsCountText.Text = $"{_filteredExtensions.Count} extensions shown";
        }

        private void InstalledButton_Click(object sender, RoutedEventArgs e)
        {
            // Show installed extensions view
            var installedWindow = new InstalledExtensionsWindow(_extensionManager);
            installedWindow.Owner = this;
            installedWindow.ShowDialog();
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }

    // Helper converter for search placeholder
    public class StringToVisibilityConverter : System.Windows.Data.IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        {
            return string.IsNullOrEmpty(value as string) ? Visibility.Visible : Visibility.Collapsed;
        }

        public object ConvertBack(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}

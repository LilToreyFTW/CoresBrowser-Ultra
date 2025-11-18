using System;
using System.IO;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using UltraChromiumBrowser.Services;

namespace UltraChromiumBrowser.UI
{
    public partial class SettingsWindow : Window
    {
        private readonly SettingsService _settingsService;

        public SettingsWindow(SettingsService settingsService)
        {
            InitializeComponent();

            _settingsService = settingsService ?? throw new ArgumentNullException(nameof(settingsService));

            // Initialize the window
            Loaded += SettingsWindow_Loaded;
        }

        private async void SettingsWindow_Loaded(object sender, RoutedEventArgs e)
        {
            await LoadSettingsAsync();
        }

        private async Task LoadSettingsAsync()
        {
            try
            {
                StatusTextBlock.Text = "Loading settings...";

                if (!_settingsService.IsInitialized)
                {
                    await _settingsService.InitializeAsync();
                }

                var settings = _settingsService.Settings;

                // General settings
                HomepageTextBox.Text = settings.HomePage;
                SearchEngineComboBox.Text = GetSearchEngineDisplayText(settings.SearchEngine);
                MaxTabsTextBox.Text = settings.MaxTabs.ToString();
                AutoSaveTabsCheckBox.IsChecked = settings.AutoSaveTabs;

                // Privacy & Security
                EnableAISecurityCheckBox.IsChecked = settings.EnableAISecurity;
                BlockPopupsCheckBox.IsChecked = settings.BlockPopups;
                EnableCookiesCheckBox.IsChecked = settings.EnableCookies;

                // Performance
                EnableHardwareAccelerationCheckBox.IsChecked = settings.EnableHardwareAcceleration;
                EnableGPUAccelerationCheckBox.IsChecked = settings.EnableGPUAcceleration;
                DownloadPathTextBox.Text = settings.DownloadPath;

                // Appearance
                ThemeComboBox.Text = settings.Theme;
                ShowStatusBarCheckBox.IsChecked = settings.ShowStatusBar;

                // Extensions
                EnableExtensionsCheckBox.IsChecked = settings.EnableExtensions;

                // Advanced
                EnableJavaScriptCheckBox.IsChecked = settings.EnableJavaScript;

                StatusTextBlock.Text = "Settings loaded successfully";
            }
            catch (Exception ex)
            {
                StatusTextBlock.Text = $"Error loading settings: {ex.Message}";
                MessageBox.Show($"Failed to load settings: {ex.Message}",
                              "Settings Error",
                              MessageBoxButton.OK,
                              MessageBoxImage.Error);
            }
        }

        private async Task SaveSettingsAsync()
        {
            try
            {
                StatusTextBlock.Text = "Saving settings...";

                var settings = _settingsService.Settings;

                // General settings
                settings.HomePage = HomepageTextBox.Text;
                settings.SearchEngine = GetSearchEngineUrl(SearchEngineComboBox.Text);

                if (int.TryParse(MaxTabsTextBox.Text, out int maxTabs))
                {
                    settings.MaxTabs = maxTabs;
                }

                settings.AutoSaveTabs = AutoSaveTabsCheckBox.IsChecked ?? false;

                // Privacy & Security
                settings.EnableAISecurity = EnableAISecurityCheckBox.IsChecked ?? false;
                settings.BlockPopups = BlockPopupsCheckBox.IsChecked ?? false;
                settings.EnableCookies = EnableCookiesCheckBox.IsChecked ?? false;

                // Performance
                settings.EnableHardwareAcceleration = EnableHardwareAccelerationCheckBox.IsChecked ?? false;
                settings.EnableGPUAcceleration = EnableGPUAccelerationCheckBox.IsChecked ?? false;
                settings.DownloadPath = DownloadPathTextBox.Text;

                // Appearance
                settings.Theme = ThemeComboBox.Text;
                settings.ShowStatusBar = ShowStatusBarCheckBox.IsChecked ?? false;

                // Extensions
                settings.EnableExtensions = EnableExtensionsCheckBox.IsChecked ?? false;

                // Advanced
                settings.EnableJavaScript = EnableJavaScriptCheckBox.IsChecked ?? false;

                await _settingsService.ShutdownAsync();
                StatusTextBlock.Text = "Settings saved successfully";
            }
            catch (Exception ex)
            {
                StatusTextBlock.Text = $"Error saving settings: {ex.Message}";
                MessageBox.Show($"Failed to save settings: {ex.Message}",
                              "Save Error",
                              MessageBoxButton.OK,
                              MessageBoxImage.Error);
            }
        }

        private async Task ResetToDefaultsAsync()
        {
            try
            {
                StatusTextBlock.Text = "Resetting to defaults...";

                // Reset all controls to default values
                HomepageTextBox.Text = "https://www.google.com";
                SearchEngineComboBox.SelectedIndex = 0;
                MaxTabsTextBox.Text = "50";
                AutoSaveTabsCheckBox.IsChecked = true;

                EnableAISecurityCheckBox.IsChecked = true;
                BlockPopupsCheckBox.IsChecked = true;
                EnableCookiesCheckBox.IsChecked = true;

                EnableHardwareAccelerationCheckBox.IsChecked = true;
                EnableGPUAccelerationCheckBox.IsChecked = true;
                DownloadPathTextBox.Text = "";

                ThemeComboBox.SelectedIndex = 0;
                ShowStatusBarCheckBox.IsChecked = true;

                EnableExtensionsCheckBox.IsChecked = true;
                EnableJavaScriptCheckBox.IsChecked = true;

                StatusTextBlock.Text = "Reset to defaults complete";
            }
            catch (Exception ex)
            {
                StatusTextBlock.Text = $"Error resetting settings: {ex.Message}";
            }
        }

        private string GetSearchEngineDisplayText(string url)
        {
            if (url.Contains("google.com")) return "Google (https://www.google.com/search?q=)";
            if (url.Contains("duckduckgo.com")) return "DuckDuckGo (https://duckduckgo.com/?q=)";
            if (url.Contains("bing.com")) return "Bing (https://www.bing.com/search?q=)";
            if (url.Contains("yahoo.com")) return "Yahoo (https://search.yahoo.com/search?p=)";
            return url;
        }

        private string GetSearchEngineUrl(string displayText)
        {
            if (displayText.Contains("Google")) return "https://www.google.com/search?q=";
            if (displayText.Contains("DuckDuckGo")) return "https://duckduckgo.com/?q=";
            if (displayText.Contains("Bing")) return "https://www.bing.com/search?q=";
            if (displayText.Contains("Yahoo")) return "https://search.yahoo.com/search?p=";
            return "https://www.google.com/search?q=";
        }

        private void BrowseDownloadPathButton_Click(object sender, RoutedEventArgs e)
        {
            // TODO: Implement folder browser dialog
            // For now, users can manually enter the download path
            MessageBox.Show("Please manually enter the download directory path.", "Browse Folder", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private async void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            await SaveSettingsAsync();
            Close();
        }

        private async void ResetButton_Click(object sender, RoutedEventArgs e)
        {
            var result = MessageBox.Show(
                "Are you sure you want to reset all settings to their default values?",
                "Reset Settings",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (result == MessageBoxResult.Yes)
            {
                await ResetToDefaultsAsync();
            }
        }

        private void ManageExtensionsButton_Click(object sender, RoutedEventArgs e)
        {
            // TODO: Open extensions manager window when implemented
            MessageBox.Show("Extensions manager coming soon!", "ULTRA Extensions", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}

using System.Windows;

namespace CoresBrowser.Settings
{
    /// <summary>
    /// Interaction logic for SettingsWindow.xaml
    /// </summary>
    public partial class SettingsWindow : Window
    {
        public SettingsWindow()
        {
            InitializeComponent();
            LoadSettings();
        }

        private void LoadSettings()
        {
            HomePageTextBox.Text = SettingsManager.GetSetting("HomePage", "https://www.google.com");
            SearchEngineTextBox.Text = SettingsManager.GetSetting("SearchEngine", "https://www.google.com/search?q=");
            EnableJavaScriptCheckBox.IsChecked = SettingsManager.GetSetting("EnableJavaScript", true);
            EnableCookiesCheckBox.IsChecked = SettingsManager.GetSetting("EnableCookies", true);
            BlockPopupsCheckBox.IsChecked = SettingsManager.GetSetting("BlockPopups", true);
            ProxyHostTextBox.Text = SettingsManager.GetSetting("ProxyHost", "");
            ProxyPortTextBox.Text = SettingsManager.GetSetting("ProxyPort", "");
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            SettingsManager.SetSetting("HomePage", HomePageTextBox.Text);
            SettingsManager.SetSetting("SearchEngine", SearchEngineTextBox.Text);
            SettingsManager.SetSetting("EnableJavaScript", EnableJavaScriptCheckBox.IsChecked ?? true);
            SettingsManager.SetSetting("EnableCookies", EnableCookiesCheckBox.IsChecked ?? true);
            SettingsManager.SetSetting("BlockPopups", BlockPopupsCheckBox.IsChecked ?? true);
            SettingsManager.SetSetting("ProxyHost", ProxyHostTextBox.Text);
            SettingsManager.SetSetting("ProxyPort", ProxyPortTextBox.Text);
            
            SettingsManager.SaveAll();
            MessageBox.Show("Settings saved successfully!", "Settings", 
                MessageBoxButton.OK, MessageBoxImage.Information);
            Close();
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}


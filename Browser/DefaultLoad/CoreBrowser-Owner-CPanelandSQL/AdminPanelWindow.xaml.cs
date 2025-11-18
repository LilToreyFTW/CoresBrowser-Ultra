using System;
using System.Linq;
using System.Windows;
using CoresBrowser.DefaultLoad.Highend_security_monitoring_owners_only;

namespace CoresBrowser.DefaultLoad.CoreBrowser_Owner_CPanelandSQL
{
    /// <summary>
    /// Interaction logic for AdminPanelWindow.xaml
    /// </summary>
    public partial class AdminPanelWindow : Window
    {
        public AdminPanelWindow()
        {
            InitializeComponent();
            LoadSecurityData();
            LoadDatabaseData();
        }

        private void LoadSecurityData()
        {
            var status = SecurityMonitor.GetSecurityStatus();
            BlockedDomainsGrid.ItemsSource = status.BlockedUrls;
        }

        private void LoadDatabaseData()
        {
            // ADDED: Load database data
            // This would connect to SQLite database and display data
        }

        private void AddDomain_Click(object sender, RoutedEventArgs e)
        {
            var domain = NewDomainTextBox.Text.Trim();
            if (!string.IsNullOrWhiteSpace(domain))
            {
                SecurityMonitor.AddBlockedDomain(domain);
                NewDomainTextBox.Clear();
                LoadSecurityData();
            }
        }

        private void RemoveDomain_Click(object sender, RoutedEventArgs e)
        {
            if (BlockedDomainsGrid.SelectedItem is string domain)
            {
                // ADDED: Remove domain functionality
                MessageBox.Show($"Remove domain: {domain}", "Remove Domain", 
                    MessageBoxButton.OK, MessageBoxImage.Information);
                LoadSecurityData();
            }
        }
    }
}


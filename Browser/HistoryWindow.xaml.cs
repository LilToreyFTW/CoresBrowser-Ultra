using System.Collections.Generic;
using System.Windows;

namespace CoresBrowser
{
    /// <summary>
    /// Interaction logic for HistoryWindow.xaml
    /// </summary>
    public partial class HistoryWindow : Window
    {
        private List<HistoryItem> _history;

        public HistoryWindow(List<HistoryItem> history)
        {
            InitializeComponent();
            _history = history;
            HistoryGrid.ItemsSource = _history;
        }

        private void ClearHistory_Click(object sender, RoutedEventArgs e)
        {
            var result = MessageBox.Show("Are you sure you want to clear all history?", 
                "Clear History", MessageBoxButton.YesNo, MessageBoxImage.Question);
            
            if (result == MessageBoxResult.Yes)
            {
                _history.Clear();
                HistoryGrid.ItemsSource = null;
                HistoryGrid.ItemsSource = _history;
            }
        }

        private void Close_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}


using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using UltraChromiumBrowser.Services;

namespace UltraChromiumBrowser.UI
{
    public partial class HistoryWindow : Window
    {
        private readonly HistoryService _historyService;
        private ObservableCollection<HistoryEntry> _displayedHistory;

        public event EventHandler<string> HistoryEntrySelected;

        public HistoryWindow(HistoryService historyService)
        {
            InitializeComponent();

            _historyService = historyService ?? throw new ArgumentNullException(nameof(historyService));
            _displayedHistory = new ObservableCollection<HistoryEntry>();

            HistoryListBox.ItemsSource = _displayedHistory;

            // Initialize the window
            Loaded += HistoryWindow_Loaded;
        }

        private async void HistoryWindow_Loaded(object sender, RoutedEventArgs e)
        {
            await LoadHistoryAsync();
        }

        private async Task LoadHistoryAsync()
        {
            try
            {
                StatusTextBlock.Text = "Loading history...";

                if (!_historyService.IsInitialized)
                {
                    await _historyService.InitializeAsync();
                }

                var history = await _historyService.SearchHistoryAsync("", 1000);
                _displayedHistory.Clear();

                foreach (var entry in history.OrderByDescending(h => h.Timestamp))
                {
                    _displayedHistory.Add(entry);
                }

                UpdateCountDisplay();
                StatusTextBlock.Text = "History loaded successfully";
            }
            catch (Exception ex)
            {
                StatusTextBlock.Text = $"Error loading history: {ex.Message}";
                MessageBox.Show($"Failed to load history: {ex.Message}",
                              "History Error",
                              MessageBoxButton.OK,
                              MessageBoxImage.Error);
            }
        }

        private async void SearchTextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            await PerformSearchAsync();
        }

        private async void SearchTextBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                await PerformSearchAsync();
                Keyboard.ClearFocus();
            }
        }

        private async Task PerformSearchAsync()
        {
            try
            {
                var query = SearchTextBox.Text.Trim();

                if (string.IsNullOrWhiteSpace(query))
                {
                    await LoadHistoryAsync();
                    return;
                }

                StatusTextBlock.Text = $"Searching for '{query}'...";

                var results = await _historyService.SearchHistoryAsync(query, 500);
                _displayedHistory.Clear();

                foreach (var entry in results.OrderByDescending(h => h.Timestamp))
                {
                    _displayedHistory.Add(entry);
                }

                UpdateCountDisplay();
                StatusTextBlock.Text = $"Found {results.Count} matching entries";
            }
            catch (Exception ex)
            {
                StatusTextBlock.Text = $"Search error: {ex.Message}";
            }
        }

        private async void RefreshButton_Click(object sender, RoutedEventArgs e)
        {
            await LoadHistoryAsync();
        }

        private async void ClearHistoryButton_Click(object sender, RoutedEventArgs e)
        {
            var result = MessageBox.Show(
                "Are you sure you want to clear all browsing history? This action cannot be undone.",
                "Clear History",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (result == MessageBoxResult.Yes)
            {
                try
                {
                    StatusTextBlock.Text = "Clearing history...";
                    await _historyService.ClearHistoryAsync();
                    _displayedHistory.Clear();
                    UpdateCountDisplay();
                    StatusTextBlock.Text = "History cleared successfully";
                }
                catch (Exception ex)
                {
                    StatusTextBlock.Text = $"Error clearing history: {ex.Message}";
                    MessageBox.Show($"Failed to clear history: {ex.Message}",
                                  "Clear History Error",
                                  MessageBoxButton.OK,
                                  MessageBoxImage.Error);
                }
            }
        }

        private async void DeleteHistoryEntryButton_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button button && button.Tag is string url)
            {
                try
                {
                    await _historyService.DeleteHistoryEntryAsync(url);
                    var entryToRemove = _displayedHistory.FirstOrDefault(h => h.Url == url);
                    if (entryToRemove != null)
                    {
                        _displayedHistory.Remove(entryToRemove);
                        UpdateCountDisplay();
                        StatusTextBlock.Text = "Entry deleted successfully";
                    }
                }
                catch (Exception ex)
                {
                    StatusTextBlock.Text = $"Error deleting entry: {ex.Message}";
                    MessageBox.Show($"Failed to delete history entry: {ex.Message}",
                                  "Delete Error",
                                  MessageBoxButton.OK,
                                  MessageBoxImage.Error);
                }
            }
        }

        private void HistoryListBox_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (HistoryListBox.SelectedItem is HistoryEntry selectedEntry)
            {
                HistoryEntrySelected?.Invoke(this, selectedEntry.Url);
                Close();
            }
        }

        private void UpdateCountDisplay()
        {
            CountTextBlock.Text = $"{_displayedHistory.Count} entr{(_displayedHistory.Count == 1 ? "y" : "ies")}";
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        // Custom converter for visibility based on visit count
        public class IntToVisibilityConverter : System.Windows.Data.IValueConverter
        {
            public object Convert(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
            {
                return (int)value > 1 ? Visibility.Visible : Visibility.Collapsed;
            }

            public object ConvertBack(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
            {
                throw new NotImplementedException();
            }
        }
    }
}

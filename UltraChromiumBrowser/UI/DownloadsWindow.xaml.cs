using System;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using UltraChromiumBrowser.Services;

namespace UltraChromiumBrowser.UI
{
    public partial class DownloadsWindow : Window
    {
        private readonly DownloadService _downloadService;
        private ObservableCollection<DownloadItem> _downloads;

        public DownloadsWindow(DownloadService downloadService)
        {
            InitializeComponent();

            _downloadService = downloadService ?? throw new ArgumentNullException(nameof(downloadService));
            _downloads = new ObservableCollection<DownloadItem>();

            DownloadsListBox.ItemsSource = _downloads;

            // Initialize the window
            Loaded += DownloadsWindow_Loaded;

            // Subscribe to download events
            _downloadService.DownloadCompleted += DownloadService_DownloadCompleted;
            _downloadService.DownloadProgressChanged += DownloadService_DownloadProgressChanged;
            _downloadService.DownloadFailed += DownloadService_DownloadFailed;
        }

        private async void DownloadsWindow_Loaded(object sender, RoutedEventArgs e)
        {
            await LoadDownloadsAsync();
        }

        private async Task LoadDownloadsAsync()
        {
            try
            {
                StatusTextBlock.Text = "Loading downloads...";

                _downloads.Clear();
                foreach (var download in _downloadService.ActiveDownloads)
                {
                    _downloads.Add(download);
                }

                UpdateCountDisplay();
                StatusTextBlock.Text = "Downloads loaded successfully";
            }
            catch (Exception ex)
            {
                StatusTextBlock.Text = $"Error loading downloads: {ex.Message}";
            }
        }

        private void DownloadService_DownloadProgressChanged(object sender, DownloadItem item)
        {
            Dispatcher.Invoke(() =>
            {
                // Force UI update for the specific item
                var existingItem = _downloads.FirstOrDefault(d => d.Url == item.Url && d.FileName == item.FileName);
                if (existingItem != null)
                {
                    var index = _downloads.IndexOf(existingItem);
                    _downloads[index] = item; // This will trigger UI update
                }
            });
        }

        private void DownloadService_DownloadCompleted(object sender, DownloadItem item)
        {
            Dispatcher.Invoke(() =>
            {
                StatusTextBlock.Text = $"Download completed: {item.FileName}";
                UpdateCountDisplay();
            });
        }

        private void DownloadService_DownloadFailed(object sender, DownloadItem item)
        {
            Dispatcher.Invoke(() =>
            {
                StatusTextBlock.Text = $"Download failed: {item.FileName}";
                UpdateCountDisplay();
            });
        }

        private void UpdateCountDisplay()
        {
            var activeCount = _downloads.Count(d => d.Status == DownloadStatus.Downloading);
            var totalCount = _downloads.Count;

            if (activeCount > 0)
            {
                CountTextBlock.Text = $"{activeCount} active, {totalCount} total";
            }
            else
            {
                CountTextBlock.Text = $"{totalCount} download{(totalCount == 1 ? "" : "s")}";
            }
        }

        private async void ClearCompletedButton_Click(object sender, RoutedEventArgs e)
        {
            var completedDownloads = _downloads.Where(d => d.Status == DownloadStatus.Completed).ToList();

            if (!completedDownloads.Any())
            {
                MessageBox.Show("No completed downloads to clear.", "Clear Downloads", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var result = MessageBox.Show(
                $"Are you sure you want to remove {completedDownloads.Count} completed download{(completedDownloads.Count == 1 ? "" : "s")} from the list?",
                "Clear Completed Downloads",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (result == MessageBoxResult.Yes)
            {
                foreach (var download in completedDownloads)
                {
                    _downloads.Remove(download);
                }

                UpdateCountDisplay();
                StatusTextBlock.Text = $"Cleared {completedDownloads.Count} completed downloads";
            }
        }

        private void OpenDownloadFolderButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var downloadPath = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                    "Downloads", "CoresBrowser-ULTRA");

                if (Directory.Exists(downloadPath))
                {
                    Process.Start(new ProcessStartInfo
                    {
                        FileName = downloadPath,
                        UseShellExecute = true
                    });
                }
                else
                {
                    MessageBox.Show("Download folder does not exist yet.", "Open Folder", MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Failed to open download folder: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async void RefreshButton_Click(object sender, RoutedEventArgs e)
        {
            await LoadDownloadsAsync();
        }

        private void OpenFileButton_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button button && button.Tag is string filePath)
            {
                try
                {
                    if (File.Exists(filePath))
                    {
                        Process.Start(new ProcessStartInfo
                        {
                            FileName = filePath,
                            UseShellExecute = true
                        });
                    }
                    else
                    {
                        MessageBox.Show("File no longer exists.", "File Not Found", MessageBoxButton.OK, MessageBoxImage.Warning);
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Failed to open file: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void CancelDownloadButton_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button button && button.Tag is DownloadItem downloadItem)
            {
                try
                {
                    _downloadService.CancelDownload(downloadItem);
                    StatusTextBlock.Text = $"Cancelled download: {downloadItem.FileName}";
                    UpdateCountDisplay();
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Failed to cancel download: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void RemoveDownloadButton_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button button && button.Tag is DownloadItem downloadItem)
            {
                _downloads.Remove(downloadItem);
                UpdateCountDisplay();
                StatusTextBlock.Text = $"Removed from list: {downloadItem.FileName}";
            }
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        // Custom converters for the UI
        public class PercentageConverter : IValueConverter
        {
            public object Convert(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
            {
                return (double)value * 100;
            }

            public object ConvertBack(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
            {
                throw new NotImplementedException();
            }
        }

        public class BytesToSizeConverter : IValueConverter
        {
            public object Convert(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
            {
                long bytes = (long)value;
                string[] sizes = { "B", "KB", "MB", "GB" };
                int order = 0;
                double size = bytes;

                while (size >= 1024 && order < sizes.Length - 1)
                {
                    order++;
                    size /= 1024;
                }

                return $"{size:F1} {sizes[order]}";
            }

            public object ConvertBack(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
            {
                throw new NotImplementedException();
            }
        }

        public class DownloadStatusToColorConverter : IValueConverter
        {
            public object Convert(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
            {
                var status = (DownloadStatus)value;
                return status switch
                {
                    DownloadStatus.Downloading => Colors.Blue,
                    DownloadStatus.Completed => Colors.Green,
                    DownloadStatus.Failed => Colors.Red,
                    DownloadStatus.Paused => Colors.Orange,
                    DownloadStatus.Cancelled => Colors.Gray,
                    _ => Colors.Gray
                };
            }

            public object ConvertBack(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
            {
                throw new NotImplementedException();
            }
        }

        public class DownloadStatusToIconConverter : IValueConverter
        {
            public object Convert(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
            {
                var status = (DownloadStatus)value;
                return status switch
                {
                    DownloadStatus.Downloading => "⬇️",
                    DownloadStatus.Completed => "✅",
                    DownloadStatus.Failed => "❌",
                    DownloadStatus.Paused => "⏸️",
                    DownloadStatus.Cancelled => "🚫",
                    _ => "❓"
                };
            }

            public object ConvertBack(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
            {
                throw new NotImplementedException();
            }
        }

        public class DownloadStatusToVisibilityConverter : IValueConverter
        {
            public object Convert(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
            {
                var status = (DownloadStatus)value;
                var parameterStr = parameter as string;

                return parameterStr switch
                {
                    "Completed" => status == DownloadStatus.Completed ? Visibility.Visible : Visibility.Collapsed,
                    "Active" => (status == DownloadStatus.Downloading || status == DownloadStatus.Paused) ? Visibility.Visible : Visibility.Collapsed,
                    _ => Visibility.Collapsed
                };
            }

            public object ConvertBack(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
            {
                throw new NotImplementedException();
            }
        }
    }
}

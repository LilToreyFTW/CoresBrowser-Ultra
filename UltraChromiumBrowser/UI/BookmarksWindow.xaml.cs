using System;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using UltraChromiumBrowser.Services;

namespace UltraChromiumBrowser.UI
{
    public partial class BookmarksWindow : Window
    {
        private readonly BookmarkService _bookmarkService;

        public event EventHandler<Bookmark> BookmarkSelected;

        public BookmarksWindow(BookmarkService bookmarkService)
        {
            InitializeComponent();
            _bookmarkService = bookmarkService ?? throw new ArgumentNullException(nameof(bookmarkService));

            Loaded += BookmarksWindow_Loaded;
            _bookmarkService.BookmarkAdded += BookmarkService_BookmarkAdded;
            _bookmarkService.BookmarkRemoved += BookmarkService_BookmarkRemoved;
        }

        private async void BookmarksWindow_Loaded(object sender, RoutedEventArgs e)
        {
            await LoadBookmarksAsync();
        }

        private async Task LoadBookmarksAsync()
        {
            BookmarksStackPanel.Children.Clear();

            var bookmarks = _bookmarkService.Bookmarks.OrderByDescending(b => b.IsDefault)
                                                      .ThenByDescending(b => b.CreatedAt);

            foreach (var bookmark in bookmarks)
            {
                var bookmarkItem = CreateBookmarkItem(bookmark);
                BookmarksStackPanel.Children.Add(bookmarkItem);
            }
        }

        private Border CreateBookmarkItem(Bookmark bookmark)
        {
            var border = new Border
            {
                Background = new SolidColorBrush(Color.FromRgb(26, 26, 46)),
                CornerRadius = new CornerRadius(8),
                BorderBrush = new SolidColorBrush(Color.FromRgb(0, 212, 255)),
                BorderThickness = new Thickness(1),
                Margin = new Thickness(0, 0, 0, 10),
                Padding = new Thickness(15),
                Cursor = Cursors.Hand
            };

            var grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var stackPanel = new StackPanel();

            var titleText = new TextBlock
            {
                Text = bookmark.Title,
                FontSize = 16,
                FontWeight = FontWeights.Bold,
                Foreground = new SolidColorBrush(Color.FromRgb(0, 212, 255)),
                TextWrapping = TextWrapping.Wrap
            };

            var urlText = new TextBlock
            {
                Text = bookmark.Url,
                FontSize = 12,
                Foreground = new SolidColorBrush(Color.FromRgb(170, 170, 170)),
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 5, 0, 0)
            };

            if (!string.IsNullOrWhiteSpace(bookmark.Description))
            {
                var descText = new TextBlock
                {
                    Text = bookmark.Description,
                    FontSize = 12,
                    Foreground = new SolidColorBrush(Color.FromRgb(140, 140, 140)),
                    TextWrapping = TextWrapping.Wrap,
                    Margin = new Thickness(0, 5, 0, 0)
                };
                stackPanel.Children.Add(descText);
            }

            stackPanel.Children.Add(titleText);
            stackPanel.Children.Add(urlText);

            Grid.SetColumn(stackPanel, 0);
            grid.Children.Add(stackPanel);

            // Delete button (only for non-default bookmarks)
            if (!bookmark.IsDefault)
            {
                var deleteButton = new Button
                {
                    Content = "✕",
                    Width = 30,
                    Height = 30,
                    Background = new SolidColorBrush(Color.FromRgb(61, 43, 94)),
                    Foreground = Brushes.White,
                    BorderThickness = new Thickness(0),
                    Cursor = Cursors.Hand,
                    Margin = new Thickness(10, 0, 0, 0)
                };
                deleteButton.Click += async (s, e) =>
                {
                    e.Handled = true;
                    await _bookmarkService.RemoveBookmarkAsync(bookmark.Id);
                };

                Grid.SetColumn(deleteButton, 1);
                grid.Children.Add(deleteButton);
            }
            else
            {
                // Show default badge
                var defaultBadge = new TextBlock
                {
                    Text = "⭐ Default",
                    FontSize = 10,
                    Foreground = new SolidColorBrush(Color.FromRgb(255, 200, 0)),
                    VerticalAlignment = VerticalAlignment.Center,
                    Margin = new Thickness(10, 0, 0, 0)
                };
                Grid.SetColumn(defaultBadge, 1);
                grid.Children.Add(defaultBadge);
            }

            border.Child = grid;

            // Click to navigate
            border.MouseLeftButtonDown += (s, e) =>
            {
                BookmarkSelected?.Invoke(this, bookmark);
            };

            // Hover effect
            border.MouseEnter += (s, e) =>
            {
                border.Background = new SolidColorBrush(Color.FromRgb(35, 35, 60));
                border.BorderBrush = new SolidColorBrush(Color.FromRgb(0, 255, 255));
            };

            border.MouseLeave += (s, e) =>
            {
                border.Background = new SolidColorBrush(Color.FromRgb(26, 26, 46));
                border.BorderBrush = new SolidColorBrush(Color.FromRgb(0, 212, 255));
            };

            return border;
        }

        private void BookmarkService_BookmarkAdded(object sender, BookmarkEventArgs e)
        {
            Dispatcher.Invoke(async () => await LoadBookmarksAsync());
        }

        private void BookmarkService_BookmarkRemoved(object sender, BookmarkEventArgs e)
        {
            Dispatcher.Invoke(async () => await LoadBookmarksAsync());
        }

        private async void AddBookmarkButton_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new AddBookmarkDialog();
            if (dialog.ShowDialog() == true)
            {
                await _bookmarkService.AddBookmarkAsync(dialog.BookmarkTitle, dialog.BookmarkUrl, dialog.BookmarkDescription);
            }
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        protected override void OnClosed(EventArgs e)
        {
            base.OnClosed(e);
            _bookmarkService.BookmarkAdded -= BookmarkService_BookmarkAdded;
            _bookmarkService.BookmarkRemoved -= BookmarkService_BookmarkRemoved;
        }
    }

    // Simple dialog for adding bookmarks
    public class AddBookmarkDialog : Window
    {
        public string BookmarkTitle { get; private set; }
        public string BookmarkUrl { get; private set; }
        public string BookmarkDescription { get; private set; }

        public AddBookmarkDialog()
        {
            Title = "Add Bookmark";
            Width = 500;
            Height = 300;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            Background = new SolidColorBrush(Color.FromRgb(10, 10, 15));

            var stackPanel = new StackPanel { Margin = new Thickness(20) };

            var titleLabel = new TextBlock { Text = "Title:", Foreground = Brushes.White, Margin = new Thickness(0, 0, 0, 5) };
            var titleBox = new TextBox { Height = 30, Margin = new Thickness(0, 0, 0, 15) };

            var urlLabel = new TextBlock { Text = "URL:", Foreground = Brushes.White, Margin = new Thickness(0, 0, 0, 5) };
            var urlBox = new TextBox { Height = 30, Margin = new Thickness(0, 0, 0, 15) };

            var descLabel = new TextBlock { Text = "Description (optional):", Foreground = Brushes.White, Margin = new Thickness(0, 0, 0, 5) };
            var descBox = new TextBox { Height = 60, TextWrapping = TextWrapping.Wrap, AcceptsReturn = true, Margin = new Thickness(0, 0, 0, 15) };

            var buttonPanel = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
            var okButton = new Button { Content = "Add", Width = 100, Height = 30, Margin = new Thickness(5) };
            var cancelButton = new Button { Content = "Cancel", Width = 100, Height = 30, Margin = new Thickness(5) };

            okButton.Click += (s, e) =>
            {
                BookmarkTitle = titleBox.Text;
                BookmarkUrl = urlBox.Text;
                BookmarkDescription = descBox.Text;
                DialogResult = true;
            };

            cancelButton.Click += (s, e) => DialogResult = false;

            buttonPanel.Children.Add(okButton);
            buttonPanel.Children.Add(cancelButton);

            stackPanel.Children.Add(titleLabel);
            stackPanel.Children.Add(titleBox);
            stackPanel.Children.Add(urlLabel);
            stackPanel.Children.Add(urlBox);
            stackPanel.Children.Add(descLabel);
            stackPanel.Children.Add(descBox);
            stackPanel.Children.Add(buttonPanel);

            Content = stackPanel;
        }
    }
}

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;

namespace UltraChromiumBrowser.Services
{
    public class BookmarkService : IDisposable
    {
        private readonly string _bookmarksFilePath;
        private List<Bookmark> _bookmarks;
        private bool _isInitialized;

        public bool IsInitialized => _isInitialized;
        public IReadOnlyList<Bookmark> Bookmarks => _bookmarks.AsReadOnly();

        public event EventHandler<BookmarkEventArgs> BookmarkAdded;
        public event EventHandler<BookmarkEventArgs> BookmarkRemoved;
        public event EventHandler<BookmarkEventArgs> BookmarkUpdated;

        public BookmarkService()
        {
            var appDataPath = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            var bookmarksDir = Path.Combine(appDataPath, "CoresBrowser", "ULTRA", "Bookmarks");
            Directory.CreateDirectory(bookmarksDir);
            _bookmarksFilePath = Path.Combine(bookmarksDir, "bookmarks.json");

            _bookmarks = new List<Bookmark>();
        }

        public async Task InitializeAsync()
        {
            if (_isInitialized)
                return;

            try
            {
                await LoadBookmarksAsync();
                
                // Add default bookmarks if they don't exist
                await EnsureDefaultBookmarksAsync();

                _isInitialized = true;
            }
            catch (Exception ex)
            {
                _bookmarks = new List<Bookmark>();
                _isInitialized = true;
                System.Diagnostics.Debug.WriteLine($"Bookmark loading failed: {ex.Message}");
            }
        }

        private async Task LoadBookmarksAsync()
        {
            if (File.Exists(_bookmarksFilePath))
            {
                var json = await File.ReadAllTextAsync(_bookmarksFilePath);
                _bookmarks = JsonSerializer.Deserialize<List<Bookmark>>(json) ?? new List<Bookmark>();
            }
            else
            {
                _bookmarks = new List<Bookmark>();
            }
        }

        private async Task SaveBookmarksAsync()
        {
            try
            {
                var json = JsonSerializer.Serialize(_bookmarks, new JsonSerializerOptions { WriteIndented = true });
                await File.WriteAllTextAsync(_bookmarksFilePath, json);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Failed to save bookmarks: {ex.Message}");
            }
        }

        public async Task<Bookmark> AddBookmarkAsync(string title, string url, string description = "", bool isDefault = false)
        {
            if (string.IsNullOrWhiteSpace(title) || string.IsNullOrWhiteSpace(url))
                throw new ArgumentException("Title and URL are required");

            // Check if bookmark already exists
            var existing = _bookmarks.FirstOrDefault(b => b.Url.Equals(url, StringComparison.OrdinalIgnoreCase));
            if (existing != null)
                return existing;

            var bookmark = new Bookmark
            {
                Id = Guid.NewGuid().ToString(),
                Title = title,
                Url = url,
                Description = description,
                CreatedAt = DateTime.UtcNow,
                IsDefault = isDefault
            };

            _bookmarks.Add(bookmark);
            await SaveBookmarksAsync();

            BookmarkAdded?.Invoke(this, new BookmarkEventArgs(bookmark));
            return bookmark;
        }

        public async Task<bool> RemoveBookmarkAsync(string bookmarkId)
        {
            var bookmark = _bookmarks.FirstOrDefault(b => b.Id == bookmarkId);
            if (bookmark == null)
                return false;

            // Don't allow removal of default bookmarks
            if (bookmark.IsDefault)
                return false;

            _bookmarks.Remove(bookmark);
            await SaveBookmarksAsync();

            BookmarkRemoved?.Invoke(this, new BookmarkEventArgs(bookmark));
            return true;
        }

        public async Task<bool> UpdateBookmarkAsync(string bookmarkId, string title, string description = "")
        {
            var bookmark = _bookmarks.FirstOrDefault(b => b.Id == bookmarkId);
            if (bookmark == null)
                return false;

            bookmark.Title = title;
            if (!string.IsNullOrWhiteSpace(description))
                bookmark.Description = description;
            bookmark.UpdatedAt = DateTime.UtcNow;

            await SaveBookmarksAsync();

            BookmarkUpdated?.Invoke(this, new BookmarkEventArgs(bookmark));
            return true;
        }

        public Bookmark GetBookmark(string bookmarkId)
        {
            return _bookmarks.FirstOrDefault(b => b.Id == bookmarkId);
        }

        public List<Bookmark> GetDefaultBookmarks()
        {
            return _bookmarks.Where(b => b.IsDefault).ToList();
        }

        private async Task EnsureDefaultBookmarksAsync()
        {
            // GTA 6 bookmark
            if (!_bookmarks.Any(b => b.Url.Contains("rockstargames.com") && b.Url.Contains("grand-theft-auto-vi")))
            {
                await AddBookmarkAsync(
                    "GTA 6 - Release Date & Updates",
                    "https://www.rockstargames.com/newswire/article/ak3ak31a49a221/grand-theft-auto-vi-is-now-set-to-launch-november-19-2026",
                    "🎮 Watch GTA 6 Release Date & Get Live AI Updates",
                    true
                );
            }

            // Steam Login
            if (!_bookmarks.Any(b => b.Url.Contains("steampowered.com") && b.Url.Contains("login")))
            {
                await AddBookmarkAsync(
                    "Steam - Login",
                    "https://store.steampowered.com/login/?redir=&redir_ssl=1",
                    "🎮 Steam Gaming Platform - Login",
                    true
                );
            }

            // Epic Games Store
            if (!_bookmarks.Any(b => b.Url.Contains("epicgames.com") && b.Url.Contains("store")))
            {
                await AddBookmarkAsync(
                    "Epic Games Store",
                    "https://store.epicgames.com/en-US/",
                    "🎮 Epic Games Store - Free Games & Deals",
                    true
                );
            }

            // Escape from Tarkov
            if (!_bookmarks.Any(b => b.Url.Contains("escapefromtarkov.com")))
            {
                await AddBookmarkAsync(
                    "Escape from Tarkov",
                    "https://www.escapefromtarkov.com/",
                    "🎮 Escape from Tarkov - Official Website",
                    true
                );
            }

            // Battle.net
            if (!_bookmarks.Any(b => b.Url.Contains("battle.net")))
            {
                await AddBookmarkAsync(
                    "Battle.net - Blizzard",
                    "https://us.shop.battle.net/en-us",
                    "🎮 Battle.net - Blizzard Games & Shop",
                    true
                );
            }

            // Jagex Account Login
            if (!_bookmarks.Any(b => b.Url.Contains("jagex.com") && b.Url.Contains("account")))
            {
                await AddBookmarkAsync(
                    "Jagex Account - RuneScape",
                    "https://account.jagex.com/en-GB/assisted-login?login_challenge=cc99410ae1474fa589f66b0079822cd9",
                    "🎮 Jagex Account Login - RuneScape & Old School RuneScape",
                    true
                );
            }

            // Amazon
            if (!_bookmarks.Any(b => b.Url.Contains("amazon.com") && b.Url.Contains("nav_logo")))
            {
                await AddBookmarkAsync(
                    "Amazon - Shop Online",
                    "https://www.amazon.com/ref=nav_logo",
                    "🛒 Amazon - Shop Everything Online",
                    true
                );
            }
        }

        public void Dispose()
        {
            // Cleanup if needed
        }
    }

    public class Bookmark
    {
        public string Id { get; set; }
        public string Title { get; set; }
        public string Url { get; set; }
        public string Description { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
        public bool IsDefault { get; set; }
        public string IconUrl { get; set; }
    }

    public class BookmarkEventArgs : EventArgs
    {
        public Bookmark Bookmark { get; }

        public BookmarkEventArgs(Bookmark bookmark)
        {
            Bookmark = bookmark;
        }
    }
}

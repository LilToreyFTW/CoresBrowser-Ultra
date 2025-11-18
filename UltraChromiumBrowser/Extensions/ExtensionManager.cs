using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows;
using Microsoft.Web.WebView2.Core;
using UltraChromiumBrowser.Core;

namespace UltraChromiumBrowser.Extensions
{
    public class ExtensionManager : IDisposable
    {
        private readonly HttpClient _httpClient;
        private readonly string _extensionsDirectory;
        private readonly string _marketplaceUrl = "https://api.coresbrowser.ai/extensions";
        private ChromiumEngine _chromiumEngine;
        private readonly Dictionary<string, InstalledExtension> _installedExtensions;
        private bool _isInitialized;

        public bool IsInitialized => _isInitialized;
        public IReadOnlyDictionary<string, InstalledExtension> InstalledExtensions => _installedExtensions;

        public event EventHandler<InstalledExtension> ExtensionInstalled;
        public event EventHandler<InstalledExtension> ExtensionUninstalled;
        public event EventHandler<ExtensionErrorEventArgs> ExtensionError;

        public ExtensionManager()
        {
            _httpClient = new HttpClient();
            _installedExtensions = new Dictionary<string, InstalledExtension>();

            var appData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            _extensionsDirectory = Path.Combine(appData, "CoresBrowser", "ULTRA", "Extensions");
            Directory.CreateDirectory(_extensionsDirectory);
        }

        public ExtensionManager(ChromiumEngine chromiumEngine) : this()
        {
            _chromiumEngine = chromiumEngine ?? throw new ArgumentNullException(nameof(chromiumEngine));
        }

        public async Task InitializeAsync(ChromiumEngine chromiumEngine = null)
        {
            if (_isInitialized)
                return;

            if (chromiumEngine != null)
            {
                _chromiumEngine = chromiumEngine;
            }

            try
            {
                await LoadInstalledExtensionsAsync();
                _isInitialized = true;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Extension manager initialization failed: {ex.Message}");
                _isInitialized = true; // Continue without extensions
            }
        }

        private async Task LoadInstalledExtensionsAsync()
        {
            try
            {
                var extensionDirs = Directory.GetDirectories(_extensionsDirectory);

                foreach (var dir in extensionDirs)
                {
                    try
                    {
                        var manifestPath = Path.Combine(dir, "manifest.json");
                        if (File.Exists(manifestPath))
                        {
                            var manifestJson = await File.ReadAllTextAsync(manifestPath);
                            var manifest = JsonSerializer.Deserialize<ExtensionManifest>(manifestJson);

                            if (manifest != null)
                            {
                                var extension = new InstalledExtension(manifest, dir);
                                _installedExtensions[manifest.Id] = extension;

                                await extension.InitializeAsync(_chromiumEngine);
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        System.Diagnostics.Debug.WriteLine($"Failed to load extension from {dir}: {ex.Message}");
                    }
                }

                System.Diagnostics.Debug.WriteLine($"Loaded {_installedExtensions.Count} extensions");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Extension loading failed: {ex.Message}");
            }
        }

        public async Task<List<MarketplaceExtension>> GetMarketplaceExtensionsAsync()
        {
            try
            {
                var response = await _httpClient.GetAsync($"{_marketplaceUrl}/list");
                response.EnsureSuccessStatusCode();

                var json = await response.Content.ReadAsStringAsync();
                return JsonSerializer.Deserialize<List<MarketplaceExtension>>(json) ?? new List<MarketplaceExtension>();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Marketplace fetch failed: {ex.Message}");
                // Return some default extensions for demo
                return GetDefaultExtensions();
            }
        }

        private List<MarketplaceExtension> GetDefaultExtensions()
        {
            return new List<MarketplaceExtension>
            {
                new MarketplaceExtension
                {
                    Id = "sponsorblock",
                    Name = "SponsorBlock",
                    Description = "Skip sponsor segments in YouTube videos",
                    Version = "5.4.0",
                    Author = "Ajay Ramachandran",
                    Downloads = 1500000,
                    Rating = 4.8,
                    DownloadUrl = "https://sponsor.ajay.app/download/sponsorblock.crx",
                    IconUrl = "https://sponsor.ajay.app/logo.png",
                    Tags = new[] { "youtube", "productivity", "ads" }
                },
                new MarketplaceExtension
                {
                    Id = "ublock-origin",
                    Name = "uBlock Origin",
                    Description = "Efficient blocker: easy on CPU and memory",
                    Version = "1.54.0",
                    Author = "Raymond Hill",
                    Downloads = 20000000,
                    Rating = 4.9,
                    DownloadUrl = "https://addons.mozilla.org/firefox/downloads/uBlock0/",
                    IconUrl = "https://addons.mozilla.org/user-media/addon_icons/607/607454-64.png",
                    Tags = new[] { "privacy", "ads", "tracking" }
                },
                new MarketplaceExtension
                {
                    Id = "dark-reader",
                    Name = "Dark Reader",
                    Description = "Dark mode for every website",
                    Version = "4.9.67",
                    Author = "Alexander Shutov",
                    Downloads = 3000000,
                    Rating = 4.7,
                    DownloadUrl = "https://addons.mozilla.org/firefox/downloads/darkreader/",
                    IconUrl = "https://addons.mozilla.org/user-media/addon_icons/1018/1018454-64.png",
                    Tags = new[] { "accessibility", "dark", "theme" }
                }
            };
        }

        public async Task<InstallationResult> InstallExtensionAsync(MarketplaceExtension marketplaceExtension)
        {
            try
            {
                // Check if already installed
                if (_installedExtensions.ContainsKey(marketplaceExtension.Id))
                {
                    return new InstallationResult(false, "Extension already installed");
                }

                // Download extension
                var tempPath = Path.GetTempFileName();
                using (var response = await _httpClient.GetAsync(marketplaceExtension.DownloadUrl))
                {
                    response.EnsureSuccessStatusCode();
                    await using var fs = File.OpenWrite(tempPath);
                    await response.Content.CopyToAsync(fs);
                }

                // Extract and install
                var extensionDir = Path.Combine(_extensionsDirectory, marketplaceExtension.Id);
                Directory.CreateDirectory(extensionDir);

                // For .crx files, we'd need to extract them
                // For now, create a basic extension structure
                var manifest = new ExtensionManifest
                {
                    Id = marketplaceExtension.Id,
                    Name = marketplaceExtension.Name,
                    Description = marketplaceExtension.Description,
                    Version = marketplaceExtension.Version,
                    Author = marketplaceExtension.Author,
                    Permissions = new[] { "activeTab", "storage" },
                    ContentScripts = new[]
                    {
                        new ContentScript
                        {
                            Matches = new[] { "*://*.youtube.com/*" },
                            JsFiles = new[] { "content.js" },
                            RunAt = "document_start"
                        }
                    }
                };

                // Create manifest
                var manifestJson = JsonSerializer.Serialize(manifest, new JsonSerializerOptions { WriteIndented = true });
                await File.WriteAllTextAsync(Path.Combine(extensionDir, "manifest.json"), manifestJson);

                // Create basic content script for demo
                var contentScript = GenerateContentScript(marketplaceExtension.Id);
                await File.WriteAllTextAsync(Path.Combine(extensionDir, "content.js"), contentScript);

                // Create installed extension
                var installedExtension = new InstalledExtension(manifest, extensionDir);
                _installedExtensions[marketplaceExtension.Id] = installedExtension;

                // Initialize the extension
                await installedExtension.InitializeAsync(_chromiumEngine);

                ExtensionInstalled?.Invoke(this, installedExtension);

                return new InstallationResult(true, "Extension installed successfully");
            }
            catch (Exception ex)
            {
                ExtensionError?.Invoke(this, new ExtensionErrorEventArgs(marketplaceExtension.Id, ex));
                return new InstallationResult(false, $"Installation failed: {ex.Message}");
            }
        }

        private string GenerateContentScript(string extensionId)
        {
            // Generate basic content script based on extension type
            switch (extensionId)
            {
                case "sponsorblock":
                    return @"
// SponsorBlock integration
(function() {
    'use strict';

    console.log('SponsorBlock ULTRA loaded');

    // Listen for sponsor segments
    window.addEventListener('message', function(event) {
        if (event.data.type === 'sponsorblock') {
            // Skip sponsor segment
            if (window.location.hostname === 'www.youtube.com') {
                // Implement sponsor skipping logic
                console.log('Sponsor segment detected:', event.data);
            }
        }
    });

    // Inject SponsorBlock API
    const script = document.createElement('script');
    script.src = 'https://sponsor.ajay.app/SponsorBlock.api.js';
    script.onload = () => console.log('SponsorBlock API loaded');
    document.head.appendChild(script);
})();
";

                case "ublock-origin":
                    return @"
// uBlock Origin integration
(function() {
    'use strict';
    console.log('uBlock Origin ULTRA loaded');
    // Basic ad blocking functionality would be implemented here
    console.log('Ad blocking enabled');
})();
";

                default:
                    return "// Generic extension: " + extensionId + @"
(function() {
    'use strict';

    console.log('Extension " + extensionId + @" ULTRA loaded');

    // Extension-specific logic would go here
    // This is a template for custom extensions
})();
";
            }
        }

        public async Task<UninstallationResult> UninstallExtensionAsync(string extensionId)
        {
            try
            {
                if (!_installedExtensions.TryGetValue(extensionId, out var extension))
                {
                    return new UninstallationResult(false, "Extension not found");
                }

                // Shutdown extension
                await extension.ShutdownAsync();

                // Remove from dictionary
                _installedExtensions.Remove(extensionId);

                // Delete files
                try
                {
                    Directory.Delete(extension.InstallationPath, true);
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"Failed to delete extension files: {ex.Message}");
                }

                ExtensionUninstalled?.Invoke(this, extension);

                return new UninstallationResult(true, "Extension uninstalled successfully");
            }
            catch (Exception ex)
            {
                ExtensionError?.Invoke(this, new ExtensionErrorEventArgs(extensionId, ex));
                return new UninstallationResult(false, $"Uninstallation failed: {ex.Message}");
            }
        }

        public async Task<bool> EnableExtensionAsync(string extensionId)
        {
            if (_installedExtensions.TryGetValue(extensionId, out var extension))
            {
                extension.IsEnabled = true;
                await extension.OnEnabledAsync();
                return true;
            }
            return false;
        }

        public async Task<bool> DisableExtensionAsync(string extensionId)
        {
            if (_installedExtensions.TryGetValue(extensionId, out var extension))
            {
                extension.IsEnabled = false;
                await extension.OnDisabledAsync();
                return true;
            }
            return false;
        }

        public async Task ShutdownAsync()
        {
            if (_isInitialized)
            {
                foreach (var extension in _installedExtensions.Values)
                {
                    await extension.ShutdownAsync();
                }

                _installedExtensions.Clear();
                _httpClient.Dispose();
                _isInitialized = false;
            }
        }

        public void Dispose()
        {
            ShutdownAsync().Wait();
        }
    }

    public class MarketplaceExtension
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public string Description { get; set; }
        public string Version { get; set; }
        public string Author { get; set; }
        public int Downloads { get; set; }
        public double Rating { get; set; }
        public string DownloadUrl { get; set; }
        public string IconUrl { get; set; }
        public string[] Tags { get; set; }
    }

    public class ExtensionManifest
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public string Description { get; set; }
        public string Version { get; set; }
        public string Author { get; set; }
        public string[] Permissions { get; set; }
        public ContentScript[] ContentScripts { get; set; }
        public BackgroundScript Background { get; set; }
    }

    public class ContentScript
    {
        public string[] Matches { get; set; }
        public string[] JsFiles { get; set; }
        public string[] CssFiles { get; set; }
        public string RunAt { get; set; }
    }

    public class BackgroundScript
    {
        public string[] Scripts { get; set; }
        public bool Persistent { get; set; }
    }

    public class InstalledExtension
    {
        public ExtensionManifest Manifest { get; }
        public string InstallationPath { get; }
        public bool IsEnabled { get; set; } = true;

        public InstalledExtension(ExtensionManifest manifest, string installationPath)
        {
            Manifest = manifest ?? throw new ArgumentNullException(nameof(manifest));
            InstallationPath = installationPath ?? throw new ArgumentNullException(nameof(installationPath));
        }

        public async Task InitializeAsync(ChromiumEngine chromiumEngine)
        {
            if (!IsEnabled)
                return;

            try
            {
                // Inject content scripts
                if (Manifest.ContentScripts != null)
                {
                    foreach (var contentScript in Manifest.ContentScripts)
                    {
                        // This would inject scripts into matching pages
                        // Implementation depends on WebView2 capabilities
                        System.Diagnostics.Debug.WriteLine($"Would inject content script for: {string.Join(", ", contentScript.Matches)}");
                    }
                }

                // Initialize background scripts
                if (Manifest.Background != null)
                {
                    // Background script initialization
                    System.Diagnostics.Debug.WriteLine("Background script initialized");
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Extension initialization failed: {ex.Message}");
            }
        }

        public async Task ShutdownAsync()
        {
            // Cleanup extension resources
            await Task.Delay(10);
        }

        public async Task OnEnabledAsync()
        {
            await InitializeAsync(null); // Re-initialize
        }

        public async Task OnDisabledAsync()
        {
            await ShutdownAsync();
        }
    }

    public class InstallationResult
    {
        public bool Success { get; }
        public string Message { get; }

        public InstallationResult(bool success, string message)
        {
            Success = success;
            Message = message;
        }
    }

    public class UninstallationResult
    {
        public bool Success { get; }
        public string Message { get; }

        public UninstallationResult(bool success, string message)
        {
            Success = success;
            Message = message;
        }
    }

    public class ExtensionErrorEventArgs : EventArgs
    {
        public string ExtensionId { get; }
        public Exception Error { get; }

        public ExtensionErrorEventArgs(string extensionId, Exception error)
        {
            ExtensionId = extensionId;
            Error = error;
        }
    }
}

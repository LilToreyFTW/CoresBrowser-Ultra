using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Http;
using System.Threading.Tasks;

namespace UltraChromiumBrowser.Services
{
    public class DownloadService : IDisposable
    {
        private readonly HttpClient _httpClient;
        private readonly string _downloadDirectory;
        private readonly List<DownloadItem> _activeDownloads;
        private bool _isInitialized;

        public bool IsInitialized => _isInitialized;
        public IReadOnlyList<DownloadItem> ActiveDownloads => _activeDownloads.AsReadOnly();

        public event EventHandler<DownloadItem> DownloadCompleted;
        public event EventHandler<DownloadItem> DownloadProgressChanged;
        public event EventHandler<DownloadItem> DownloadFailed;

        public DownloadService()
        {
            _httpClient = new HttpClient();
            _downloadDirectory = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                "Downloads", "CoresBrowser-ULTRA");
            _activeDownloads = new List<DownloadItem>();

            Directory.CreateDirectory(_downloadDirectory);
        }

        public async Task InitializeAsync()
        {
            if (_isInitialized)
                return;

            _isInitialized = true;
        }

        public async Task<DownloadItem> StartDownloadAsync(string url, string fileName = null)
        {
            try
            {
                var downloadItem = new DownloadItem
                {
                    Url = url,
                    FileName = fileName ?? Path.GetFileName(new Uri(url).LocalPath),
                    StartTime = DateTime.Now,
                    Status = DownloadStatus.Downloading
                };

                var filePath = Path.Combine(_downloadDirectory, downloadItem.FileName);
                var tempFilePath = filePath + ".tmp";

                _activeDownloads.Add(downloadItem);

                // Start download in background
                _ = Task.Run(async () =>
                {
                    try
                    {
                        using var response = await _httpClient.GetAsync(url, HttpCompletionOption.ResponseHeadersRead);
                        response.EnsureSuccessStatusCode();

                        downloadItem.TotalBytes = response.Content.Headers.ContentLength ?? 0;

                        using var contentStream = await response.Content.ReadAsStreamAsync();
                        using var fileStream = File.Create(tempFilePath);

                        var buffer = new byte[8192];
                        long totalRead = 0;
                        int bytesRead;

                        while ((bytesRead = await contentStream.ReadAsync(buffer, 0, buffer.Length)) > 0)
                        {
                            await fileStream.WriteAsync(buffer, 0, bytesRead);
                            totalRead += bytesRead;

                            downloadItem.BytesDownloaded = totalRead;
                            downloadItem.Progress = downloadItem.TotalBytes > 0 ?
                                (double)totalRead / downloadItem.TotalBytes : 0;

                            DownloadProgressChanged?.Invoke(this, downloadItem);
                        }

                        // Move temp file to final location
                        File.Move(tempFilePath, filePath);

                        downloadItem.Status = DownloadStatus.Completed;
                        downloadItem.EndTime = DateTime.Now;
                        downloadItem.FilePath = filePath;

                        DownloadCompleted?.Invoke(this, downloadItem);
                    }
                    catch (Exception ex)
                    {
                        downloadItem.Status = DownloadStatus.Failed;
                        downloadItem.ErrorMessage = ex.Message;
                        downloadItem.EndTime = DateTime.Now;

                        // Clean up temp file
                        if (File.Exists(tempFilePath))
                        {
                            File.Delete(tempFilePath);
                        }

                        DownloadFailed?.Invoke(this, downloadItem);
                    }
                    finally
                    {
                        _activeDownloads.Remove(downloadItem);
                    }
                });

                return downloadItem;
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException($"Failed to start download: {ex.Message}", ex);
            }
        }

        public void CancelDownload(DownloadItem item)
        {
            if (_activeDownloads.Contains(item))
            {
                item.Status = DownloadStatus.Cancelled;
                item.EndTime = DateTime.Now;
                _activeDownloads.Remove(item);
            }
        }

        public void PauseDownload(DownloadItem item)
        {
            item.Status = DownloadStatus.Paused;
            // Implementation for pause/resume would require more complex stream handling
        }

        public void ResumeDownload(DownloadItem item)
        {
            item.Status = DownloadStatus.Downloading;
            // Implementation for pause/resume would require more complex stream handling
        }

        public async Task ShutdownAsync()
        {
            if (_isInitialized)
            {
                // Cancel all active downloads
                foreach (var download in _activeDownloads.ToArray())
                {
                    CancelDownload(download);
                }

                _httpClient.Dispose();
                _isInitialized = false;
            }
        }

        public void Dispose()
        {
            ShutdownAsync().Wait();
        }
    }

    public class DownloadItem
    {
        public string Url { get; set; }
        public string FileName { get; set; }
        public string FilePath { get; set; }
        public DownloadStatus Status { get; set; }
        public long BytesDownloaded { get; set; }
        public long TotalBytes { get; set; }
        public double Progress { get; set; }
        public DateTime StartTime { get; set; }
        public DateTime EndTime { get; set; }
        public string ErrorMessage { get; set; }
    }

    public enum DownloadStatus
    {
        Queued,
        Downloading,
        Paused,
        Completed,
        Failed,
        Cancelled
    }
}

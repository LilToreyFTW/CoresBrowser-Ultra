using System;
using System.IO;
using System.Net;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace CoresBrowser.DefaultLoad.server
{
    // ADDED: Local web server for browser
    public class WebServer
    {
        private HttpListener _listener;
        private bool _isRunning;
        private string _basePath;

        public WebServer(int port = 8080)
        {
            _listener = new HttpListener();
            _listener.Prefixes.Add($"http://localhost:{port}/");
            _basePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "DefaultLoad", "html");
        }

        public void Start()
        {
            if (_isRunning) return;

            _listener.Start();
            _isRunning = true;
            Task.Run(Listen);
        }

        public void Stop()
        {
            if (!_isRunning) return;

            _isRunning = false;
            _listener.Stop();
        }

        private async void Listen()
        {
            while (_isRunning)
            {
                try
                {
                    var context = await _listener.GetContextAsync();
                    Task.Run(() => HandleRequest(context));
                }
                catch (Exception ex)
                {
                    if (_isRunning)
                    {
                        System.Diagnostics.Debug.WriteLine($"Server error: {ex.Message}");
                    }
                }
            }
        }

        private void HandleRequest(HttpListenerContext context)
        {
            var request = context.Request;
            var response = context.Response;

            try
            {
                var path = request.Url.AbsolutePath.TrimStart('/');
                if (string.IsNullOrEmpty(path) || path == "/")
                {
                    path = "index.html";
                }

                var filePath = Path.Combine(_basePath, path);

                if (File.Exists(filePath))
                {
                    var content = File.ReadAllBytes(filePath);
                    var extension = Path.GetExtension(filePath).ToLower();

                    response.ContentType = GetContentType(extension);
                    response.ContentLength64 = content.Length;
                    response.StatusCode = 200;

                    response.OutputStream.Write(content, 0, content.Length);
                }
                else
                {
                    response.StatusCode = 404;
                    var notFound = Encoding.UTF8.GetBytes("404 - File Not Found");
                    response.ContentLength64 = notFound.Length;
                    response.OutputStream.Write(notFound, 0, notFound.Length);
                }
            }
            catch (Exception ex)
            {
                response.StatusCode = 500;
                var error = Encoding.UTF8.GetBytes($"500 - Internal Server Error: {ex.Message}");
                response.ContentLength64 = error.Length;
                response.OutputStream.Write(error, 0, error.Length);
            }
            finally
            {
                response.Close();
            }
        }

        private string GetContentType(string extension)
        {
            return extension switch
            {
                ".html" => "text/html",
                ".css" => "text/css",
                ".js" => "application/javascript",
                ".json" => "application/json",
                ".png" => "image/png",
                ".jpg" => "image/jpeg",
                ".jpeg" => "image/jpeg",
                ".gif" => "image/gif",
                ".svg" => "image/svg+xml",
                _ => "application/octet-stream"
            };
        }
    }
}


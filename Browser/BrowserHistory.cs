using System;
using System.Collections.Generic;
using System.Linq;

namespace CoresBrowser
{
    // ADDED: Browser history management
    public class BrowserHistory
    {
        private List<HistoryItem> _history;
        private int _maxHistoryItems = 1000;

        public BrowserHistory()
        {
            _history = new List<HistoryItem>();
        }

        public void AddToHistory(string url)
        {
            if (string.IsNullOrWhiteSpace(url)) return;

            var item = new HistoryItem
            {
                Url = url,
                Title = url, // Will be updated when page loads
                VisitTime = DateTime.Now
            };

            _history.Add(item);

            // ADDED: Limit history size
            if (_history.Count > _maxHistoryItems)
            {
                _history.RemoveAt(0);
            }
        }

        public List<HistoryItem> GetHistory()
        {
            return _history.OrderByDescending(h => h.VisitTime).ToList();
        }

        public void ClearHistory()
        {
            _history.Clear();
        }
    }

    // ADDED: History item model
    public class HistoryItem
    {
        public string Url { get; set; }
        public string Title { get; set; }
        public DateTime VisitTime { get; set; }
    }
}


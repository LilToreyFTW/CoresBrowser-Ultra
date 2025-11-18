// ADDED: Browser API JavaScript wrapper
(function() {
    'use strict';

    // ADDED: Browser API class
    class BrowserAPI {
        constructor(baseUrl = 'http://localhost:8080') {
            this.baseUrl = baseUrl;
        }

        async request(endpoint, options = {}) {
            const url = `${this.baseUrl}${endpoint}`;
            
            const defaultOptions = {
                headers: {
                    'Content-Type': 'application/json',
                    ...options.headers
                },
                ...options
            };

            try {
                const response = await fetch(url, defaultOptions);
                
                if (!response.ok) {
                    throw new Error(`API request failed: ${response.statusText}`);
                }

                return await response.json();
            } catch (error) {
                console.error(`API request error for ${endpoint}:`, error);
                throw error;
            }
        }

        async get(endpoint) {
            return this.request(endpoint, { method: 'GET' });
        }

        async post(endpoint, data) {
            return this.request(endpoint, {
                method: 'POST',
                body: JSON.stringify(data)
            });
        }
    }

    // ADDED: Export to window
    window.BrowserAPI = BrowserAPI;
    window.browserAPI = new BrowserAPI();

    console.log('[CoresBrowser] API wrapper loaded');
})();


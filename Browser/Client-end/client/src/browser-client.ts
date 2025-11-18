// ADDED: Main browser client TypeScript code
export class BrowserClient {
    private apiEndpoint: string;
    private isConnected: boolean = false;

    constructor(apiEndpoint: string = 'http://localhost:8080/api') {
        this.apiEndpoint = apiEndpoint;
    }

    // ADDED: Initialize client connection
    async initialize(): Promise<boolean> {
        try {
            const response = await fetch(`${this.apiEndpoint}/status`);
            this.isConnected = response.ok;
            return this.isConnected;
        } catch (error) {
            console.error('Failed to connect to browser API:', error);
            this.isConnected = false;
            return false;
        }
    }

    // ADDED: Send navigation request
    async navigate(url: string): Promise<NavigationResult> {
        try {
            const response = await fetch(`${this.apiEndpoint}/navigate`, {
                method: 'POST',
                headers: {
                    'Content-Type': 'application/json'
                },
                body: JSON.stringify({ url })
            });

            const result = await response.json();
            return {
                success: response.ok,
                url: result.url,
                title: result.title || url
            };
        } catch (error) {
            console.error('Navigation failed:', error);
            return {
                success: false,
                url: url,
                title: 'Error'
            };
        }
    }

    // ADDED: Get browser history
    async getHistory(): Promise<HistoryItem[]> {
        try {
            const response = await fetch(`${this.apiEndpoint}/history`);
            const data = await response.json();
            return data.history || [];
        } catch (error) {
            console.error('Failed to get history:', error);
            return [];
        }
    }

    // ADDED: Get bookmarks
    async getBookmarks(): Promise<Bookmark[]> {
        try {
            const response = await fetch(`${this.apiEndpoint}/bookmarks`);
            const data = await response.json();
            return data.bookmarks || [];
        } catch (error) {
            console.error('Failed to get bookmarks:', error);
            return [];
        }
    }

    // ADDED: Add bookmark
    async addBookmark(url: string, title: string): Promise<boolean> {
        try {
            const response = await fetch(`${this.apiEndpoint}/bookmarks`, {
                method: 'POST',
                headers: {
                    'Content-Type': 'application/json'
                },
                body: JSON.stringify({ url, title })
            });
            return response.ok;
        } catch (error) {
            console.error('Failed to add bookmark:', error);
            return false;
        }
    }

    // ADDED: Get connection status
    isBrowserConnected(): boolean {
        return this.isConnected;
    }
}

// ADDED: Type definitions
export interface NavigationResult {
    success: boolean;
    url: string;
    title: string;
}

export interface HistoryItem {
    url: string;
    title: string;
    visitTime: string;
}

export interface Bookmark {
    id: string;
    url: string;
    title: string;
    createdAt: string;
}

// ADDED: Global browser client instance
export const browserClient = new BrowserClient();


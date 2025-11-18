# CoresBrowser - Custom Web Browser

A fully-featured custom web browser built with C# (WPF) and TypeScript, utilizing all directories in the project structure.

## Features

- **Modern UI**: Clean, intuitive WPF interface with WebView2 integration
- **Security Monitoring**: Advanced security system that blocks malicious URLs
- **Admin Panel**: Owner-only admin panel for managing security and database
- **Settings Management**: Comprehensive settings system with multiple configuration options
- **Server Components**: Local web server for serving default pages
- **Client Services**: TypeScript-based client-side services
- **History Management**: Browser history tracking and management
- **Network Management**: Host management, port forwarding, and request logging

## Project Structure

```
CoresBrowser/
├── Browser/                          # Main browser application
│   ├── Client-end/client/           # TypeScript client code
│   ├── DefaultLoad/                 # Default pages and services
│   │   ├── html/css/               # HTML and CSS files
│   │   ├── js/                     # JavaScript files
│   │   ├── server/                 # Web server components
│   │   ├── service-for-clients/    # Client service layer
│   │   ├── service-server/         # Server service layer
│   │   ├── CoreBrowser-Owner-CPanelandSQL/  # Admin panel
│   │   └── Highend-security-monitoring(owners-only)/  # Security system
│   └── Settings/                    # Settings management
│       ├── Browser-HOST/           # Host management
│       ├── Browser-ONLINE!/        # Online status
│       ├── Browser-PORTFORWARDS/   # Port forwarding
│       ├── Browser-POST/           # POST request templates
│       └── Browser-Requests/       # Request logging
```

## Building the Application

### Prerequisites

- .NET 8.0 SDK or later
- Visual Studio 2022 or later (or Visual Studio Code with C# extension)
- Node.js and npm (for TypeScript compilation)

### Build Steps

1. **Restore NuGet packages:**
   ```bash
   dotnet restore
   ```

2. **Build TypeScript client code:**
   ```bash
   cd Browser/Client-end/client
   npm install
   npm run build
   cd ../../..
   ```

3. **Build the solution:**
   ```bash
   dotnet build CoresBrowser.sln --configuration Release
   ```

4. **Publish as EXE:**
   ```bash
   dotnet publish Browser/CoresBrowser.csproj --configuration Release --runtime win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true
   ```

The executable will be in `Browser/bin/Release/net8.0-windows/win-x64/publish/CoresBrowser.exe`

## Usage

1. Run `CoresBrowser.exe`
2. Enter a URL in the address bar and press Enter
3. Use the navigation buttons (Back, Forward, Refresh, Home)
4. Access settings via the menu button (☰)
5. View security status via the security button (🔒)
6. Access admin panel from the menu (Owner only)

## Technologies Used

- **C# / .NET 8.0**: Main application framework
- **WPF**: User interface
- **WebView2**: Web rendering engine
- **TypeScript**: Client-side code
- **SQLite**: Local database (via System.Data.SQLite)
- **Newtonsoft.Json**: JSON serialization

## License

Copyright © 2024 CoresBrowser. All rights reserved.


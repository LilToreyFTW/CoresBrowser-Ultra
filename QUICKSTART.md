# CoresBrowser Quick Start Guide

## What Has Been Built

This is a complete, fully-functional custom web browser built with:
- **C# (.NET 8.0)** - Main application using WPF
- **TypeScript** - Client-side code
- **WebView2** - Modern web rendering engine

## All Directories Utilized

✅ **Browser/** - Main WPF application
✅ **Browser/Client-end/client/** - TypeScript client code with API integration
✅ **Browser/DefaultLoad/html/css/** - Default HTML pages and CSS styling
✅ **Browser/DefaultLoad/js/** - JavaScript files for browser functionality
✅ **Browser/DefaultLoad/server/** - Local web server component
✅ **Browser/DefaultLoad/service-for-clients/** - Client service layer
✅ **Browser/DefaultLoad/service-server/** - Server service layer
✅ **Browser/DefaultLoad/CoreBrowser-Owner-CPanelandSQL/** - Admin panel with SQL management
✅ **Browser/DefaultLoad/Highend-security-monitoring(owners-only)/** - Security monitoring system
✅ **Browser/Settings/Browser-HOST/** - Host management
✅ **Browser/Settings/Browser-ONLINE!/** - Online status monitoring
✅ **Browser/Settings/Browser-PORTFORWARDS/** - Port forwarding management
✅ **Browser/Settings/Browser-POST/** - POST request template management
✅ **Browser/Settings/Browser-Requests/** - Request logging system

## Building to EXE

### Option 1: Using the Build Script (Windows)
```bash
build.bat
```

### Option 2: Manual Build
```bash
# 1. Restore packages
dotnet restore

# 2. Build TypeScript (optional, JavaScript files are already included)
cd Browser/Client-end/client
npm install
npm run build
cd ../../..

# 3. Build solution
dotnet build CoresBrowser.sln --configuration Release

# 4. Publish as single-file EXE
dotnet publish Browser/CoresBrowser.csproj --configuration Release --runtime win-x64 --self-contained true -p:PublishSingleFile=true
```

The EXE will be located at:
`Browser/bin/Release/net8.0-windows/win-x64/publish/CoresBrowser.exe`

## Features

1. **Web Browsing** - Full web browsing with WebView2
2. **Navigation Controls** - Back, Forward, Refresh, Home buttons
3. **Address Bar** - Enter URLs and navigate
4. **Security Monitoring** - Blocks malicious URLs automatically
5. **Settings** - Comprehensive settings management
6. **History** - Browser history tracking
7. **Admin Panel** - Owner-only admin interface
8. **Local Server** - Serves default pages on localhost:8080
9. **Request Logging** - Logs all HTTP requests
10. **Host Management** - Custom host mappings

## First Run

1. Launch `CoresBrowser.exe`
2. The browser will open with Google as the default page
3. Enter any URL in the address bar
4. Use the menu button (☰) to access Settings, History, and Admin Panel
5. Click the security button (🔒) to view security status

## Configuration Files

Settings are stored in JSON format in:
- `Browser/Settings/browser-settings.json` - Main settings
- `Browser/Settings/Browser-HOST/hosts.json` - Host mappings
- `Browser/Settings/Browser-PORTFORWARDS/port-forwards.json` - Port forwarding rules
- `Browser/Settings/Browser-POST/post-templates.json` - POST templates
- `Browser/Settings/Browser-Requests/request-logs.json` - Request logs

## Troubleshooting

**WebView2 not found:**
- WebView2 Runtime is required. Download from: https://developer.microsoft.com/microsoft-edge/webview2/

**Build errors:**
- Ensure .NET 8.0 SDK is installed
- Run `dotnet restore` to restore NuGet packages
- Check that all project references are correct

**TypeScript compilation:**
- TypeScript compilation is optional as JavaScript files are already included
- If needed, run `npm install` and `npm run build` in `Browser/Client-end/client/`

## Architecture

- **Main Application**: WPF window with WebView2 control
- **Services**: Background services for server, security, and client management
- **Settings**: JSON-based configuration system
- **Security**: Real-time URL filtering and threat detection
- **Admin Panel**: WPF window for advanced management
- **Client Code**: TypeScript/JavaScript for web page integration

## Next Steps

- Customize the default home page in Settings
- Add more blocked domains in Admin Panel
- Configure port forwarding rules
- Set up POST request templates
- Review request logs for debugging

Enjoy your custom browser!


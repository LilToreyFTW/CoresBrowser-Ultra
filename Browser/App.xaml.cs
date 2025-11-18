using System.Windows;

namespace CoresBrowser
{
    /// <summary>
    /// Interaction logic for App.xaml
    /// </summary>
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);
            
            // ADDED: Initialize settings and services
            Settings.SettingsManager.Initialize();
            CoresBrowser.DefaultLoad.service_server.ServiceManager.Initialize();
            CoresBrowser.DefaultLoad.Highend_security_monitoring_owners_only.SecurityMonitor.Initialize();
        }

        protected override void OnExit(ExitEventArgs e)
        {
            // ADDED: Cleanup on exit
            CoresBrowser.DefaultLoad.service_server.ServiceManager.Shutdown();
            CoresBrowser.DefaultLoad.Highend_security_monitoring_owners_only.SecurityMonitor.Shutdown();
            Settings.SettingsManager.SaveAll();
            
            base.OnExit(e);
        }
    }
}


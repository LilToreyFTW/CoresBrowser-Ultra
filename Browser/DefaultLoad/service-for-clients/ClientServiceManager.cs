using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace CoresBrowser.DefaultLoad.service_for_clients
{
    // ADDED: Client service manager
    public static class ClientServiceManager
    {
        private static Dictionary<string, object> _services;

        public static void Initialize()
        {
            _services = new Dictionary<string, object>();
        }

        public static T GetService<T>(string serviceName) where T : class
        {
            if (_services.ContainsKey(serviceName))
            {
                return _services[serviceName] as T;
            }
            return null;
        }

        public static void RegisterService(string serviceName, object service)
        {
            _services[serviceName] = service;
        }

        public static async Task<string> ExecuteServiceAsync(string serviceName, string parameters)
        {
            // ADDED: Execute client-side service
            await Task.Delay(100); // Simulate async operation
            return $"Service {serviceName} executed with parameters: {parameters}";
        }
    }
}


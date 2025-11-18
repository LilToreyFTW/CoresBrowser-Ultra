using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;

namespace CoresBrowser.Settings.Browser_POST
{
    // ADDED: POST request management
    public class PostRequestTemplate
    {
        public string Name { get; set; }
        public string Url { get; set; }
        public Dictionary<string, string> Headers { get; set; }
        public Dictionary<string, string> Body { get; set; }
    }

    public static class PostRequestManager
    {
        private static List<PostRequestTemplate> _templates;
        private static string _templatesFilePath;

        public static void Initialize()
        {
            _templatesFilePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, 
                "Settings", "Browser-POST", "post-templates.json");
            LoadTemplates();
        }

        private static void LoadTemplates()
        {
            _templates = new List<PostRequestTemplate>();

            if (File.Exists(_templatesFilePath))
            {
                try
                {
                    var json = File.ReadAllText(_templatesFilePath);
                    _templates = JsonConvert.DeserializeObject<List<PostRequestTemplate>>(json) 
                        ?? new List<PostRequestTemplate>();
                }
                catch
                {
                    _templates = new List<PostRequestTemplate>();
                }
            }
        }

        public static List<PostRequestTemplate> GetTemplates()
        {
            return _templates;
        }

        public static void AddTemplate(PostRequestTemplate template)
        {
            _templates.Add(template);
            SaveTemplates();
        }

        public static void RemoveTemplate(PostRequestTemplate template)
        {
            _templates.Remove(template);
            SaveTemplates();
        }

        private static void SaveTemplates()
        {
            try
            {
                var directory = Path.GetDirectoryName(_templatesFilePath);
                if (!Directory.Exists(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                var json = JsonConvert.SerializeObject(_templates, Formatting.Indented);
                File.WriteAllText(_templatesFilePath, json);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Failed to save POST templates: {ex.Message}");
            }
        }
    }
}


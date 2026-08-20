using System;
using System.Collections.Generic;
using System.Configuration;
using Microsoft.Extensions.Configuration;

namespace BobsBookstoreClassic.Data
{
    public sealed class BookstoreConfiguration
    {
        private static readonly Lazy<BookstoreConfiguration> Lazy =
            new Lazy<BookstoreConfiguration>(() => new BookstoreConfiguration());

        private static BookstoreConfiguration Instance => Lazy.Value;

        private readonly Dictionary<string, string> _appSettings = new Dictionary<string, string>();
        private readonly Dictionary<string, string> _connectionStrings = new Dictionary<string, string>();

        private BookstoreConfiguration()
        {
            // Read from ConfigurationManager (web.config / app.config) when available.
            // On .NET 8 without a config file this will simply produce empty collections;
            // Initialize(IConfiguration) should be called immediately afterwards.
            try
            {
                foreach (string key in ConfigurationManager.AppSettings)
                {
                    var value = ConfigurationManager.AppSettings[key];
                    if (value != null)
                        _appSettings[key] = value;

                    var envValue = Environment.GetEnvironmentVariable(key);
                    if (envValue != null)
                        _appSettings[key] = envValue;
                }

                foreach (ConnectionStringSettings connectionStringSettings in ConfigurationManager.ConnectionStrings)
                {
                    _connectionStrings[connectionStringSettings.Name] =
                        connectionStringSettings.ConnectionString;
                }
            }
            catch
            {
                // Swallow any ConfigurationManager errors on .NET 8 without a config file.
            }
        }

        /// <summary>
        /// Populate settings from ASP.NET Core's IConfiguration.
        /// Call this once at application startup before any GetSetting / GetConnectionString calls.
        /// IConfiguration key separators (":") are converted to "/" to match legacy web.config paths.
        /// </summary>
        public static void Initialize(IConfiguration configuration)
        {
            // Flatten all IConfiguration key-value pairs, converting ":" → "/"
            foreach (var kv in configuration.AsEnumerable())
            {
                if (kv.Value is null) continue;

                var key = kv.Key.Replace(":", "/");
                Instance._appSettings[key] = kv.Value;
            }

            // Connection strings section
            var csSection = configuration.GetSection("ConnectionStrings");
            foreach (var cs in csSection.GetChildren())
            {
                if (cs.Value is not null)
                    Instance._connectionStrings[cs.Key] = cs.Value;
            }
        }

        public static void AddSetting(string key, string value)
        {
            Instance._appSettings[key] = value;
        }

        public static string? GetSetting(string key)
        {
            return Instance._appSettings.TryGetValue(key, out var value) ? value : null;
        }

        public static T? GetSetting<T>(string key)
        {
            if (!Instance._appSettings.TryGetValue(key, out var value)) return default;
            return (T)Convert.ChangeType(value, typeof(T));
        }

        public static void AddConnectionString(string key, string value)
        {
            Instance._connectionStrings[key] = value;
        }

        public static string? GetConnectionString(string key)
        {
            return Instance._connectionStrings.TryGetValue(key, out var value) ? value : null;
        }
    }
}

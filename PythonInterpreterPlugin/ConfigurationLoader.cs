using Microsoft.Extensions.Configuration;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PythonInterpreterPlugin
{
    /// <summary>
    /// Responsible for loading and binding application configuration from appsettings.json.
    /// Provides a centralized way to access typed configuration settings throughout the application.
    /// </summary>
    public class ConfigurationLoader
    {
        /// <summary>
        /// Loads the application settings from the appsettings.json file
        /// and binds them to the <see cref="AppSettings"/> model.
        /// Settings are nested under the "AppSettings" section in the JSON file.
        /// </summary>
        /// <returns>A populated <see cref="AppSettings"/> instance with values from the configuration file.</returns>
        /// <exception cref="FileNotFoundException">Thrown when appsettings.json is not found.</exception>
        public static AppSettings LoadSettings()
        {
            IConfigurationRoot configuration = new ConfigurationBuilder()
                .SetBasePath(AppContext.BaseDirectory)
                .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
                .Build();

            AppSettings settings = configuration.GetSection("AppSettings").Get<AppSettings>() ?? new AppSettings();

            // Validate that essential settings are present
            if (string.IsNullOrWhiteSpace(settings.OpenAI.ApiKey) ||
                settings.OpenAI.ApiKey == "your-openai-api-key-here")
            {
                Console.ForegroundColor = ConsoleColor.Yellow;
                Console.WriteLine("WARNING: OpenAI API key is not configured in appsettings.json.");
                Console.WriteLine("Please set your API key before running the application.");
                Console.ResetColor();
            }

            return settings;
        }
    }
}
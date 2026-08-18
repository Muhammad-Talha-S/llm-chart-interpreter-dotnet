using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PythonInterpreterPlugin
{
    /// <summary>
    /// Represents the root application settings loaded from appsettings.json.
    /// Contains configuration sections for OpenAI and Python environment settings.
    /// </summary>
    public class AppSettings
    {
        /// <summary>
        /// Gets or sets the OpenAI configuration settings including API key and model identifier.
        /// </summary>
        public OpenAISettings OpenAI { get; set; } = new OpenAISettings();

        /// <summary>
        /// Gets or sets the Python environment configuration settings including executable path and timeouts.
        /// </summary>
        public PythonSettings Python { get; set; } = new PythonSettings();
    }

    /// <summary>
    /// Configuration settings for the OpenAI API connection.
    /// </summary>
    public class OpenAISettings
    {
        /// <summary>
        /// Gets or sets the OpenAI API key used for authentication.
        /// </summary>
        public string ApiKey { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the OpenAI model identifier (e.g., "gpt-4o-mini").
        /// </summary>
        public string ModelId { get; set; } = "gpt-4o-mini";
    }

    /// <summary>
    /// Configuration settings for the Python execution environment.
    /// </summary>
    public class PythonSettings
    {
        /// <summary>
        /// Gets or sets the path to the Python executable.
        /// Defaults to "python" which assumes Python is on the system PATH.
        /// </summary>
        public string ExecutablePath { get; set; } = "python";

        /// <summary>
        /// Gets or sets the directory where generated chart images are saved.
        /// </summary>
        public string ScriptOutputDirectory { get; set; } = "output";

        /// <summary>
        /// Gets or sets the maximum time in seconds allowed for Python script execution.
        /// </summary>
        public int ExecutionTimeoutSeconds { get; set; } = 60;
    }
}

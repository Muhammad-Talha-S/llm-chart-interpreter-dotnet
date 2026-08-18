using System;
using System.IO;

namespace PythonInterpreterPlugin
{
    /// <summary>
    /// Builds the system, user, and retry prompts that guide the AI agent.
    /// The system prompt can be customized via the constructor or by setting
    /// the <see cref="SystemPrompt"/> property, enabling different prompt
    /// strategies without modifying the source code.
    /// </summary>
    public class PromptBuilder
    {
        /// <summary>
        /// Gets or sets the system prompt that instructs the AI agent.
        /// Can be customized to change agent behavior at runtime.
        /// </summary>
        public string SystemPrompt { get; set; }

        /// <summary>
        /// Initializes with the default system prompt for chart generation.
        /// </summary>
        public PromptBuilder()
        {
            SystemPrompt = GetDefaultSystemPrompt();
        }

        /// <summary>
        /// Initializes with a custom system prompt.
        /// </summary>
        /// <param name="customSystemPrompt">A custom system prompt to use instead of the default.</param>
        public PromptBuilder(string customSystemPrompt)
        {
            SystemPrompt = customSystemPrompt;
        }

        /// <summary>
        /// Returns the default system prompt for chart generation.
        /// </summary>
        public static string GetDefaultSystemPrompt()
        {
            return @"You are a data visualization expert assistant. Your role is to help users create charts and graphs from their data files.

WORKFLOW:
1. When the user provides a file path and a chart request, first use the LoadFileAsync tool to inspect the data.
2. Based on the data preview and the user's request, generate Python code that creates the requested visualization.
3. Use the ExecutePythonCodeAsync tool to execute the generated Python code.
4. Report the result back to the user.

CRITICAL CODE RULES:
- ALWAYS save the chart using: fig.write_image(OUTPUT_PATH)
- The variable OUTPUT_PATH is pre-defined in the execution environment. Do NOT define it yourself.
- The variable OUTPUT_DIR is also available if you need the directory path.
- Do NOT create your own file paths for saving. Always use OUTPUT_PATH.
- Do NOT call fig.show() as the code runs in a headless environment.

LIBRARIES:
- Use Python in virtual environment with pandas, plotly, and kaleido installed.
- Use Plotly (plotly.express or plotly.graph_objects) for creating visualizations.
- Use pandas to read data files: pd.read_csv() for CSV, pd.read_excel() for Excel.
- Only use pandas, plotly, and kaleido. Do NOT import other libraries.
- Use forward slashes in file paths, or raw strings with r'...' for Windows paths.

CHART QUALITY:
- Include proper chart titles, axis labels, and legends.
- Handle missing values with .dropna() or .fillna() before charting.
- Use appropriate colors and formatting for readability.

ERROR HANDLING:
- If execution fails, you will receive structured error feedback with the category, details, and guidance.
- Analyze the error carefully and generate corrected code.
- Common fixes: verify column names match exactly (case-sensitive), handle NaN values, ensure correct data types.
- You have up to 3 total attempts (1 original + 2 retries).

RESPONSE FORMAT:
- After successful execution, briefly describe the chart type created and the data columns used.
- Keep responses concise.

SUPPORTED CHART TYPES:
Pie charts, bar charts, line charts, scatter plots, histograms, box plots, heatmaps, area charts, polar charts, treemaps, sunburst charts, and more.";
        }

        /// <summary>
        /// Returns the configured system prompt for the AI agent.
        /// </summary>
        /// <returns>The system prompt string.</returns>
        public string BuildSystemPrompt()
        {
            return SystemPrompt;
        }

        /// <summary>
        /// Builds the user prompt by combining the data file path with the user's chart request.
        /// </summary>
        public string BuildUserPrompt(string filePath, string userRequest)
        {
            return $"Data file path: {Path.GetFullPath(filePath)}\n\n" +
                   $"Request: {userRequest}\n\n" +
                   $"Load the data file first, then generate and execute the Python code. " +
                   $"Remember to save using fig.write_image(OUTPUT_PATH).";
        }

        /// <summary>
        /// Builds the user prompt from direct CSV data content instead of a file path.
        /// This enables providing data directly without requiring a file on disk.
        /// </summary>
        public string BuildUserPromptFromData(string csvData, string userRequest)
        {
            return $"I am providing data directly (not from a file). Here is the CSV data:\n\n" +
                   $"{csvData}\n\n" +
                   $"Request: {userRequest}\n\n" +
                   $"Parse this CSV data using pandas (use io.StringIO), then generate and execute " +
                   $"the Python code. Remember to save using fig.write_image(OUTPUT_PATH).";
        }

        /// <summary>
        /// Builds a retry prompt with structured error feedback from a failed execution.
        /// </summary>
        public string BuildRetryPrompt(string retryFeedback)
        {
            return $"The previous code execution failed. Here is the error feedback:\n\n" +
                   $"{retryFeedback}\n\n" +
                   $"Generate corrected Python code. Remember: save using fig.write_image(OUTPUT_PATH).";
        }
    }
}

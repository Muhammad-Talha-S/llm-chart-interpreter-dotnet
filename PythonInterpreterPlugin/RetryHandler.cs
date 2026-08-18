using System.Text.RegularExpressions;

namespace PythonInterpreterPlugin
{
    /// <summary>
    /// Handles execution failures by parsing Python error messages and constructing
    /// structured feedback for the AI agent to generate corrected code.
    /// Manages the retry loop with a configurable maximum number of attempts.
    /// </summary>
    public class RetryHandler
    {
        /// <summary>
        /// The maximum number of retry attempts allowed before giving up.
        /// </summary>
        private readonly int _maxRetries;

        /// <summary>
        /// Tracks the current retry attempt number for the ongoing request.
        /// </summary>
        private int _currentAttempt;

        /// <summary>
        /// Initializes a new instance of the <see cref="RetryHandler"/> class.
        /// </summary>
        /// <param name="maxRetries">The maximum number of retry attempts. Defaults to 2.</param>
        public RetryHandler(int maxRetries = 2)
        {
            _maxRetries = maxRetries;
            _currentAttempt = 0;
        }

        /// <summary>
        /// Gets the current attempt number (0-based).
        /// </summary>
        public int CurrentAttempt => _currentAttempt;

        /// <summary>
        /// Gets the maximum number of retries configured.
        /// </summary>
        public int MaxRetries => _maxRetries;

        /// <summary>
        /// Resets the retry counter to zero. Should be called at the start of each new user request.
        /// </summary>
        public void Reset()
        {
            _currentAttempt = 0;
        }

        /// <summary>
        /// Determines whether another retry attempt is allowed based on the current attempt count.
        /// </summary>
        /// <returns>True if more retries are available; false if the maximum has been reached.</returns>
        public bool CanRetry()
        {
            return _currentAttempt < _maxRetries;
        }

        /// <summary>
        /// Increments the attempt counter and returns the current attempt number.
        /// </summary>
        /// <returns>The updated attempt number after incrementing.</returns>
        public int IncrementAttempt()
        {
            _currentAttempt++;
            return _currentAttempt;
        }

        /// <summary>
        /// Parses a Python error message from a failed execution and constructs a structured
        /// feedback string that helps the AI agent understand what went wrong and how to fix it.
        /// The feedback includes the error category, the specific error, and actionable guidance.
        /// </summary>
        /// <param name="executionResult">The failed execution result containing the error message.</param>
        /// <returns>A structured feedback string formatted for the AI agent to use in its next attempt.</returns>
        public string BuildRetryFeedback(ExecutionResult executionResult)
        {
            string errorMessage = executionResult.ErrorMessage;
            string errorCategory = ClassifyError(errorMessage);
            string guidance = GetGuidanceForError(errorCategory, errorMessage);

            string feedback = $"EXECUTION FAILED (Attempt {_currentAttempt}/{_maxRetries + 1}).\n\n" +
                              $"Error Category: {errorCategory}\n" +
                              $"Error Details: {ExtractPythonTraceback(errorMessage)}\n\n" +
                              $"Guidance: {guidance}\n\n" +
                              $"Previous Code That Failed:\n{executionResult.ExecutedCode}\n\n" +
                              $"Please generate corrected Python code that fixes this error. " +
                              $"Use the ExecutePythonCodeAsync tool to execute the corrected code.";

            return feedback;
        }

        /// <summary>
        /// Classifies a Python error message into a known error category
        /// such as ImportError, KeyError, SyntaxError, etc.
        /// This categorization helps provide targeted fix guidance.
        /// </summary>
        /// <param name="errorMessage">The raw error message from Python stderr.</param>
        /// <returns>A string representing the error category.</returns>
        private string ClassifyError(string errorMessage)
        {
            if (errorMessage.Contains("ModuleNotFoundError") || errorMessage.Contains("ImportError"))
            {
                return "MissingModule";
            }
            if (errorMessage.Contains("KeyError"))
            {
                return "KeyError";
            }
            if (errorMessage.Contains("FileNotFoundError"))
            {
                return "FileNotFound";
            }
            if (errorMessage.Contains("SyntaxError"))
            {
                return "SyntaxError";
            }
            if (errorMessage.Contains("TypeError"))
            {
                return "TypeError";
            }
            if (errorMessage.Contains("ValueError"))
            {
                return "ValueError";
            }
            if (errorMessage.Contains("PermissionError"))
            {
                return "PermissionError";
            }
            if (errorMessage.Contains("timed out"))
            {
                return "Timeout";
            }

            return "Unknown";
        }

        /// <summary>
        /// Provides specific guidance for the AI agent based on the classified error category.
        /// Each category maps to actionable instructions for generating corrected code.
        /// </summary>
        /// <param name="errorCategory">The classified error category.</param>
        /// <param name="errorMessage">The full error message for additional context extraction.</param>
        /// <returns>A guidance string with specific instructions for the AI agent.</returns>
        private string GetGuidanceForError(string errorCategory, string errorMessage)
        {
            switch (errorCategory)
            {
                case "MissingModule":
                    string? moduleName = ExtractModuleName(errorMessage);
                    return $"The module '{moduleName ?? "unknown"}' is not installed. " +
                           $"Use only pandas, plotly, and kaleido which are guaranteed to be available. " +
                           $"Rewrite the code using only these libraries.";

                case "KeyError":
                    string? keyName = ExtractKeyName(errorMessage);
                    return $"The column or key '{keyName ?? "unknown"}' was not found in the data. " +
                           $"Re-check the column names from the data preview and use the exact column names. " +
                           $"Column names are case-sensitive.";

                case "FileNotFound":
                    return "The data file path is incorrect or the file does not exist. " +
                           "Use the exact file path provided in the user's request. " +
                           "Make sure to use forward slashes or raw strings for Windows paths.";

                case "SyntaxError":
                    return "The generated Python code has a syntax error. " +
                           "Check for missing colons, unmatched parentheses, or incorrect indentation. " +
                           "Regenerate the code with correct Python syntax.";

                case "TypeError":
                    return "A type mismatch occurred. This often happens when passing the wrong data type " +
                           "to a Plotly function. Check that numeric columns are being used for values " +
                           "and string columns for labels. Consider using .astype() for type conversion.";

                case "ValueError":
                    return "An invalid value was encountered. Check for NaN/null values in the data " +
                           "and handle them with .dropna() or .fillna() before creating the chart.";

                case "PermissionError":
                    return "Cannot write to the output directory. " +
                           "Make sure to save the file to OUTPUT_DIR which is always writable.";

                case "Timeout":
                    return "The script took too long to execute. " +
                           "Simplify the visualization or reduce the data size with .head() or .sample().";

                default:
                    return "An unexpected error occurred. Review the error details above, " +
                           "fix the issue in the code, and try again.";
            }
        }

        /// <summary>
        /// Extracts the most relevant part of a Python traceback from the full error output.
        /// Returns the last few lines which typically contain the actual error message.
        /// </summary>
        /// <param name="errorMessage">The full stderr output from Python.</param>
        /// <returns>The extracted traceback summary, or the full message if parsing fails.</returns>
        private string ExtractPythonTraceback(string errorMessage)
        {
            string[] lines = errorMessage.Split('\n', StringSplitOptions.RemoveEmptyEntries);

            if (lines.Length <= 3)
            {
                return errorMessage.Trim();
            }

            // Return the last 3 lines which typically contain the error type and message
            string[] lastLines = lines.Skip(Math.Max(0, lines.Length - 3)).ToArray();
            return string.Join("\n", lastLines).Trim();
        }

        /// <summary>
        /// Extracts the module name from a ModuleNotFoundError or ImportError message.
        /// </summary>
        /// <param name="errorMessage">The error message containing the module name.</param>
        /// <returns>The extracted module name, or null if it cannot be determined.</returns>
        private string? ExtractModuleName(string errorMessage)
        {
            // Matches: No module named 'xyz' or No module named "xyz"
            Match match = Regex.Match(errorMessage, @"No module named ['""]([^'""]+)['""]");
            return match.Success ? match.Groups[1].Value : null;
        }

        /// <summary>
        /// Extracts the key name from a KeyError message.
        /// </summary>
        /// <param name="errorMessage">The error message containing the key name.</param>
        /// <returns>The extracted key name, or null if it cannot be determined.</returns>
        private string? ExtractKeyName(string errorMessage)
        {
            // Matches: KeyError: 'column_name' or KeyError: "column_name"
            Match match = Regex.Match(errorMessage, @"KeyError: ['""]([^'""]+)['""]");
            return match.Success ? match.Groups[1].Value : null;
        }
    }
}
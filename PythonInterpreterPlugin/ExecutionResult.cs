namespace PythonInterpreterPlugin
{
    /// <summary>
    /// Represents the result of a Python script execution.
    /// Contains information about whether the execution succeeded,
    /// the output file path, and any error messages encountered.
    /// </summary>
    public class ExecutionResult
    {
        /// <summary>
        /// Gets or sets a value indicating whether the Python script executed successfully.
        /// </summary>
        public bool IsSuccess { get; set; }

        /// <summary>
        /// Gets or sets the file path of the generated chart image.
        /// This is populated only when <see cref="IsSuccess"/> is true.
        /// </summary>
        public string OutputFilePath { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the standard output produced by the Python script during execution.
        /// </summary>
        public string StandardOutput { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the error message if the execution failed.
        /// Contains the standard error output from the Python process.
        /// </summary>
        public string ErrorMessage { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the Python code that was executed.
        /// Useful for debugging and logging purposes.
        /// </summary>
        public string ExecutedCode { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the execution duration in milliseconds.
        /// </summary>
        public long ExecutionTimeMs { get; set; }

        /// <summary>
        /// Returns a formatted string representation of the execution result.
        /// </summary>
        /// <returns>A human-readable summary of the execution outcome.</returns>
        public override string ToString()
        {
            if (IsSuccess)
            {
                return $"Execution succeeded in {ExecutionTimeMs}ms. Chart saved to: {OutputFilePath}";
            }
            return $"Execution failed after {ExecutionTimeMs}ms. Error: {ErrorMessage}";
        }
    }
}

using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Text;
using System.Threading.Tasks;

namespace PythonInterpreterPlugin
{
    /// <summary>
    /// Provides a command-line execution tool that can be registered with an AI agent.
    /// The agent uses this tool to execute shell commands on the host system,
    /// enabling autonomous tasks such as verifying Python installation,
    /// checking package versions, and installing missing dependencies.
    /// </summary>
    public class CommandLinePlugin
    {
        /// <summary>
        /// Executes a command-line operation on the host system using cmd.exe.
        /// The command output (stdout) is captured and returned as a string.
        /// If the command fails (non-zero exit code), the error output (stderr)
        /// and exit code are appended to the result.
        /// </summary>
        /// <param name="command">
        /// The command-line string to execute. This is passed to cmd.exe as "/C {command}".
        /// Examples: "python --version", "pip install kaleido", "pip list".
        /// </param>
        /// <returns>
        /// The combined standard output of the command. If the command failed,
        /// the standard error and exit code are appended to the result.
        /// </returns>
        [Description("Executes the commandline operation.")]
        public static async Task<string> ExecuteAsync(
            [Description("The commandline")] string command)
        {
            var process = new Process
            {
                StartInfo = new ProcessStartInfo
                {
                    FileName = "cmd.exe",
                    Arguments = $"/C {command}",
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    StandardOutputEncoding = Encoding.UTF8,
                    StandardErrorEncoding = Encoding.UTF8
                }
            };

            var output = new StringBuilder();
            var error = new StringBuilder();

            // Capture stdout asynchronously to prevent deadlocks
            process.OutputDataReceived += (sender, e) =>
            {
                if (!string.IsNullOrEmpty(e.Data))
                    output.AppendLine(e.Data);
            };

            // Capture stderr asynchronously to prevent deadlocks
            process.ErrorDataReceived += (sender, e) =>
            {
                if (!string.IsNullOrEmpty(e.Data))
                    error.AppendLine(e.Data);
            };

            process.Start();

            process.BeginOutputReadLine();
            process.BeginErrorReadLine();

            await process.WaitForExitAsync();

            string result = output.ToString();

            // Append error information if the command failed
            if (process.ExitCode != 0)
            {
                string err = error.ToString();
                if (!string.IsNullOrEmpty(err))
                {
                    result += "\n\nERROR:\n" + err;
                }
                result += $"\n\n(Exit code: {process.ExitCode})";
            }

            return result.Trim();
        }
    }
}
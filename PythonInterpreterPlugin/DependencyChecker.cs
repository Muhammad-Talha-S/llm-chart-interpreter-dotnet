using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PythonInterpreterPlugin
{
    /// <summary>
    /// Checks that the Python runtime and all required Python libraries
    /// are installed on the system before the application attempts to execute any scripts.
    /// Automatically installs missing packages using pip.
    /// Provides detailed feedback about dependency status to help with environment setup.
    /// </summary>
    public class DependencyChecker
    {
        private readonly IChatClient? _chatClient;

        /// <summary>
        /// The path to the Python executable to check.
        /// </summary>
        private readonly string _pythonPath;

        /// <summary>
        /// The list of Python packages required for chart generation.
        /// </summary>
        private readonly string[] _requiredPackages = { "pandas", "plotly", "kaleido" };

        /// <summary>
        /// Maximum number of follow-up iterations to prevent infinite agent loops.
        /// </summary>
        private const int MaxIterations = 10;

        /// <summary>
        /// Initializes a new instance of the <see cref="DependencyChecker"/> class.
        /// </summary>
        /// <param name="pythonPath">The path to the Python executable.</param>
        /// <param name="chatClient">Optional chat client for AI-assisted environment verification.</param>
        public DependencyChecker(string pythonPath, IChatClient? chatClient = null)
        {
            _chatClient = chatClient;
            _pythonPath = pythonPath;
        }

        /// <summary>
        /// Uses an AI agent to interpret a natural-language command, translate it into CLI commands,
        /// execute them via <see cref="CommandLinePlugin.ExecuteAsync"/>, and loop the results back
        /// into the agent until the original task is completed or the maximum iteration count is reached.
        /// </summary>
        /// <param name="command">A natural-language description of the task to accomplish via CLI.</param>
        /// <returns>True if the agent completed the task successfully; false otherwise.</returns>
        /// <exception cref="InvalidOperationException">Thrown when no chat client is available.</exception>
        public async Task<bool> VerifyEnvironmentAsync(string command)
        {
            if (_chatClient == null)
                throw new InvalidOperationException("Chat client is not available for environment verification.");

            AIAgent agent = _chatClient.AsAIAgent(
                name: "CommandLineExecAgent",
                instructions: """
                    You are an agent that uses the command line to solve tasks described by the user.
                    
                    Rules:
                    1. Translate the user's request into one or more CLI commands and execute them using the provided tool.
                    2. After each command execution, inspect the output carefully.
                    3. If a command fails or produces an error, analyze the error and try an alternative approach.
                    4. Continue executing commands until the original task is fully completed.
                    5. When the task is done, respond with a short summary starting with "DONE:" followed by what was accomplished.
                    6. If the task cannot be completed, respond with "FAILED:" followed by the reason.
                    """,
                tools:
                [
                    AIFunctionFactory.Create(CommandLinePlugin.ExecuteAsync),
                ]
            );

            // Create a session to maintain conversation history across iterations
            AgentSession session = await agent.CreateSessionAsync();

            // Initial request — RunAsync handles the internal tool-call loop automatically
            AgentResponse response = await agent.RunAsync(command, session);

            // If the agent needs additional iterations (multi-step tasks)
            int iteration = 0;
            while (iteration < MaxIterations)
            {
                string responseText = response.Text ?? string.Empty;

                // Agent signals completion
                if (responseText.StartsWith("DONE:", StringComparison.OrdinalIgnoreCase))
                {
                    Debug.WriteLine($"DependencyChecker agent completed: {responseText}");
                    Console.ForegroundColor = ConsoleColor.Green;
                    Console.WriteLine($"  {responseText}");
                    Console.ResetColor();
                    return true;
                }

                // Agent signals failure
                if (responseText.StartsWith("FAILED:", StringComparison.OrdinalIgnoreCase))
                {
                    Debug.WriteLine($"DependencyChecker agent failed: {responseText}");
                    Console.ForegroundColor = ConsoleColor.Red;
                    Console.WriteLine($"  {responseText}");
                    Console.ResetColor();
                    return false;
                }

                // Agent returned a response but hasn't signaled done/failed yet
                iteration++;
                Debug.WriteLine($"DependencyChecker agent iteration {iteration}/{MaxIterations}...");

                response = await agent.RunAsync(
                    "Continue working on the original task. If it is complete, respond starting with 'DONE:'. " +
                    "If it cannot be completed, respond starting with 'FAILED:'.",
                    session);
            }

            // Exhausted max iterations
            Debug.WriteLine($"DependencyChecker agent reached max iterations ({MaxIterations}). Last response: {response.Text}");
            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.WriteLine($"  Agent reached max iterations ({MaxIterations}). Last response: {response.Text}");
            Console.ResetColor();

            return response.Text?.StartsWith("DONE:", StringComparison.OrdinalIgnoreCase) == true;
        }

        /// <summary>
        /// Performs a full environment verification by checking that Python is installed
        /// and all required packages are available. Automatically installs missing packages.
        /// </summary>
        /// <returns>True if all dependencies are satisfied; false otherwise.</returns>
        /// <exception cref="InvalidOperationException">
        /// Thrown when the Python executable cannot be found at the configured path.
        /// </exception>
        public async Task<bool> VerifyEnvironmentAsync()
        {
            Debug.WriteLine("DependencyChecker: Starting environment verification...");

            // Check if Python is installed — throws if not found
            string pythonVersion = await GetPythonVersionAsync();
            Console.WriteLine($"  Python version: {pythonVersion.Trim()}");

            // Check and auto-install each required package
            bool allPackagesReady = true;
            foreach (string package in _requiredPackages)
            {
                bool isInstalled = await CheckPackageInstalledAsync(package);
                if (isInstalled)
                {
                    Console.WriteLine($"  {package}: installed");
                }
                else
                {
                    Console.ForegroundColor = ConsoleColor.Yellow;
                    Console.WriteLine($"  {package}: not found — installing...");
                    Console.ResetColor();

                    bool installed = await InstallPackageAsync(package);
                    if (installed)
                    {
                        Console.ForegroundColor = ConsoleColor.Green;
                        Console.WriteLine($"  {package}: installed successfully");
                        Console.ResetColor();
                    }
                    else
                    {
                        Console.ForegroundColor = ConsoleColor.Red;
                        Console.WriteLine($"  {package}: INSTALLATION FAILED — run 'pip install {package}' manually");
                        Console.ResetColor();
                        allPackagesReady = false;
                    }
                }
            }

            if (allPackagesReady)
                Console.WriteLine("  All dependencies verified successfully.");

            return allPackagesReady;
        }

        /// <summary>
        /// Retrieves the installed Python version by running 'python --version'.
        /// </summary>
        /// <returns>The Python version string (e.g., "Python 3.12.10").</returns>
        /// <exception cref="InvalidOperationException">
        /// Thrown when Python is not found at the configured path or cannot be executed.
        /// The exception message includes the attempted path and the underlying error.
        /// </exception>
        private async Task<string> GetPythonVersionAsync()
        {
            try
            {
                ProcessStartInfo startInfo = new ProcessStartInfo
                {
                    FileName = _pythonPath,
                    Arguments = "--version",
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    UseShellExecute = false,
                    CreateNoWindow = true
                };

                using Process process = new Process();
                process.StartInfo = startInfo;
                process.Start();

                // Python --version outputs to stdout in newer versions, stderr in older
                string output = await process.StandardOutput.ReadToEndAsync();
                string error = await process.StandardError.ReadToEndAsync();

                await process.WaitForExitAsync();

                string version = !string.IsNullOrWhiteSpace(output) ? output : error;

                if (string.IsNullOrWhiteSpace(version))
                {
                    throw new InvalidOperationException(
                        $"Python at '{_pythonPath}' returned no version information. " +
                        "The executable may be corrupt or incompatible.");
                }

                Debug.WriteLine($"DependencyChecker: Python version detected: {version.Trim()}");
                return version;
            }
            catch (System.ComponentModel.Win32Exception ex)
            {
                // Win32Exception is thrown when the executable is not found
                throw new InvalidOperationException(
                    $"Python not found at '{_pythonPath}'. " +
                    "Please install Python or update the path in appsettings.json.", ex);
            }
            catch (InvalidOperationException)
            {
                // Re-throw our own exceptions without wrapping
                throw;
            }
            catch (Exception ex)
            {
                // Any other unexpected error (permissions, etc.) — propagate with context
                throw new InvalidOperationException(
                    $"Failed to execute Python at '{_pythonPath}': {ex.Message}", ex);
            }
        }

        /// <summary>
        /// Checks whether a specific Python package is installed by attempting to import it.
        /// </summary>
        /// <param name="packageName">The name of the Python package to check.</param>
        /// <returns>True if the package is installed and importable; false otherwise.</returns>
        private async Task<bool> CheckPackageInstalledAsync(string packageName)
        {
            try
            {
                ProcessStartInfo startInfo = new ProcessStartInfo
                {
                    FileName = _pythonPath,
                    Arguments = $"-c \"import {packageName}\"",
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    UseShellExecute = false,
                    CreateNoWindow = true
                };

                using Process process = new Process();
                process.StartInfo = startInfo;
                process.Start();

                await process.WaitForExitAsync();

                Debug.WriteLine($"DependencyChecker: Package '{packageName}' check — exit code {process.ExitCode}");
                return process.ExitCode == 0;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"DependencyChecker: Error checking package '{packageName}': {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// Attempts to install a missing Python package using pip.
        /// </summary>
        /// <param name="packageName">The name of the Python package to install.</param>
        /// <returns>True if the installation succeeded; false otherwise.</returns>
        private async Task<bool> InstallPackageAsync(string packageName)
        {
            try
            {
                Debug.WriteLine($"DependencyChecker: Installing package '{packageName}'...");

                ProcessStartInfo startInfo = new ProcessStartInfo
                {
                    FileName = _pythonPath,
                    Arguments = $"-m pip install {packageName}",
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    UseShellExecute = false,
                    CreateNoWindow = true
                };

                using Process process = new Process();
                process.StartInfo = startInfo;
                process.Start();

                string output = await process.StandardOutput.ReadToEndAsync();
                string error = await process.StandardError.ReadToEndAsync();

                await process.WaitForExitAsync();

                if (process.ExitCode == 0)
                {
                    Debug.WriteLine($"DependencyChecker: Package '{packageName}' installed successfully.");
                    return true;
                }
                else
                {
                    Debug.WriteLine($"DependencyChecker: pip install '{packageName}' failed (exit code {process.ExitCode}): {error}");
                    return false;
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"DependencyChecker: Error installing package '{packageName}': {ex.Message}");
                return false;
            }
        }
    }
}
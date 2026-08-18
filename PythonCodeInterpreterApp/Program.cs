using PythonInterpreterPlugin;
using System.ComponentModel;
using System.Text;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using OpenAI;

namespace PythonCodeInterpreterApp
{
    /// <summary>
    /// Entry point for the Python Code Interpreter application.
    /// Orchestrates the interaction between the user, the AI agent, and the Python code execution tools
    /// to generate data visualizations from natural language prompts.
    /// Supports multi-turn conversations using AgentSession for iterative chart refinement.
    /// </summary>
    internal class Program
    {
        /// <summary>
        /// Main method that initializes the application, configures the AI agent with tools,
        /// and runs the interactive console loop for chart generation.
        /// </summary>
        /// <param name="args">Command-line arguments (not used).</param>
        static async Task Main(string[] args)
        {
            ConsoleHelper.PrintHeader();

            // ── Step 1: Load Configuration ──
            ConsoleHelper.PrintStep(1, "Loading Configuration");
            AppSettings settings = ConfigurationLoader.LoadSettings();
            ConsoleHelper.PrintInfo($"Model: {settings.OpenAI.ModelId}  |  Python: {settings.Python.ExecutablePath}  |  Timeout: {settings.Python.ExecutionTimeoutSeconds}s");
            Console.WriteLine();

            // Validate API key before attempting to create the client
            if (string.IsNullOrWhiteSpace(settings.OpenAI.ApiKey) ||
                settings.OpenAI.ApiKey == "your-openai-api-key-here")
            {
                ConsoleHelper.PrintError("OpenAI API key is not configured.");
                ConsoleHelper.PrintError("Please set your API key in appsettings.json under AppSettings > OpenAI > ApiKey.");
                return;
            }

            IChatClient chatClient;
            try
            {
                chatClient = new OpenAIClient(settings.OpenAI.ApiKey)
                    .GetChatClient(settings.OpenAI.ModelId)
                    .AsIChatClient();
            }
            catch (Exception ex)
            {
                ConsoleHelper.PrintError($"Failed to initialize OpenAI client: {ex.Message}");
                ConsoleHelper.PrintError("Please verify your API key and model ID in appsettings.json.");
                return;
            }

            // ── Step 2: Verify Python Environment ──
            ConsoleHelper.PrintStep(2, "Verifying Python Environment");
            DependencyChecker dependencyChecker = new DependencyChecker(settings.Python.ExecutablePath, chatClient);

            try
            {
                bool pythonReady = await dependencyChecker.VerifyEnvironmentAsync(
                    "Verify that Python and required packages **pandas**, **plotly**, **kaleido** are installed. " +
                    "If some package or even python is/are not installed, install them.");

                if (!pythonReady)
                {
                    ConsoleHelper.PrintError("Python environment is not properly configured.");
                    ConsoleHelper.PrintError("Install: pip install pandas plotly kaleido");
                    return;
                }
            }
            catch (InvalidOperationException ex)
            {
                ConsoleHelper.PrintError($"Environment verification failed: {ex.Message}");
                return;
            }
            catch (Exception ex)
            {
                // If AI-powered verification fails (e.g., API error), fall back to manual check
                ConsoleHelper.PrintWarning($"AI-powered check failed ({ex.Message}). Falling back to manual verification...");

                DependencyChecker fallbackChecker = new DependencyChecker(settings.Python.ExecutablePath);
                try
                {
                    bool pythonReady = await fallbackChecker.VerifyEnvironmentAsync();
                    if (!pythonReady)
                    {
                        ConsoleHelper.PrintError("Python environment is not properly configured.");
                        ConsoleHelper.PrintError("Install: pip install pandas plotly kaleido");
                        return;
                    }
                }
                catch (InvalidOperationException fallbackEx)
                {
                    ConsoleHelper.PrintError($"Python not found: {fallbackEx.Message}");
                    return;
                }
            }
            Console.WriteLine();

            // ── Step 3: Initialize AI Agent ──
            ConsoleHelper.PrintStep(3, "Initializing AI Agent");

            PythonExecutor pythonExecutor = new PythonExecutor(
                settings.Python.ExecutablePath,
                settings.Python.ScriptOutputDirectory,
                settings.Python.ExecutionTimeoutSeconds
            );
            FileLoader fileLoader = new FileLoader();
            RetryHandler retryHandler = new RetryHandler(maxRetries: 2);
            PromptBuilder promptBuilder = new PromptBuilder();
            ChartOutputHandler chartOutputHandler = new ChartOutputHandler(settings.Python.ScriptOutputDirectory);

            AIAgent agent = chatClient.AsAIAgent(
                name: "ChartGenerationAgent",
                instructions: promptBuilder.BuildSystemPrompt(),
                tools:
                [
                    AIFunctionFactory.Create(fileLoader.LoadFileAsync),
                    AIFunctionFactory.Create(pythonExecutor.ExecutePythonCodeAsync)
                ]
            );

            ConsoleHelper.PrintSuccess("Agent initialized and ready.");
            Console.WriteLine();

            // ── Interactive Loop ──
            ConsoleHelper.PrintUsageInstructions();

            while (true)
            {
                Console.WriteLine();

                // ── Get file path or inline data ──
                Console.ForegroundColor = ConsoleColor.White;
                Console.Write("  Data File Path (or 'inline' for direct data): ");
                Console.ResetColor();
                string? input = Console.ReadLine()?.Trim();

                if (string.IsNullOrEmpty(input) || input.Equals("exit", StringComparison.OrdinalIgnoreCase))
                    break;

                string userMessage;
                bool isInlineMode = input.Equals("inline", StringComparison.OrdinalIgnoreCase);

                if (isInlineMode)
                {
                    // ── Inline data mode: user pastes CSV data directly ──
                    Console.ForegroundColor = ConsoleColor.Cyan;
                    Console.WriteLine("  Paste your CSV data below (press Enter twice to finish):");
                    Console.ResetColor();

                    StringBuilder csvBuilder = new StringBuilder();
                    string? line;
                    while ((line = Console.ReadLine()) != null)
                    {
                        if (string.IsNullOrWhiteSpace(line))
                            break;
                        csvBuilder.AppendLine(line);
                    }

                    string csvData = csvBuilder.ToString().Trim();
                    if (string.IsNullOrWhiteSpace(csvData))
                    {
                        ConsoleHelper.PrintError("No data provided.");
                        continue;
                    }

                    // Show preview of loaded data
                    string dataPreview = await fileLoader.LoadDataAsync(csvData);
                    Console.ForegroundColor = ConsoleColor.DarkGray;
                    Console.WriteLine(dataPreview);
                    Console.ResetColor();

                    // Get chart request
                    Console.ForegroundColor = ConsoleColor.White;
                    Console.Write("  Chart Request:  ");
                    Console.ResetColor();
                    string? userPrompt = Console.ReadLine()?.Trim();

                    if (string.IsNullOrEmpty(userPrompt) || userPrompt.Equals("exit", StringComparison.OrdinalIgnoreCase))
                        break;

                    userMessage = promptBuilder.BuildUserPromptFromData(csvData, userPrompt);
                }
                else
                {
                    // ── File mode: standard file-based flow ──
                    if (!File.Exists(input))
                    {
                        ConsoleHelper.PrintError($"File not found: {input}");
                        continue;
                    }

                    Console.ForegroundColor = ConsoleColor.White;
                    Console.Write("  Chart Request:  ");
                    Console.ResetColor();
                    string? userPrompt = Console.ReadLine()?.Trim();

                    if (string.IsNullOrEmpty(userPrompt) || userPrompt.Equals("exit", StringComparison.OrdinalIgnoreCase))
                        break;

                    userMessage = promptBuilder.BuildUserPrompt(input, userPrompt);
                }

                // Create a new session for this conversation
                AgentSession session = await agent.CreateSessionAsync();

                // Process initial request
                Console.WriteLine();
                ConsoleHelper.PrintSeparator();
                await ProcessAgentRequest(agent, session, userMessage, pythonExecutor, retryHandler, chartOutputHandler, promptBuilder);

                // ── Modification Loop ──
                while (true)
                {
                    ConsoleHelper.PrintModifyPrompt();

                    Console.ForegroundColor = ConsoleColor.White;
                    Console.Write("  Modify Chart:   ");
                    Console.ResetColor();
                    string? modifyInput = Console.ReadLine()?.Trim();

                    if (string.IsNullOrEmpty(modifyInput) || modifyInput.Equals("exit", StringComparison.OrdinalIgnoreCase))
                    {
                        Console.WriteLine();
                        ConsoleHelper.PrintSuccess("Goodbye!");
                        return;
                    }

                    if (modifyInput.Equals("new", StringComparison.OrdinalIgnoreCase))
                    {
                        ConsoleHelper.PrintInfo("Starting new session...");
                        break;
                    }

                    // Send modification within the same session
                    Console.WriteLine();
                    ConsoleHelper.PrintSeparator();
                    string modifyMessage = $"Modify the previous chart: {modifyInput}\n" +
                                           $"Generate and execute updated Python code. Save using fig.write_image(OUTPUT_PATH).";

                    await ProcessAgentRequest(agent, session, modifyMessage, pythonExecutor, retryHandler, chartOutputHandler, promptBuilder);
                }
            }

            Console.WriteLine();
            ConsoleHelper.PrintSuccess("Goodbye!");
        }

        /// <summary>
        /// Processes a single agent request including retry logic, code display,
        /// result display, and automatic chart opening.
        /// Used for both initial chart generation and modifications.
        /// </summary>
        /// <param name="agent">The AI agent to process the request.</param>
        /// <param name="session">The conversation session for multi-turn context.</param>
        /// <param name="userMessage">The user's message to send to the agent.</param>
        /// <param name="pythonExecutor">The Python executor to check results from.</param>
        /// <param name="retryHandler">The retry handler for managing failed attempts.</param>
        /// <param name="chartOutputHandler">The output handler for opening generated charts.</param>
        /// <param name="promptBuilder">The prompt builder for constructing retry prompts.</param>
        private static async Task ProcessAgentRequest(
            AIAgent agent,
            AgentSession session,
            string userMessage,
            PythonExecutor pythonExecutor,
            RetryHandler retryHandler,
            ChartOutputHandler chartOutputHandler,
            PromptBuilder promptBuilder)
        {
            try
            {
                retryHandler.Reset();
                ConsoleHelper.PrintInfo("Processing...");

                // Run the agent with session for conversation memory
                AgentResponse response = await agent.RunAsync(userMessage, session);
                ExecutionResult lastResult = pythonExecutor.LastExecutionResult;

                // Retry loop if execution failed
                while (!lastResult.IsSuccess &&
                       !string.IsNullOrEmpty(lastResult.ErrorMessage) &&
                       retryHandler.CanRetry())
                {
                    int attempt = retryHandler.IncrementAttempt();
                    ConsoleHelper.PrintWarning($"Retry {attempt}/{retryHandler.MaxRetries} - sending error feedback to agent...");

                    string retryFeedback = retryHandler.BuildRetryFeedback(lastResult);
                    string retryPrompt = promptBuilder.BuildRetryPrompt(retryFeedback);

                    response = await agent.RunAsync(retryPrompt, session);
                    lastResult = pythonExecutor.LastExecutionResult;
                }

                // Display generated Python code
                Console.WriteLine();
                if (!string.IsNullOrWhiteSpace(pythonExecutor.LastExecutedCode))
                {
                    ConsoleHelper.PrintSection("Generated Python Code");
                    ConsoleHelper.DisplayPythonCode(pythonExecutor.LastExecutedCode);
                }

                // Display execution result
                Console.WriteLine();
                ConsoleHelper.PrintSection("Result");

                if (lastResult.IsSuccess && !string.IsNullOrEmpty(lastResult.OutputFilePath) && File.Exists(lastResult.OutputFilePath))
                {
                    ConsoleHelper.PrintSuccess($"Chart created in {lastResult.ExecutionTimeMs}ms");

                    if (retryHandler.CurrentAttempt > 0)
                        ConsoleHelper.PrintInfo($"Succeeded after {retryHandler.CurrentAttempt} retry(s)");

                    Console.ForegroundColor = ConsoleColor.Cyan;
                    Console.WriteLine($"     File: {lastResult.OutputFilePath}");
                    Console.ResetColor();

                    // Auto-open the chart
                    chartOutputHandler.OpenChart(lastResult.OutputFilePath);
                }
                else if (!lastResult.IsSuccess)
                {
                    ConsoleHelper.PrintError("Chart generation failed after all attempts.");
                    string lastLine = lastResult.ErrorMessage.Trim().Split('\n').LastOrDefault() ?? "Unknown error";
                    ConsoleHelper.PrintInfo($"Error: {lastLine}");
                }

                // Display agent's response
                Console.WriteLine();
                ConsoleHelper.PrintSection("Agent Response");
                Console.ForegroundColor = ConsoleColor.White;
                Console.WriteLine($"     {response.Text}");
                Console.ResetColor();
            }
            catch (Exception ex)
            {
                ConsoleHelper.PrintError($"Error: {ex.Message}");
            }

            Console.WriteLine();
            ConsoleHelper.PrintSeparator();
        }
    }
}
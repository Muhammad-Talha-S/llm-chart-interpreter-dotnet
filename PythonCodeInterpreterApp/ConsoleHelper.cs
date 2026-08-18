using PythonInterpreterPlugin;
namespace PythonCodeInterpreterApp
{
    /// <summary>
    /// Provides centralized console output formatting methods for the application.
    /// All user-facing console messages are routed through this class to ensure
    /// consistent styling and a clean, professional terminal appearance.
    /// </summary>
    public static class ConsoleHelper
    {
        /// <summary>
        /// Displays the application header banner at startup.
        /// </summary>
        public static void PrintHeader()
        {
            Console.ForegroundColor = ConsoleColor.Cyan;
            Console.WriteLine("+--------------------------------------------------------------+");
            Console.WriteLine("|   Python Code Interpreter for Automated Chart Creation       |");
            Console.WriteLine("|   Using Large Language Models (LLM) & Microsoft Agent FW     |");
            Console.WriteLine("+--------------------------------------------------------------+");
            Console.ResetColor();
            Console.WriteLine();
        }

        /// <summary>
        /// Displays a numbered step header during application initialization.
        /// </summary>
        /// <param name="stepNumber">The step number to display.</param>
        /// <param name="title">The title of the step.</param>
        public static void PrintStep(int stepNumber, string title)
        {
            Console.ForegroundColor = ConsoleColor.Cyan;
            Console.WriteLine($"  [{stepNumber}] {title}");
            Console.ResetColor();
        }

        /// <summary>
        /// Displays a sub-step or section header with an arrow prefix.
        /// </summary>
        /// <param name="title">The title of the sub-step.</param>
        public static void PrintSection(string title)
        {
            Console.ForegroundColor = ConsoleColor.Cyan;
            Console.WriteLine($"  >> {title}");
            Console.ResetColor();
        }

        /// <summary>
        /// Displays a gray informational line, used for configuration details and status info.
        /// </summary>
        /// <param name="message">The information to display.</param>
        public static void PrintInfo(string message)
        {
            Console.ForegroundColor = ConsoleColor.DarkGray;
            Console.WriteLine($"     {message}");
            Console.ResetColor();
        }

        /// <summary>
        /// Displays a green success message.
        /// </summary>
        /// <param name="message">The success message.</param>
        public static void PrintSuccess(string message)
        {
            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine($"  [OK] {message}");
            Console.ResetColor();
        }

        /// <summary>
        /// Displays a red error message.
        /// </summary>
        /// <param name="message">The error message.</param>
        public static void PrintError(string message)
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine($"  [X] {message}");
            Console.ResetColor();
        }

        /// <summary>
        /// Displays a yellow warning message.
        /// </summary>
        /// <param name="message">The warning message.</param>
        public static void PrintWarning(string message)
        {
            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.WriteLine($"  [!] {message}");
            Console.ResetColor();
        }

        /// <summary>
        /// Displays the usage instructions and available commands after initialization.
        /// Uses only ASCII characters for terminal compatibility.
        /// </summary>
        public static void PrintUsageInstructions()
        {
            Console.ForegroundColor = ConsoleColor.White;
            Console.WriteLine("================================================================");
            Console.WriteLine("  Ready! Provide a data file and describe the chart you want.");
            Console.WriteLine("  After a chart is generated, you can refine it by typing");
            Console.WriteLine("  changes like 'change colors to blue' or 'add a legend'.");
            Console.WriteLine();
            Console.WriteLine("  Commands:");
            Console.WriteLine("    inline - paste CSV data directly instead of a file");
            Console.WriteLine("    new    - start with a new data file");
            Console.WriteLine("    exit   - quit the application");
            Console.WriteLine("================================================================");
            Console.ResetColor();
        }

        /// <summary>
        /// Displays the modification prompt that appears after a chart is generated.
        /// Uses only ASCII characters for terminal compatibility.
        /// </summary>
        public static void PrintModifyPrompt()
        {
            Console.WriteLine();
            Console.ForegroundColor = ConsoleColor.DarkYellow;
            Console.WriteLine("  +----------------------------------------------------------+");
            Console.WriteLine("  | You can now modify this chart. Type your changes, or:     |");
            Console.WriteLine("  |   'new'  - work with a new data file                      |");
            Console.WriteLine("  |   'exit' - quit the application                           |");
            Console.WriteLine("  +----------------------------------------------------------+");
            Console.ResetColor();
        }

        /// <summary>
        /// Displays a horizontal separator line to visually divide sections.
        /// </summary>
        public static void PrintSeparator()
        {
            Console.ForegroundColor = ConsoleColor.DarkGray;
            Console.WriteLine("  -------- -------- -------- -------- -------- --------");
            Console.ResetColor();
        }

        /// <summary>
        /// Displays Python code in a bordered format with basic syntax coloring.
        /// Import statements are shown in magenta, comments in green, code in yellow.
        /// </summary>
        /// <param name="code">The Python code to display.</param>
        public static void DisplayPythonCode(string code)
        {
            Console.ForegroundColor = ConsoleColor.DarkGray;
            Console.WriteLine("     +--- Python Code ------------------------------------+");
            Console.ResetColor();

            string[] lines = code.Split('\n');
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i].TrimEnd('\r');

                Console.ForegroundColor = ConsoleColor.DarkGray;
                Console.Write("     | ");

                // Basic syntax coloring
                if (line.TrimStart().StartsWith("import ") || line.TrimStart().StartsWith("from "))
                {
                    Console.ForegroundColor = ConsoleColor.Magenta;
                }
                else if (line.TrimStart().StartsWith("#"))
                {
                    Console.ForegroundColor = ConsoleColor.DarkGreen;
                }
                else
                {
                    Console.ForegroundColor = ConsoleColor.Yellow;
                }

                Console.WriteLine(line);
                Console.ResetColor();
            }

            Console.ForegroundColor = ConsoleColor.DarkGray;
            Console.WriteLine("     +---------------------------------------------------+");
            Console.ResetColor();
        }
    }
}
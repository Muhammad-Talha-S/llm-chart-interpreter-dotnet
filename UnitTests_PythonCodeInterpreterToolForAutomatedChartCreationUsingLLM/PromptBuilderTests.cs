using PythonInterpreterPlugin;

namespace UnitTests_PythonCodeInterpreter
{
    /// <summary>
    /// Unit tests for the <see cref="PromptBuilder"/> class.
    /// Tests the construction of system prompts and user prompts
    /// to ensure they contain the required instructions and context.
    /// </summary>
    [TestClass]
    public sealed class PromptBuilderTests
    {
        /// <summary>
        /// The PromptBuilder instance used across all tests.
        /// </summary>
        private PromptBuilder _promptBuilder = null!;

        /// <summary>
        /// Creates a new PromptBuilder before each test.
        /// </summary>
        [TestInitialize]
        public void Setup()
        {
            _promptBuilder = new PromptBuilder();
        }

        /// <summary>
        /// Tests that the system prompt contains essential instructions about using Plotly.
        /// </summary>
        [TestMethod]
        public void BuildSystemPrompt_ContainsPlotlyInstructions()
        {
            // Act
            string systemPrompt = _promptBuilder.BuildSystemPrompt();

            // Assert
            StringAssert.Contains(systemPrompt, "Plotly");
        }

        /// <summary>
        /// Tests that the system prompt contains instructions about using pandas for data reading.
        /// </summary>
        [TestMethod]
        public void BuildSystemPrompt_ContainsPandasInstructions()
        {
            // Act
            string systemPrompt = _promptBuilder.BuildSystemPrompt();

            // Assert
            StringAssert.Contains(systemPrompt, "pandas");
            StringAssert.Contains(systemPrompt, "pd.read_csv()");
            StringAssert.Contains(systemPrompt, "pd.read_excel()");
        }

        /// <summary>
        /// Tests that the system prompt instructs the LLM not to call fig.show()
        /// since the code runs in a headless environment.
        /// </summary>
        [TestMethod]
        public void BuildSystemPrompt_ContainsFigShowRestriction()
        {
            // Act
            string systemPrompt = _promptBuilder.BuildSystemPrompt();

            // Assert
            StringAssert.Contains(systemPrompt, "fig.show()");
        }

        /// <summary>
        /// Tests that the system prompt references the agent tool names.
        /// </summary>
        [TestMethod]
        public void BuildSystemPrompt_ContainsToolReferences()
        {
            // Act
            string systemPrompt = _promptBuilder.BuildSystemPrompt();

            // Assert
            StringAssert.Contains(systemPrompt, "LoadFileAsync");
            StringAssert.Contains(systemPrompt, "ExecutePythonCodeAsync");
        }

        /// <summary>
        /// Tests that the system prompt mentions saving charts with fig.write_image().
        /// </summary>
        [TestMethod]
        public void BuildSystemPrompt_ContainsSaveInstructions()
        {
            // Act
            string systemPrompt = _promptBuilder.BuildSystemPrompt();

            // Assert
            StringAssert.Contains(systemPrompt, "fig.write_image(OUTPUT_PATH)");
            StringAssert.Contains(systemPrompt, "OUTPUT_DIR");
        }

        /// <summary>
        /// Tests that the user prompt includes the full file path.
        /// </summary>
        [TestMethod]
        public void BuildUserPrompt_IncludesFullFilePath()
        {
            // Arrange
            string filePath = "testdata.csv";
            string userRequest = "Create a pie chart";

            // Act
            string userPrompt = _promptBuilder.BuildUserPrompt(filePath, userRequest);

            // Assert
            StringAssert.Contains(userPrompt, Path.GetFullPath(filePath));
        }

        /// <summary>
        /// Tests that the user prompt includes the user's chart request text.
        /// </summary>
        [TestMethod]
        public void BuildUserPrompt_IncludesUserRequest()
        {
            // Arrange
            string filePath = "data.csv";
            string userRequest = "Create a bar chart showing revenue by quarter";

            // Act
            string userPrompt = _promptBuilder.BuildUserPrompt(filePath, userRequest);

            // Assert
            StringAssert.Contains(userPrompt, "bar chart showing revenue by quarter");
        }

        /// <summary>
        /// Tests that the user prompt instructs the agent to load data first.
        /// </summary>
        [TestMethod]
        public void BuildUserPrompt_InstructsToLoadDataFirst()
        {
            // Arrange
            string filePath = "data.csv";
            string userRequest = "Create a chart";

            // Act
            string userPrompt = _promptBuilder.BuildUserPrompt(filePath, userRequest);

            // Assert
            StringAssert.Contains(userPrompt, "Load the data file first");
        }
    }
}
using PythonInterpreterPlugin;

namespace UnitTests_PythonCodeInterpreter
{
    /// <summary>
    /// Unit tests for the <see cref="ExecutionResult"/> class.
    /// Tests default property values and the ToString() formatting
    /// for both success and failure scenarios.
    /// </summary>
    [TestClass]
    public sealed class ExecutionResultTests
    {
        /// <summary>
        /// Tests that a newly created ExecutionResult has the correct default property values.
        /// </summary>
        [TestMethod]
        public void ExecutionResult_DefaultValues_AreCorrectlyInitialized()
        {
            // Act
            ExecutionResult result = new ExecutionResult();

            // Assert
            Assert.IsFalse(result.IsSuccess, "Default IsSuccess should be false.");
            Assert.AreEqual(string.Empty, result.OutputFilePath, "Default OutputFilePath should be empty.");
            Assert.AreEqual(string.Empty, result.StandardOutput, "Default StandardOutput should be empty.");
            Assert.AreEqual(string.Empty, result.ErrorMessage, "Default ErrorMessage should be empty.");
            Assert.AreEqual(string.Empty, result.ExecutedCode, "Default ExecutedCode should be empty.");
            Assert.AreEqual(0, result.ExecutionTimeMs, "Default ExecutionTimeMs should be 0.");
        }

        /// <summary>
        /// Tests that ToString() returns a success message containing the output file path
        /// and execution time when IsSuccess is true.
        /// </summary>
        [TestMethod]
        public void ToString_SuccessfulExecution_ReturnsSuccessMessageWithFilePath()
        {
            // Arrange
            ExecutionResult result = new ExecutionResult
            {
                IsSuccess = true,
                OutputFilePath = @"C:\output\pie_chart.png",
                ExecutionTimeMs = 1500
            };

            // Act
            string output = result.ToString();

            // Assert
            StringAssert.Contains(output, "succeeded");
            StringAssert.Contains(output, "1500ms");
            StringAssert.Contains(output, "pie_chart.png");
        }

        /// <summary>
        /// Tests that ToString() returns a failure message containing the error details
        /// and execution time when IsSuccess is false.
        /// </summary>
        [TestMethod]
        public void ToString_FailedExecution_ReturnsFailureMessageWithError()
        {
            // Arrange
            ExecutionResult result = new ExecutionResult
            {
                IsSuccess = false,
                ErrorMessage = "ModuleNotFoundError: No module named 'plotly'",
                ExecutionTimeMs = 300
            };

            // Act
            string output = result.ToString();

            // Assert
            StringAssert.Contains(output, "failed");
            StringAssert.Contains(output, "300ms");
            StringAssert.Contains(output, "ModuleNotFoundError");
        }

        /// <summary>
        /// Tests that all properties can be set and retrieved correctly.
        /// </summary>
        [TestMethod]
        public void ExecutionResult_SetAllProperties_CanBeRetrievedCorrectly()
        {
            // Arrange & Act
            ExecutionResult result = new ExecutionResult
            {
                IsSuccess = true,
                OutputFilePath = "/output/chart.png",
                StandardOutput = "Chart generated successfully",
                ErrorMessage = "",
                ExecutedCode = "import plotly",
                ExecutionTimeMs = 2500
            };

            // Assert
            Assert.IsTrue(result.IsSuccess);
            Assert.AreEqual("/output/chart.png", result.OutputFilePath);
            Assert.AreEqual("Chart generated successfully", result.StandardOutput);
            Assert.AreEqual("", result.ErrorMessage);
            Assert.AreEqual("import plotly", result.ExecutedCode);
            Assert.AreEqual(2500, result.ExecutionTimeMs);
        }
    }
}
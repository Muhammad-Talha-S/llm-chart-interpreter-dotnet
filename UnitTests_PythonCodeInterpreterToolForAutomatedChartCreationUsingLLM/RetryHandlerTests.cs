using System.Text.RegularExpressions;
using PythonInterpreterPlugin;

namespace UnitTests_PythonCodeInterpreter
{
    /// <summary>
    /// Unit tests for the <see cref="RetryHandler"/> class.
    /// Tests retry counter behavior, CanRetry logic, error classification
    /// for all error categories, and feedback message formatting.
    /// Since ClassifyError and GetGuidanceForError are private, error
    /// classification is tested indirectly through BuildRetryFeedback.
    /// </summary>
    [TestClass]
    public sealed class RetryHandlerTests
    {
        /// <summary>
        /// The RetryHandler instance used across all tests in this class.
        /// </summary>
        private RetryHandler _retryHandler = null!;

        /// <summary>
        /// Sets up the test environment before each test.
        /// Creates a new RetryHandler with the default max retries (2).
        /// </summary>
        [TestInitialize]
        public void Setup()
        {
            _retryHandler = new RetryHandler(maxRetries: 2);
        }

        /// <summary>
        /// Tests that a newly created RetryHandler starts with a current attempt of zero
        /// and reports that retries are available.
        /// </summary>
        [TestMethod]
        public void CanRetry_NewHandler_ReturnsTrueWithZeroAttemptCount()
        {
            // Assert
            Assert.IsTrue(_retryHandler.CanRetry(), "A new handler should allow retries.");
            Assert.AreEqual(0, _retryHandler.CurrentAttempt, "Initial attempt count should be 0.");
            Assert.AreEqual(2, _retryHandler.MaxRetries, "Max retries should be 2.");
        }

        /// <summary>
        /// Tests that CanRetry returns false after the maximum number of retries
        /// has been reached by incrementing the attempt counter.
        /// </summary>
        [TestMethod]
        public void CanRetry_AfterMaxRetries_ReturnsFalse()
        {
            // Act
            _retryHandler.IncrementAttempt();
            _retryHandler.IncrementAttempt();

            // Assert
            Assert.IsFalse(_retryHandler.CanRetry(), "CanRetry should return false after reaching max retries.");
            Assert.AreEqual(2, _retryHandler.CurrentAttempt, "Current attempt should equal max retries.");
        }

        /// <summary>
        /// Tests that the Reset method sets the attempt counter back to zero
        /// and allows retries again.
        /// </summary>
        [TestMethod]
        public void Reset_AfterRetries_ResetsCounterToZero()
        {
            // Arrange
            _retryHandler.IncrementAttempt();
            _retryHandler.IncrementAttempt();
            Assert.IsFalse(_retryHandler.CanRetry(), "Should not allow retries before reset.");

            // Act
            _retryHandler.Reset();

            // Assert
            Assert.AreEqual(0, _retryHandler.CurrentAttempt, "Current attempt should be 0 after reset.");
            Assert.IsTrue(_retryHandler.CanRetry(), "CanRetry should return true after reset.");
        }

        /// <summary>
        /// Tests that BuildRetryFeedback correctly classifies a ModuleNotFoundError,
        /// a KeyError, and a FileNotFoundError by verifying the feedback contains
        /// the expected category labels and guidance text.
        /// </summary>
        [TestMethod]
        public void BuildRetryFeedback_CommonErrors_ContainsCorrectCategoryAndGuidance()
        {
            // Test MissingModule
            ExecutionResult missingModule = new ExecutionResult
            {
                IsSuccess = false,
                ErrorMessage = "Traceback:\nModuleNotFoundError: No module named 'seaborn'",
                ExecutedCode = "import seaborn as sns"
            };
            string feedback1 = _retryHandler.BuildRetryFeedback(missingModule);
            StringAssert.Contains(feedback1, "MissingModule", "Should classify as MissingModule.");
            StringAssert.Contains(feedback1, "pandas", "MissingModule guidance should mention pandas.");
            StringAssert.Contains(feedback1, "seaborn", "Should extract module name 'seaborn'.");

            // Test KeyError
            ExecutionResult keyError = new ExecutionResult
            {
                IsSuccess = false,
                ErrorMessage = "KeyError: 'Revenue'",
                ExecutedCode = "df['Revenue']"
            };
            string feedback2 = _retryHandler.BuildRetryFeedback(keyError);
            StringAssert.Contains(feedback2, "KeyError", "Should classify as KeyError.");
            StringAssert.Contains(feedback2, "column", "KeyError guidance should mention column names.");

            // Test FileNotFound
            ExecutionResult fileNotFound = new ExecutionResult
            {
                IsSuccess = false,
                ErrorMessage = "FileNotFoundError: [Errno 2] No such file or directory: 'data.csv'",
                ExecutedCode = "pd.read_csv('data.csv')"
            };
            string feedback3 = _retryHandler.BuildRetryFeedback(fileNotFound);
            StringAssert.Contains(feedback3, "FileNotFound", "Should classify as FileNotFound.");
            StringAssert.Contains(feedback3, "file path", "FileNotFound guidance should mention file path.");
        }

        /// <summary>
        /// Tests that BuildRetryFeedback correctly classifies SyntaxError,
        /// TypeError, ValueError, and Timeout errors.
        /// </summary>
        [TestMethod]
        public void BuildRetryFeedback_AdditionalErrors_ContainsCorrectCategoryAndGuidance()
        {
            // Test SyntaxError
            ExecutionResult syntaxError = new ExecutionResult
            {
                IsSuccess = false,
                ErrorMessage = "SyntaxError: unexpected EOF while parsing",
                ExecutedCode = "fig = px.bar(df,"
            };
            string feedback1 = _retryHandler.BuildRetryFeedback(syntaxError);
            StringAssert.Contains(feedback1, "SyntaxError", "Should classify as SyntaxError.");
            StringAssert.Contains(feedback1.ToLowerInvariant(), "syntax", "SyntaxError guidance should mention syntax.");

            // Test TypeError
            ExecutionResult typeError = new ExecutionResult
            {
                IsSuccess = false,
                ErrorMessage = "TypeError: unsupported operand type(s) for +: 'int' and 'str'",
                ExecutedCode = "result = x + y"
            };
            string feedback2 = _retryHandler.BuildRetryFeedback(typeError);
            StringAssert.Contains(feedback2, "TypeError", "Should classify as TypeError.");
            StringAssert.Contains(feedback2.ToLowerInvariant(), "type", "TypeError guidance should mention type.");

            // Test ValueError
            ExecutionResult valueError = new ExecutionResult
            {
                IsSuccess = false,
                ErrorMessage = "ValueError: could not convert string to float: 'N/A'",
                ExecutedCode = "df['col'].astype(float)"
            };
            string feedback3 = _retryHandler.BuildRetryFeedback(valueError);
            StringAssert.Contains(feedback3, "ValueError", "Should classify as ValueError.");
            StringAssert.Matches(
                feedback3,
                new Regex("NaN|null", RegexOptions.IgnoreCase),
                "ValueError guidance should mention NaN or null values.");

            // Test Timeout
            ExecutionResult timeout = new ExecutionResult
            {
                IsSuccess = false,
                ErrorMessage = "Script execution timed out after 60 seconds",
                ExecutedCode = "fig = px.scatter(large_df)"
            };
            string feedback4 = _retryHandler.BuildRetryFeedback(timeout);
            StringAssert.Contains(feedback4, "Timeout", "Should classify as Timeout.");
            StringAssert.Matches(
                feedback4,
                new Regex("simplify", RegexOptions.IgnoreCase),
                "Timeout guidance should suggest simplifying.");
        }

        /// <summary>
        /// Tests that BuildRetryFeedback returns an Unknown category for error messages
        /// that do not match any predefined pattern, and still includes the executed code.
        /// </summary>
        [TestMethod]
        public void BuildRetryFeedback_UnknownError_ReturnsUnknownCategoryWithCode()
        {
            // Arrange
            ExecutionResult unknownError = new ExecutionResult
            {
                IsSuccess = false,
                ErrorMessage = "Some completely unexpected runtime issue occurred",
                ExecutedCode = "import pandas as pd\ndf = pd.read_csv('data.csv')"
            };

            // Act
            string feedback = _retryHandler.BuildRetryFeedback(unknownError);

            // Assert
            StringAssert.Contains(feedback, "Unknown", "Unrecognized errors should be classified as Unknown.");
            StringAssert.Contains(
                feedback,
                "import pandas as pd",
                "Feedback should still contain the previously executed code.");
            StringAssert.Contains(
                feedback,
                "unexpected",
                "Unknown guidance should mention unexpected error.");
        }

        /// <summary>
        /// Tests that BuildRetryFeedback includes the attempt counter in the output
        /// and that IncrementAttempt correctly updates the count shown in feedback.
        /// </summary>
        [TestMethod]
        public void BuildRetryFeedback_AfterIncrement_ShowsCorrectAttemptNumber()
        {
            // Arrange
            _retryHandler.IncrementAttempt();
            ExecutionResult error = new ExecutionResult
            {
                IsSuccess = false,
                ErrorMessage = "KeyError: 'price'",
                ExecutedCode = "df['price']"
            };

            // Act
            string feedback = _retryHandler.BuildRetryFeedback(error);

            // Assert
            StringAssert.Contains(
                feedback,
                "Attempt 1",
                "Feedback should show attempt 1 after one increment.");
            StringAssert.Contains(
                feedback,
                "Previous Code That Failed",
                "Feedback should contain the 'Previous Code That Failed' section.");
            StringAssert.Contains(
                feedback,
                "df['price']",
                "Feedback should include the code that failed.");
        }

        /// <summary>
        /// Tests that IncrementAttempt returns the updated attempt number
        /// and that multiple increments are tracked correctly.
        /// </summary>
        [TestMethod]
        public void IncrementAttempt_MultipleCalls_ReturnsCorrectAttemptNumbers()
        {
            // Act & Assert
            int first = _retryHandler.IncrementAttempt();
            Assert.AreEqual(1, first, "First increment should return 1.");
            Assert.AreEqual(1, _retryHandler.CurrentAttempt, "CurrentAttempt should be 1.");

            int second = _retryHandler.IncrementAttempt();
            Assert.AreEqual(2, second, "Second increment should return 2.");
            Assert.AreEqual(2, _retryHandler.CurrentAttempt, "CurrentAttempt should be 2.");

            Assert.IsFalse(_retryHandler.CanRetry(), "Should not allow retry after 2 attempts.");
        }
    }
}
using PythonInterpreterPlugin;

namespace UnitTests_PythonCodeInterpreter
{
    /// <summary>
    /// Unit tests for the <see cref="DependencyChecker"/> class.
    /// Tests Python version detection, package availability checking,
    /// exception throwing for invalid paths, and auto-install behavior.
    /// Note: Tests that verify Python detection require Python to be installed on the system.
    /// </summary>
    [TestClass]
    public sealed class DependencyCheckerTests
    {
        /// <summary>
        /// Tests that VerifyEnvironmentAsync returns true when Python and
        /// all required packages (pandas, plotly, kaleido) are installed.
        /// </summary>
        [TestMethod]
        public async Task VerifyEnvironmentAsync_WithPythonInstalled_ReturnsTrue()
        {
            // Arrange
            DependencyChecker checker = new DependencyChecker("python");

            // Act
            bool result = await checker.VerifyEnvironmentAsync();

            // Assert
            Assert.IsTrue(result, "VerifyEnvironmentAsync should return true when Python and all packages are installed.");
        }

        /// <summary>
        /// Tests that VerifyEnvironmentAsync throws InvalidOperationException
        /// when an invalid Python path is provided, rather than silently returning false.
        /// This ensures that errors are propagated instead of swallowed.
        /// </summary>
        [TestMethod]
        public async Task VerifyEnvironmentAsync_InvalidPythonPath_ThrowsInvalidOperationException()
        {
            // Arrange
            DependencyChecker checker = new DependencyChecker("nonexistent_python_xyz");

            // Act & Assert — should throw InvalidOperationException
            await Assert.ThrowsExactlyAsync<InvalidOperationException>(
                () => checker.VerifyEnvironmentAsync());
        }

        /// <summary>
        /// Tests that the DependencyChecker constructor accepts an optional IChatClient
        /// parameter and works correctly with null (non-AI mode).
        /// </summary>
        [TestMethod]
        public void Constructor_WithNullChatClient_CreatesInstanceSuccessfully()
        {
            // Act
            DependencyChecker checker = new DependencyChecker("python", chatClient: null);

            // Assert — no exception means success
            Assert.IsNotNull(checker, "DependencyChecker should be created with null chatClient.");
        }

        /// <summary>
        /// Tests that the AI-powered VerifyEnvironmentAsync(string) overload
        /// throws InvalidOperationException when no IChatClient is provided.
        /// </summary>
        [TestMethod]
        public async Task VerifyEnvironmentAsync_WithCommand_NoChatClient_ThrowsInvalidOperationException()
        {
            // Arrange — no chat client
            DependencyChecker checker = new DependencyChecker("python", chatClient: null);

            // Act & Assert — should throw because chat client is required for AI-powered verification
            await Assert.ThrowsExactlyAsync<InvalidOperationException>(
                () => checker.VerifyEnvironmentAsync("Check if Python is installed"));
        }
    }
}

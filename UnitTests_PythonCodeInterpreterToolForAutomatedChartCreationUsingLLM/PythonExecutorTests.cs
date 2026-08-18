using PythonInterpreterPlugin;

namespace UnitTests_PythonCodeInterpreter
{
    /// <summary>
    /// Unit tests for the <see cref="PythonExecutor"/> class.
    /// Tests Python code execution, output directory injection,
    /// error handling for invalid code, and runtime exceptions.
    /// Note: These tests require Python to be installed on the system.
    /// </summary>
    [TestClass]
    public sealed class PythonExecutorTests
    {
        /// <summary>
        /// Temporary output directory for test executions.
        /// </summary>
        private string _testOutputDir = null!;

        /// <summary>
        /// The PythonExecutor instance under test.
        /// </summary>
        private PythonExecutor _executor = null!;

        /// <summary>
        /// Creates a fresh temporary directory and initializes the executor before each test.
        /// </summary>
        [TestInitialize]
        public void Setup()
        {
            _testOutputDir = Path.Combine(Path.GetTempPath(), $"PythonExecTests_{Guid.NewGuid():N}");
            _executor = new PythonExecutor("python", _testOutputDir, timeoutSeconds: 30);
        }

        /// <summary>
        /// Removes the temporary directory after each test.
        /// </summary>
        [TestCleanup]
        public void Cleanup()
        {
            if (Directory.Exists(_testOutputDir))
            {
                Directory.Delete(_testOutputDir, recursive: true);
            }
        }

        /// <summary>
        /// Tests that the constructor creates the output directory.
        /// </summary>
        [TestMethod]
        public void Constructor_CreatesOutputDirectory()
        {
            // Assert
            Assert.IsTrue(Directory.Exists(_testOutputDir), "PythonExecutor constructor should create the output directory.");
        }

        /// <summary>
        /// Tests that executing a simple valid Python print statement succeeds
        /// and returns a result containing "succeeded".
        /// </summary>
        [TestMethod]
        public async Task ExecutePythonCodeAsync_SimplePrintStatement_ReturnsSuccessResult()
        {
            // Arrange
            string code = "print('Hello from Python')";

            // Act
            string result = await _executor.ExecutePythonCodeAsync(code);

            // Assert
            StringAssert.Contains(result, "succeeded");
        }

        /// <summary>
        /// Tests that executing Python code with a syntax error returns a failure result.
        /// </summary>
        [TestMethod]
        public async Task ExecutePythonCodeAsync_InvalidSyntax_ReturnsFailureResult()
        {
            // Arrange
            string code = "this is not valid python!!!";

            // Act
            string result = await _executor.ExecutePythonCodeAsync(code);

            // Assert
            StringAssert.Contains(result, "failed");
        }

        /// <summary>
        /// Tests that executing Python code which creates a file in OUTPUT_DIR
        /// results in a success message containing the output file path.
        /// </summary>
        [TestMethod]
        public async Task ExecutePythonCodeAsync_WritesOutputFile_ReturnsSuccessWithFilePath()
        {
            // Arrange
            string code = @"
import os
output_path = os.path.join(OUTPUT_DIR, 'test_output.html')
with open(output_path, 'w') as f:
    f.write('<html><body>Test Chart</body></html>')
print('File created successfully')
";

            // Act
            string result = await _executor.ExecutePythonCodeAsync(code);

            // Assert
            StringAssert.Contains(result, "succeeded");
            StringAssert.Contains(result, "test_output.html");
        }

        /// <summary>
        /// Tests that the OUTPUT_DIR variable is correctly injected into the Python code
        /// and that the directory is accessible from within the script.
        /// </summary>
        [TestMethod]
        public async Task ExecutePythonCodeAsync_OutputDirIsInjected_DirectoryIsAccessible()
        {
            // Arrange
            string code = @"
import os
assert os.path.isdir(OUTPUT_DIR), f'OUTPUT_DIR does not exist: {OUTPUT_DIR}'
print(f'OUTPUT_DIR is: {OUTPUT_DIR}')
";

            // Act
            string result = await _executor.ExecutePythonCodeAsync(code);

            // Assert
            StringAssert.Contains(result, "succeeded");
        }

        /// <summary>
        /// Tests that executing Python code that raises a runtime exception returns a failure result
        /// containing the error type in the message.
        /// </summary>
        [TestMethod]
        public async Task ExecutePythonCodeAsync_RuntimeError_ReturnsFailureWithErrorType()
        {
            // Arrange
            string code = "raise ValueError('Intentional test error')";

            // Act
            string result = await _executor.ExecutePythonCodeAsync(code);

            // Assert
            StringAssert.Contains(result, "failed");
            StringAssert.Contains(result, "ValueError");
        }

        /// <summary>
        /// Tests that executing Python code that imports a non-existent module returns a failure result.
        /// </summary>
        [TestMethod]
        public async Task ExecutePythonCodeAsync_MissingModule_ReturnsFailureResult()
        {
            // Arrange
            string code = "import nonexistent_module_xyz_123";

            // Act
            string result = await _executor.ExecutePythonCodeAsync(code);

            // Assert
            StringAssert.Contains(result, "failed");
        }
    }
}
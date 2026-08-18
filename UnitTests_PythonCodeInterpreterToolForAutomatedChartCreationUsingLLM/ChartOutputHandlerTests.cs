using PythonInterpreterPlugin;

namespace UnitTests_PythonCodeInterpreter
{
    /// <summary>
    /// Unit tests for the <see cref="ChartOutputHandler"/> class.
    /// Tests output file validation, chart listing, directory creation,
    /// and old file cleanup functionality.
    /// </summary>
    [TestClass]
    public sealed class ChartOutputHandlerTests
    {
        /// <summary>
        /// Temporary directory used as the output directory for tests.
        /// </summary>
        private string _testOutputDir = null!;

        /// <summary>
        /// The ChartOutputHandler instance under test.
        /// </summary>
        private ChartOutputHandler _handler = null!;

        /// <summary>
        /// Creates a fresh temporary directory and initializes the handler before each test.
        /// </summary>
        [TestInitialize]
        public void Setup()
        {
            _testOutputDir = Path.Combine(Path.GetTempPath(), $"ChartOutputTests_{Guid.NewGuid():N}");
            _handler = new ChartOutputHandler(_testOutputDir);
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
        /// Tests that the constructor creates the output directory if it does not already exist.
        /// </summary>
        [TestMethod]
        public void Constructor_CreatesOutputDirectory_WhenItDoesNotExist()
        {
            // Assert
            Assert.IsTrue(Directory.Exists(_testOutputDir), "Output directory should be created by the constructor.");
        }

        /// <summary>
        /// Tests that ValidateOutputFile returns true for a file that exists and has content.
        /// </summary>
        [TestMethod]
        public void ValidateOutputFile_FileWithContent_ReturnsTrue()
        {
            // Arrange
            string filePath = Path.Combine(_testOutputDir, "chart.png");
            File.WriteAllText(filePath, "fake image content");

            // Act
            bool isValid = _handler.ValidateOutputFile(filePath);

            // Assert
            Assert.IsTrue(isValid, "ValidateOutputFile should return true for a file with content.");
        }

        /// <summary>
        /// Tests that ValidateOutputFile returns false for a file path that does not exist.
        /// </summary>
        [TestMethod]
        public void ValidateOutputFile_NonExistentFile_ReturnsFalse()
        {
            // Act
            bool isValid = _handler.ValidateOutputFile(Path.Combine(_testOutputDir, "nonexistent.png"));

            // Assert
            Assert.IsFalse(isValid, "ValidateOutputFile should return false for a nonexistent file.");
        }

        /// <summary>
        /// Tests that ValidateOutputFile returns false for an empty file with zero bytes.
        /// </summary>
        [TestMethod]
        public void ValidateOutputFile_EmptyFile_ReturnsFalse()
        {
            // Arrange
            string filePath = Path.Combine(_testOutputDir, "empty.png");
            File.Create(filePath).Dispose();

            // Act
            bool isValid = _handler.ValidateOutputFile(filePath);

            // Assert
            Assert.IsFalse(isValid, "ValidateOutputFile should return false for an empty file.");
        }

        /// <summary>
        /// Tests that ListGeneratedCharts returns only files with supported chart extensions
        /// and excludes files with unsupported extensions like .txt or .py.
        /// </summary>
        [TestMethod]
        public void ListGeneratedCharts_MixedFiles_ReturnsOnlySupportedFormats()
        {
            // Arrange
            File.WriteAllText(Path.Combine(_testOutputDir, "chart1.png"), "content");
            File.WriteAllText(Path.Combine(_testOutputDir, "chart2.html"), "content");
            File.WriteAllText(Path.Combine(_testOutputDir, "chart3.svg"), "content");
            File.WriteAllText(Path.Combine(_testOutputDir, "notes.txt"), "content");
            File.WriteAllText(Path.Combine(_testOutputDir, "script.py"), "content");

            // Act
            List<string> charts = _handler.ListGeneratedCharts();

            // Assert
            Assert.HasCount(3, charts, "Should return only the 3 supported chart files.");
            Assert.IsTrue(charts.Any(f => f.EndsWith(".png")), "Should include .png files.");
            Assert.IsTrue(charts.Any(f => f.EndsWith(".html")), "Should include .html files.");
            Assert.IsTrue(charts.Any(f => f.EndsWith(".svg")), "Should include .svg files.");
        }

        /// <summary>
        /// Tests that ListGeneratedCharts returns an empty list when the output directory has no chart files.
        /// </summary>
        [TestMethod]
        public void ListGeneratedCharts_EmptyDirectory_ReturnsEmptyList()
        {
            // Act
            List<string> charts = _handler.ListGeneratedCharts();

            // Assert
            Assert.IsEmpty(charts, "Empty directory should return no charts.");
        }

        /// <summary>
        /// Tests that GetOutputDirectoryPath returns a rooted absolute path.
        /// </summary>
        [TestMethod]
        public void GetOutputDirectoryPath_ReturnsAbsolutePath()
        {
            // Act
            string path = _handler.GetOutputDirectoryPath();

            // Assert
            Assert.IsTrue(Path.IsPathRooted(path), "Output path should be absolute.");
        }

        /// <summary>
        /// Tests that CleanupOldFiles deletes files older than the specified threshold
        /// and keeps recent files intact.
        /// </summary>
        [TestMethod]
        public void CleanupOldFiles_WithOldAndNewFiles_DeletesOnlyOldFiles()
        {
            // Arrange
            string oldFile = Path.Combine(_testOutputDir, "old_chart.png");
            File.WriteAllText(oldFile, "old content");
            File.SetCreationTime(oldFile, DateTime.Now.AddHours(-48));

            string newFile = Path.Combine(_testOutputDir, "new_chart.png");
            File.WriteAllText(newFile, "new content");

            // Act
            int deletedCount = _handler.CleanupOldFiles(olderThanHours: 24);

            // Assert
            Assert.AreEqual(1, deletedCount, "Should have deleted 1 old file.");
            Assert.IsFalse(File.Exists(oldFile), "Old file should be deleted.");
            Assert.IsTrue(File.Exists(newFile), "New file should still exist.");
        }

        /// <summary>
        /// Tests that CleanupOldFiles returns 0 when there are no old files to delete.
        /// </summary>
        [TestMethod]
        public void CleanupOldFiles_NoOldFiles_ReturnsZero()
        {
            // Arrange
            File.WriteAllText(Path.Combine(_testOutputDir, "recent.png"), "content");

            // Act
            int deletedCount = _handler.CleanupOldFiles(olderThanHours: 24);

            // Assert
            Assert.AreEqual(0, deletedCount, "No files should be deleted when all are recent.");
        }
    }
}

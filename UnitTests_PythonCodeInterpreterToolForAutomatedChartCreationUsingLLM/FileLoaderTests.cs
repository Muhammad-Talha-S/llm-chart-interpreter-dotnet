using PythonInterpreterPlugin;

namespace UnitTests_PythonCodeInterpreter
{
    /// <summary>
    /// Unit tests for the <see cref="FileLoader"/> class.
    /// Tests file loading functionality for CSV files, Excel files,
    /// missing files, unsupported file formats, and direct data input.
    /// </summary>
    [TestClass]
    public sealed class FileLoaderTests
    {
        /// <summary>
        /// The FileLoader instance used across all tests in this class.
        /// </summary>
        private FileLoader _fileLoader = null!;

        /// <summary>
        /// Temporary directory for creating test data files.
        /// </summary>
        private string _testDirectory = null!;

        /// <summary>
        /// Sets up the test environment before each test.
        /// Creates a temporary directory and initializes the FileLoader.
        /// </summary>
        [TestInitialize]
        public void Setup()
        {
            _fileLoader = new FileLoader();
            _testDirectory = Path.Combine(Path.GetTempPath(), $"FileLoaderTests_{Guid.NewGuid():N}");
            Directory.CreateDirectory(_testDirectory);
        }

        /// <summary>
        /// Cleans up the temporary test directory after each test.
        /// </summary>
        [TestCleanup]
        public void Cleanup()
        {
            if (Directory.Exists(_testDirectory))
            {
                Directory.Delete(_testDirectory, recursive: true);
            }
        }

        /// <summary>
        /// Tests that loading a valid CSV file returns a preview containing
        /// the file name, row count, and actual data content.
        /// </summary>
        [TestMethod]
        public async Task LoadFileAsync_ValidCsvFile_ReturnsPreviewWithDataContent()
        {
            // Arrange
            string csvPath = Path.Combine(_testDirectory, "sales_data.csv");
            string csvContent = "Product,Revenue,Quantity\nWidget A,1500,100\nWidget B,2300,150\nWidget C,800,50";
            await File.WriteAllTextAsync(csvPath, csvContent);

            // Act
            string result = await _fileLoader.LoadFileAsync(csvPath);

            // Assert
            Assert.IsTrue(result.Contains("sales_data.csv"), "Result should contain the file name.");
            Assert.IsTrue(result.Contains("Total rows: 3"), "Result should show the correct row count.");
            Assert.IsTrue(result.Contains("Product,Revenue,Quantity"), "Result should contain the header row.");
            Assert.IsTrue(result.Contains("Widget A,1500,100"), "Result should contain data rows.");
        }

        /// <summary>
        /// Tests that loading a CSV file with more than 5 data rows only shows
        /// the first 5 rows and appends an ellipsis indicator.
        /// </summary>
        [TestMethod]
        public async Task LoadFileAsync_CsvWithMoreThan5Rows_ShowsOnly5RowsWithEllipsis()
        {
            // Arrange
            string csvPath = Path.Combine(_testDirectory, "large_data.csv");
            string[] lines = new string[8]; // 1 header + 7 data rows
            lines[0] = "Name,Value";
            for (int i = 1; i < 8; i++)
            {
                lines[i] = $"Item{i},{i * 100}";
            }
            await File.WriteAllTextAsync(csvPath, string.Join("\n", lines));

            // Act
            string result = await _fileLoader.LoadFileAsync(csvPath);

            // Assert
            Assert.IsTrue(result.Contains("Total rows: 7"), "Result should show 7 data rows.");
            Assert.IsTrue(result.Contains("..."), "Result should contain ellipsis for truncated data.");
            Assert.IsTrue(result.Contains("Item5,500"), "Result should include the 5th data row.");
            Assert.IsFalse(result.Contains("Item6,600"), "Result should NOT include the 6th data row.");
        }

        /// <summary>
        /// Tests that loading a file that does not exist returns an appropriate error message.
        /// </summary>
        [TestMethod]
        public async Task LoadFileAsync_FileNotFound_ReturnsErrorMessage()
        {
            // Arrange
            string nonExistentPath = Path.Combine(_testDirectory, "nonexistent.csv");

            // Act
            string result = await _fileLoader.LoadFileAsync(nonExistentPath);

            // Assert
            Assert.IsTrue(result.StartsWith("Error: File not found"), "Result should indicate file was not found.");
            Assert.IsTrue(result.Contains(nonExistentPath), "Result should contain the attempted file path.");
        }

        /// <summary>
        /// Tests that loading a file with an unsupported extension returns
        /// an error message indicating the format is not supported.
        /// </summary>
        [TestMethod]
        public async Task LoadFileAsync_UnsupportedFormat_ReturnsUnsupportedFormatError()
        {
            // Arrange
            string txtPath = Path.Combine(_testDirectory, "data.txt");
            await File.WriteAllTextAsync(txtPath, "some text content");

            // Act
            string result = await _fileLoader.LoadFileAsync(txtPath);

            // Assert
            Assert.IsTrue(result.Contains("Unsupported file format"), "Result should indicate unsupported format.");
            Assert.IsTrue(result.Contains(".txt"), "Result should mention the file extension.");
        }

        /// <summary>
        /// Tests that loading an empty CSV file returns an appropriate error message.
        /// </summary>
        [TestMethod]
        public async Task LoadFileAsync_EmptyCsvFile_ReturnsEmptyFileError()
        {
            // Arrange
            string csvPath = Path.Combine(_testDirectory, "empty.csv");
            await File.WriteAllTextAsync(csvPath, "");

            // Act
            string result = await _fileLoader.LoadFileAsync(csvPath);

            // Assert
            Assert.IsTrue(result.Contains("empty"), "Result should indicate the file is empty.");
        }

        /// <summary>
        /// Tests that loading an Excel file returns file information
        /// including the file name and a note about using pandas to read it.
        /// </summary>
        [TestMethod]
        public async Task LoadFileAsync_ExcelFile_ReturnsFileInfoWithPandasNote()
        {
            // Arrange: create a minimal .xlsx file (just needs to exist)
            string xlsxPath = Path.Combine(_testDirectory, "report.xlsx");
            await File.WriteAllBytesAsync(xlsxPath, new byte[] { 0x50, 0x4B, 0x03, 0x04 });

            // Act
            string result = await _fileLoader.LoadFileAsync(xlsxPath);

            // Assert
            Assert.IsTrue(result.Contains("report.xlsx"), "Result should contain the file name.");
            Assert.IsTrue(result.Contains("pandas.read_excel()"), "Result should mention pandas.read_excel().");
            Assert.IsTrue(result.Contains("Excel"), "Result should mention Excel format.");
        }

        /// <summary>
        /// Tests that LoadDataAsync with valid CSV data returns a preview
        /// containing column names, row count, and sample data rows.
        /// This tests the direct data input feature (no file required).
        /// </summary>
        [TestMethod]
        public async Task LoadDataAsync_ValidCsvData_ReturnsPreviewWithColumnsAndRows()
        {
            // Arrange
            string csvData = "Name,Age,City\nAlice,30,Berlin\nBob,25,Frankfurt\nCharlie,35,Munich";

            // Act
            string result = await _fileLoader.LoadDataAsync(csvData);

            // Assert
            StringAssert.Contains(result, "Direct data input", "Result should indicate direct data input.");
            StringAssert.Contains(result, "Total rows: 3", "Result should show 3 data rows.");
            StringAssert.Contains(result, "Name,Age,City", "Result should contain the header.");
            StringAssert.Contains(result, "Alice,30,Berlin", "Result should contain data rows.");
            StringAssert.Contains(result, "io.StringIO", "Result should mention io.StringIO for pandas.");
        }

        /// <summary>
        /// Tests that LoadDataAsync with empty or null input returns an error message
        /// rather than throwing an exception.
        /// </summary>
        [TestMethod]
        public async Task LoadDataAsync_EmptyOrNullData_ReturnsErrorMessage()
        {
            // Act & Assert — empty string
            string resultEmpty = await _fileLoader.LoadDataAsync("");
            StringAssert.Contains(resultEmpty, "Error", "Empty data should return an error message.");

            // Act & Assert — whitespace only
            string resultWhitespace = await _fileLoader.LoadDataAsync("   ");
            StringAssert.Contains(resultWhitespace, "Error", "Whitespace-only data should return an error message.");
        }
    }
}
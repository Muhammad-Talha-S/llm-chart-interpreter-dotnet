using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PythonInterpreterPlugin
{
    /// <summary>
    /// Provides functionality to load data from files (CSV and Excel) or from direct string input,
    /// and extract a preview of the contents for the AI agent to understand the data structure.
    /// Supports two modes: file-based loading via <see cref="LoadFileAsync"/> and direct data
    /// loading via <see cref="LoadDataAsync"/> for scenarios where data is provided inline
    /// rather than from a file on disk.
    /// </summary>
    public class FileLoader
    {
        /// <summary>
        /// Loads a data file and returns a string preview containing the file name,
        /// column names, and the first few rows of data. The preview is used by the LLM
        /// to understand the dataset structure when generating Python visualization code.
        /// </summary>
        /// <param name="filePath">The absolute or relative path to the CSV or Excel file to load.</param>
        /// <returns>
        /// A string containing the file name, column headers, and the first 5 rows of data.
        /// Returns an error message if the file cannot be read.
        /// </returns>
        [Description("Loads a CSV or Excel data file and returns a preview of its contents including column names and the first 5 rows of data.")]
        public async Task<string> LoadFileAsync(
            [Description("The full file path to the CSV or Excel file to load.")] string filePath)
        {
            try
            {
                if (!File.Exists(filePath))
                {
                    return $"Error: File not found at path '{filePath}'.";
                }

                string extension = Path.GetExtension(filePath).ToLowerInvariant();
                string fileName = Path.GetFileName(filePath);

                if (extension == ".csv")
                {
                    return await LoadCsvFileAsync(filePath, fileName);
                }
                else if (extension == ".xlsx" || extension == ".xls")
                {
                    return LoadExcelFileInfo(filePath, fileName);
                }
                else
                {
                    return $"Error: Unsupported file format '{extension}'. Please provide a CSV (.csv) or Excel (.xlsx, .xls) file.";
                }
            }
            catch (Exception ex)
            {
                return $"Error loading file: {ex.Message}";
            }
        }

        /// <summary>
        /// Loads data directly from a CSV-formatted string and returns a preview
        /// containing column names and sample rows. This enables providing data
        /// inline without requiring a file on disk, useful for API integrations,
        /// testing, or when data is fetched from a database or web service.
        /// </summary>
        /// <param name="csvData">The CSV-formatted data as a string, including the header row.</param>
        /// <returns>
        /// A string containing the column headers, row count, and the first 5 rows of data.
        /// Returns an error message if the data is empty or cannot be parsed.
        /// </returns>
        [Description("Loads CSV data provided directly as a string and returns a preview including column names and the first 5 rows.")]
        public Task<string> LoadDataAsync(
            [Description("The CSV-formatted data as a string, including the header row.")] string csvData)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(csvData))
                {
                    return Task.FromResult("Error: No data provided. Please supply CSV-formatted data with a header row.");
                }

                string[] lines = csvData.Split(new[] { '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries);

                if (lines.Length == 0)
                {
                    return Task.FromResult("Error: The provided data is empty.");
                }

                StringBuilder preview = new StringBuilder();
                preview.AppendLine("Source: Direct data input (inline CSV)");
                preview.AppendLine($"Total rows: {lines.Length - 1} (excluding header)");
                preview.AppendLine();

                // Include header and up to 5 data rows
                int rowsToShow = Math.Min(lines.Length, 6);
                preview.AppendLine("Data Preview (first 5 rows):");
                preview.AppendLine(new string('-', 40));

                for (int i = 0; i < rowsToShow; i++)
                {
                    preview.AppendLine(lines[i].Trim());
                }

                if (lines.Length > 6)
                {
                    preview.AppendLine("...");
                }

                preview.AppendLine();
                preview.AppendLine("Note: Use pandas with io.StringIO to parse this data. " +
                                   "The data will be provided as a string variable in the execution environment.");

                return Task.FromResult(preview.ToString());
            }
            catch (Exception ex)
            {
                return Task.FromResult($"Error parsing data: {ex.Message}");
            }
        }

        /// <summary>
        /// Reads a CSV file and extracts the header row and the first 5 data rows
        /// to create a text preview for the AI agent.
        /// </summary>
        /// <param name="filePath">The path to the CSV file.</param>
        /// <param name="fileName">The name of the file for display purposes.</param>
        /// <returns>A formatted string with the file preview.</returns>
        private async Task<string> LoadCsvFileAsync(string filePath, string fileName)
        {
            string[] lines = await File.ReadAllLinesAsync(filePath);

            if (lines.Length == 0)
            {
                return $"Error: The file '{fileName}' is empty.";
            }

            StringBuilder preview = new StringBuilder();
            preview.AppendLine($"File: {fileName}");
            preview.AppendLine($"Total rows: {lines.Length - 1} (excluding header)");
            preview.AppendLine();

            // Include header and up to 5 data rows
            int rowsToShow = Math.Min(lines.Length, 6); // 1 header + 5 data rows
            preview.AppendLine("Data Preview (first 5 rows):");
            preview.AppendLine(new string('-', 40));

            for (int i = 0; i < rowsToShow; i++)
            {
                preview.AppendLine(lines[i]);
            }

            if (lines.Length > 6)
            {
                preview.AppendLine("...");
            }

            return preview.ToString();
        }

        /// <summary>
        /// Provides basic information about an Excel file.
        /// Since the Python code will handle the actual reading with pandas,
        /// this method only confirms the file exists and is accessible.
        /// </summary>
        /// <param name="filePath">The path to the Excel file.</param>
        /// <param name="fileName">The name of the file for display purposes.</param>
        /// <returns>A formatted string with basic file information.</returns>
        private string LoadExcelFileInfo(string filePath, string fileName)
        {
            FileInfo fileInfo = new FileInfo(filePath);

            StringBuilder preview = new StringBuilder();
            preview.AppendLine($"File: {fileName}");
            preview.AppendLine($"File size: {fileInfo.Length / 1024.0:F1} KB");
            preview.AppendLine($"Format: Excel ({Path.GetExtension(filePath)})");
            preview.AppendLine();
            preview.AppendLine("Note: The Python code should use pandas.read_excel() to read this file.");
            preview.AppendLine($"Full path for pandas: {Path.GetFullPath(filePath)}");

            return preview.ToString();
        }
    }
}
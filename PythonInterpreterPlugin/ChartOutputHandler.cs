using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PythonInterpreterPlugin
{
    /// <summary>
    /// Manages the output directory for generated chart files.
    /// Provides methods to validate output files, list generated charts,
    /// clean up old output files, and automatically open charts for the user.
    /// </summary>
    public class ChartOutputHandler
    {
        /// <summary>
        /// The directory path where chart output files are stored.
        /// </summary>
        private readonly string _outputDirectory;

        /// <summary>
        /// Supported image and document file extensions for chart outputs.
        /// </summary>
        private readonly string[] _supportedExtensions = { ".png", ".jpg", ".jpeg", ".svg", ".html", ".pdf" };

        /// <summary>
        /// Initializes a new instance of the <see cref="ChartOutputHandler"/> class.
        /// Ensures the output directory exists.
        /// </summary>
        /// <param name="outputDirectory">The path to the chart output directory.</param>
        public ChartOutputHandler(string outputDirectory)
        {
            _outputDirectory = outputDirectory;

            if (!Directory.Exists(_outputDirectory))
            {
                Directory.CreateDirectory(_outputDirectory);
            }
        }

        /// <summary>
        /// Validates that a chart output file exists at the given path
        /// and has a non-zero file size.
        /// </summary>
        /// <param name="filePath">The path to the chart file to validate.</param>
        /// <returns>True if the file exists and has content; false otherwise.</returns>
        public bool ValidateOutputFile(string filePath)
        {
            if (!File.Exists(filePath))
            {
                return false;
            }

            FileInfo fileInfo = new FileInfo(filePath);
            return fileInfo.Length > 0;
        }

        /// <summary>
        /// Opens the generated chart file using the system's default application.
        /// For .png/.jpg files this opens the default image viewer,
        /// for .html files this opens the default web browser.
        /// </summary>
        /// <param name="filePath">The path to the chart file to open.</param>
        /// <returns>True if the file was opened successfully; false otherwise.</returns>
        public bool OpenChart(string filePath)
        {
            try
            {
                if (!File.Exists(filePath))
                {
                    return false;
                }

                ProcessStartInfo startInfo = new ProcessStartInfo
                {
                    FileName = filePath,
                    UseShellExecute = true
                };

                Process.Start(startInfo);
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }

        /// <summary>
        /// Lists all chart files currently in the output directory,
        /// ordered by creation time with the newest files first.
        /// </summary>
        /// <returns>A list of file paths for all chart files in the output directory.</returns>
        public List<string> ListGeneratedCharts()
        {
            if (!Directory.Exists(_outputDirectory))
            {
                return new List<string>();
            }

            DirectoryInfo outputDir = new DirectoryInfo(_outputDirectory);

            return outputDir
                .GetFiles()
                .Where(f => _supportedExtensions.Contains(f.Extension.ToLowerInvariant()))
                .OrderByDescending(f => f.CreationTime)
                .Select(f => f.FullName)
                .ToList();
        }

        /// <summary>
        /// Removes all chart files from the output directory that are older
        /// than the specified number of hours.
        /// </summary>
        /// <param name="olderThanHours">The age threshold in hours. Files older than this will be deleted.</param>
        /// <returns>The number of files that were deleted.</returns>
        public int CleanupOldFiles(int olderThanHours = 24)
        {
            if (!Directory.Exists(_outputDirectory))
            {
                return 0;
            }

            DateTime cutoff = DateTime.Now.AddHours(-olderThanHours);
            DirectoryInfo outputDir = new DirectoryInfo(_outputDirectory);
            int deletedCount = 0;

            foreach (FileInfo file in outputDir.GetFiles())
            {
                if (file.CreationTime < cutoff)
                {
                    try
                    {
                        file.Delete();
                        deletedCount++;
                    }
                    catch (IOException)
                    {
                        // File may be in use; skip it
                    }
                }
            }

            return deletedCount;
        }

        /// <summary>
        /// Gets the full absolute path to the output directory.
        /// </summary>
        /// <returns>The absolute path to the output directory.</returns>
        public string GetOutputDirectoryPath()
        {
            return Path.GetFullPath(_outputDirectory);
        }
    }
}
using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using DatabaseBackupRestoreTool.Common.Helpers;
using DatabaseBackupRestoreTool.Common.Models;

namespace DatabaseBackupRestoreTool.Data.Import
{
    /// <summary>Opens import files with the reader for their format.</summary>
    public interface IImportFileReaderFactory
    {
        /// <summary>The format implied by the file extension, or null when the extension is not supported.</summary>
        ImportFileFormat? DetectFormat(string filePath);

        /// <summary>Columns, the first <paramref name="previewRows"/> records and the choices the file offers.</summary>
        /// <exception cref="ImportFileException">The file cannot be read with these options.</exception>
        ImportFileInfo Inspect(ImportFileOptions options, int previewRows, CancellationToken cancellationToken);

        /// <summary>A reader positioned before the first record. The caller disposes it.</summary>
        /// <exception cref="ImportFileException">The file cannot be read with these options.</exception>
        IImportRowReader Open(ImportFileOptions options);
    }

    public sealed class ImportFileReaderFactory : IImportFileReaderFactory
    {
        /// <summary>Supported extensions, for the open-file dialog.</summary>
        public const string FileDialogFilter =
            "All supported files|*.xlsx;*.xls;*.csv;*.txt;*.json;*.xml;*.sql|Excel workbooks (*.xlsx; *.xls)|*.xlsx;*.xls|CSV files (*.csv; *.txt)|*.csv;*.txt|"
            + "JSON files (*.json)|*.json|XML files (*.xml)|*.xml|SQL INSERT scripts (*.sql)|*.sql";

        public ImportFileFormat? DetectFormat(string filePath)
        {
            string extension = string.IsNullOrEmpty(filePath) ? string.Empty : Path.GetExtension(filePath).ToLowerInvariant();
            switch (extension)
            {
                case ".xlsx":
                case ".xlsm":
                case ".xls":
                    return ImportFileFormat.Excel;
                case ".csv":
                case ".txt":
                case ".tsv":
                    return ImportFileFormat.Csv;
                case ".json":
                    return ImportFileFormat.Json;
                case ".xml":
                    return ImportFileFormat.Xml;
                case ".sql":
                    return ImportFileFormat.SqlInsert;
                default:
                    return null;
            }
        }

        public ImportFileInfo Inspect(ImportFileOptions options, int previewRows, CancellationToken cancellationToken)
        {
            Guard.NotNull(options, nameof(options));
            var file = new FileInfo(options.FilePath);
            using (IImportRowReader reader = Open(options))
            {
                var rows = new List<object[]>();
                bool more = false;
                while (reader.Read())
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    if (rows.Count >= previewRows)
                    {
                        more = true;
                        break;
                    }

                    rows.Add(reader.Values);
                }

                var info = new ImportFileInfo
                {
                    Format = options.Format,
                    FilePath = file.FullName,
                    FileName = file.Name,
                    SizeBytes = file.Length,
                    LastWriteUtc = file.LastWriteTimeUtc,
                    Columns = reader.Columns,
                    PreviewRows = rows,
                    HasMoreRows = more,
                    EffectiveOptions = reader.EffectiveOptions,
                    Warnings = reader.Warnings
                };

                switch (options.Format)
                {
                    case ImportFileFormat.Excel:
                        info.Sheets = reader.Choices;
                        break;
                    case ImportFileFormat.Xml:
                        info.XmlRowElements = reader.Choices;
                        break;
                    case ImportFileFormat.Json:
                        info.JsonArrayPaths = reader.Choices;
                        break;
                    case ImportFileFormat.SqlInsert:
                        info.SqlTables = reader.Choices;
                        break;
                }

                return info;
            }
        }

        public IImportRowReader Open(ImportFileOptions options)
        {
            Guard.NotNull(options, nameof(options));
            if (string.IsNullOrWhiteSpace(options.FilePath) || !File.Exists(options.FilePath))
            {
                throw new ImportFileException("The file does not exist: " + options.FilePath);
            }

            try
            {
                switch (options.Format)
                {
                    case ImportFileFormat.Excel:
                        return new ExcelImportReader(options);
                    case ImportFileFormat.Csv:
                        return new CsvImportReader(options);
                    case ImportFileFormat.Json:
                        return new JsonImportReader(options);
                    case ImportFileFormat.Xml:
                        return new XmlImportReader(options);
                    case ImportFileFormat.SqlInsert:
                        return new SqlInsertImportReader(options);
                    default:
                        throw new ImportFileException("The file format is not supported.");
                }
            }
            catch (IOException ex)
            {
                throw new ImportFileException("The file cannot be read: " + ex.Message + " Close it in other programs (for example Excel) and try again.", ex);
            }
            catch (UnauthorizedAccessException ex)
            {
                throw new ImportFileException("You have no permission to read the file: " + ex.Message, ex);
            }
        }
    }
}

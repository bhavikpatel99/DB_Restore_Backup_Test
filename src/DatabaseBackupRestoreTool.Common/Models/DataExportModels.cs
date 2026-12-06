using System;
using System.Collections.Generic;
using System.Linq;

namespace DatabaseBackupRestoreTool.Common.Models
{
    /// <summary>File formats of the Data Export module.</summary>
    public enum ExportFileFormat
    {
        /// <summary>Excel workbook (.xlsx), one sheet per table.</summary>
        Excel,

        /// <summary>Comma-separated (or other delimiter) text (.csv).</summary>
        Csv,

        /// <summary>JSON array of objects (.json).</summary>
        Json,

        /// <summary>XML with one element per row (.xml).</summary>
        Xml,

        /// <summary>SQL script with INSERT statements (.sql).</summary>
        SqlInsert
    }

    /// <summary>What is exported for each table.</summary>
    public enum ExportContent
    {
        /// <summary>The rows only.</summary>
        DataOnly,

        /// <summary>A CREATE TABLE script and the rows.</summary>
        StructureAndData,

        /// <summary>A CREATE TABLE script only (no rows).</summary>
        StructureOnly
    }

    /// <summary>How a filter compares a column with the value the user typed.</summary>
    public enum ExportFilterOperator
    {
        EqualTo,
        NotEqualTo,
        GreaterThan,
        GreaterThanOrEqualTo,
        LessThan,
        LessThanOrEqualTo,

        /// <summary>Between the value and the second value, both included.</summary>
        Between,

        /// <summary>Text columns: contains the value (LIKE with the wildcards of the value escaped).</summary>
        Contains,

        NotContains,
        StartsWith,
        EndsWith,
        IsNull,
        IsNotNull
    }

    /// <summary>One filter condition. The value is text typed by the user; it is converted to the column type and sent as a parameter.</summary>
    public sealed class ExportFilter
    {
        public string Column { get; set; }

        public ExportFilterOperator Operator { get; set; }

        public string Value { get; set; }

        /// <summary>Upper bound for <see cref="ExportFilterOperator.Between"/>.</summary>
        public string Value2 { get; set; }

        public ExportFilter Clone()
        {
            return (ExportFilter)MemberwiseClone();
        }

        /// <summary>True for operators that take no value.</summary>
        public static bool TakesNoValue(ExportFilterOperator op)
        {
            return op == ExportFilterOperator.IsNull || op == ExportFilterOperator.IsNotNull;
        }

        /// <summary>True for operators that only apply to text columns.</summary>
        public static bool IsTextOperator(ExportFilterOperator op)
        {
            return op == ExportFilterOperator.Contains || op == ExportFilterOperator.NotContains
                   || op == ExportFilterOperator.StartsWith || op == ExportFilterOperator.EndsWith;
        }

        /// <summary>For example "equal to", "contains".</summary>
        public static string Describe(ExportFilterOperator op)
        {
            switch (op)
            {
                case ExportFilterOperator.EqualTo:
                    return "equal to";
                case ExportFilterOperator.NotEqualTo:
                    return "not equal to";
                case ExportFilterOperator.GreaterThan:
                    return "greater than";
                case ExportFilterOperator.GreaterThanOrEqualTo:
                    return "greater than or equal to";
                case ExportFilterOperator.LessThan:
                    return "less than";
                case ExportFilterOperator.LessThanOrEqualTo:
                    return "less than or equal to";
                case ExportFilterOperator.Between:
                    return "between";
                case ExportFilterOperator.Contains:
                    return "contains";
                case ExportFilterOperator.NotContains:
                    return "does not contain";
                case ExportFilterOperator.StartsWith:
                    return "starts with";
                case ExportFilterOperator.EndsWith:
                    return "ends with";
                case ExportFilterOperator.IsNull:
                    return "is empty (NULL)";
                case ExportFilterOperator.IsNotNull:
                    return "is not empty (NOT NULL)";
                default:
                    return op.ToString();
            }
        }
    }

    /// <summary>One sort column.</summary>
    public sealed class ExportSort
    {
        public string Column { get; set; }

        public bool Descending { get; set; }

        public ExportSort Clone()
        {
            return (ExportSort)MemberwiseClone();
        }
    }

    /// <summary>The columns, filters and sorting chosen for one table.</summary>
    public sealed class ExportTableSelection
    {
        public string Schema { get; set; }

        public string Name { get; set; }

        public string FullName => Schema + "." + Name;

        /// <summary>The columns to export, in this order. Empty means all columns in table order.</summary>
        public IList<string> Columns { get; set; } = new List<string>();

        public IList<ExportFilter> Filters { get; set; } = new List<ExportFilter>();

        /// <summary>True: every filter must match (AND). False: any filter (OR).</summary>
        public bool MatchAllFilters { get; set; } = true;

        public IList<ExportSort> Sort { get; set; } = new List<ExportSort>();

        public bool IsFiltered => Filters != null && Filters.Count > 0;

        public ExportTableSelection Clone()
        {
            return new ExportTableSelection
            {
                Schema = Schema,
                Name = Name,
                Columns = (Columns ?? new List<string>()).ToList(),
                Filters = (Filters ?? new List<ExportFilter>()).Select(f => f.Clone()).ToList(),
                MatchAllFilters = MatchAllFilters,
                Sort = (Sort ?? new List<ExportSort>()).Select(s => s.Clone()).ToList()
            };
        }

        public override string ToString()
        {
            return FullName;
        }
    }

    /// <summary>How the files are written.</summary>
    public sealed class ExportFileOptions
    {
        public const int MinRowsPerInsert = 1;
        public const int MaxRowsPerInsert = 1000;
        public const int DefaultRowsPerInsert = 100;
        public const int MinStatementsPerBatch = 1;
        public const int MaxStatementsPerBatch = 10000;
        public const int DefaultStatementsPerBatch = 100;

        public ExportFileFormat Format { get; set; }

        public ExportContent Content { get; set; } = ExportContent.DataOnly;

        /// <summary>The folder the files are written to.</summary>
        public string DestinationFolder { get; set; }

        /// <summary>Excel and SQL: all tables in one workbook or script. CSV, JSON and XML always write one file per table.</summary>
        public bool SingleFile { get; set; }

        /// <summary>Replace files that already exist. Without it the export refuses to start when a file exists.</summary>
        public bool OverwriteExisting { get; set; }

        // ---------------------------------------------------------------- CSV

        /// <summary>CSV and Excel: a first row with the column names.</summary>
        public bool IncludeHeaders { get; set; } = true;

        public char Delimiter { get; set; } = ',';

        /// <summary>utf-8 (with BOM, opens correctly in Excel), utf-8-nobom, utf-16 or windows-1252.</summary>
        public string EncodingName { get; set; } = "utf-8";

        /// <summary>CSV: text written for NULL. Empty by default; an empty string value is written as "" so the two stay distinct.</summary>
        public string NullText { get; set; } = string.Empty;

        /// <summary>
        /// CSV: prefix text values that start with =, +, -, @, tab or carriage return with an apostrophe, so that a spreadsheet
        /// does not run them as formulas. Off by default because it changes the data.
        /// </summary>
        public bool ProtectFormulas { get; set; }

        // ---------------------------------------------------------------- JSON and XML

        /// <summary>JSON and XML: indented, one value per line.</summary>
        public bool Indented { get; set; } = true;

        // ---------------------------------------------------------------- SQL INSERT

        /// <summary>SQL: rows per INSERT statement (multi-row VALUES, at most 1000 as SQL Server allows).</summary>
        public int RowsPerInsert { get; set; } = DefaultRowsPerInsert;

        /// <summary>SQL: INSERT statements per batch (a GO line after each batch).</summary>
        public int StatementsPerBatch { get; set; } = DefaultStatementsPerBatch;

        /// <summary>SQL: insert the identity values of the table (SET IDENTITY_INSERT ON around the rows).</summary>
        public bool KeepIdentityValues { get; set; } = true;

        public ExportFileOptions Clone()
        {
            return (ExportFileOptions)MemberwiseClone();
        }

        /// <summary>The file extension, with the dot.</summary>
        public static string ExtensionOf(ExportFileFormat format)
        {
            switch (format)
            {
                case ExportFileFormat.Excel:
                    return ".xlsx";
                case ExportFileFormat.Csv:
                    return ".csv";
                case ExportFileFormat.Json:
                    return ".json";
                case ExportFileFormat.Xml:
                    return ".xml";
                case ExportFileFormat.SqlInsert:
                    return ".sql";
                default:
                    throw new ArgumentOutOfRangeException(nameof(format));
            }
        }

        public static string Describe(ExportFileFormat format)
        {
            switch (format)
            {
                case ExportFileFormat.Excel:
                    return "Excel workbook (.xlsx)";
                case ExportFileFormat.Csv:
                    return "CSV (.csv)";
                case ExportFileFormat.Json:
                    return "JSON (.json)";
                case ExportFileFormat.Xml:
                    return "XML (.xml)";
                case ExportFileFormat.SqlInsert:
                    return "SQL INSERT script (.sql)";
                default:
                    return format.ToString();
            }
        }

        public static string Describe(ExportContent content)
        {
            switch (content)
            {
                case ExportContent.DataOnly:
                    return "Data only";
                case ExportContent.StructureAndData:
                    return "Structure and data";
                case ExportContent.StructureOnly:
                    return "Structure only (schema)";
                default:
                    return content.ToString();
            }
        }
    }

    /// <summary>A column as the export reads and writes it.</summary>
    public sealed class ExportColumn
    {
        public string Name { get; set; }

        /// <summary>System type name, lower case (int, nvarchar, ...).</summary>
        public string TypeName { get; set; }

        public string DisplayType { get; set; }

        public int Scale { get; set; }

        public bool IsIdentity { get; set; }

        /// <summary>Computed, rowversion or generated columns: exported as data, but never in INSERT statements.</summary>
        public bool CanInsert { get; set; } = true;

        /// <summary>hierarchyid, geography or geometry (read as text, or as binary for SQL scripts).</summary>
        public bool IsClrType { get; set; }

        public override string ToString()
        {
            return Name;
        }
    }

    /// <summary>Progress of a running export.</summary>
    public sealed class ExportProgress
    {
        public string Message { get; set; }

        /// <summary>The table being exported (schema.name).</summary>
        public string Table { get; set; }

        public int TableNumber { get; set; }

        public int TableCount { get; set; }

        /// <summary>Rows written for the current table.</summary>
        public long TableRows { get; set; }

        /// <summary>Estimated rows of the current table (unfiltered tables only), or null.</summary>
        public long? TableRowsEstimate { get; set; }

        /// <summary>Rows written for all tables so far.</summary>
        public long TotalRows { get; set; }
    }
}

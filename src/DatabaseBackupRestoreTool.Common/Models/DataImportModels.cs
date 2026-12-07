using System;
using System.Collections.Generic;
using System.Linq;

namespace DatabaseBackupRestoreTool.Common.Models
{
    /// <summary>File formats the Data Import module reads.</summary>
    public enum ImportFileFormat
    {
        Excel,
        Csv,
        Json,
        Xml,

        /// <summary>A script of INSERT ... VALUES statements. It is parsed, never executed.</summary>
        SqlInsert
    }

    /// <summary>How imported rows are applied to the table.</summary>
    public enum ImportMode
    {
        /// <summary>Insert new records.</summary>
        InsertOnly,

        /// <summary>Update records whose key columns match; rows without a match are skipped.</summary>
        UpdateExisting,

        /// <summary>Update matching records and insert the others.</summary>
        Upsert,

        /// <summary>Delete all existing records, then insert. Always one transaction; needs typed confirmation.</summary>
        ReplaceData
    }

    public enum ImportTransactionMode
    {
        /// <summary>One transaction for the whole import: any failure rolls everything back.</summary>
        AllOrNothing,

        /// <summary>Each batch is committed; a failure rolls back that batch and stops (earlier batches stay).</summary>
        PerBatch
    }

    /// <summary>What an empty or missing source value means for a destination column.</summary>
    public enum ImportEmptyValueHandling
    {
        /// <summary>Store NULL (the column must allow NULL).</summary>
        Null,

        /// <summary>Insert: the column's default value. Update: keep the current value.</summary>
        ColumnDefault,

        /// <summary>The row is invalid.</summary>
        Error
    }

    /// <summary>Insert Only: rows whose key already exists in the table.</summary>
    public enum ImportExistingRowHandling
    {
        Skip,
        Fail
    }

    /// <summary>Rows that fail validation.</summary>
    public enum ImportInvalidRowHandling
    {
        /// <summary>Nothing is imported while any row is invalid.</summary>
        StopImport,

        /// <summary>Invalid rows are left out and listed in the report.</summary>
        SkipRow
    }

    public enum ImportIdentityHandling
    {
        /// <summary>The identity column is not imported; SQL Server generates the values.</summary>
        GenerateNew,

        /// <summary>The source values are kept (SET IDENTITY_INSERT ON; needs ALTER permission on the table).</summary>
        KeepSourceValues
    }

    public enum ImportIssueSeverity
    {
        Error,
        Warning
    }

    /// <summary>How to read the import file.</summary>
    public sealed class ImportFileOptions
    {
        public const int DefaultPreviewRows = 100;

        public string FilePath { get; set; }

        public ImportFileFormat Format { get; set; }

        /// <summary>Excel: worksheet name (null: the first).</summary>
        public string SheetName { get; set; }

        /// <summary>CSV and Excel: the first row holds the column names.</summary>
        public bool HasHeaderRow { get; set; } = true;

        /// <summary>CSV: field delimiter; null detects comma, semicolon, tab or pipe.</summary>
        public char? Delimiter { get; set; }

        /// <summary>CSV: web name of the encoding (utf-8, windows-1252, ...); null detects it.</summary>
        public string EncodingName { get; set; }

        /// <summary>JSON: dotted path of the array of records (for example "data.items"); null finds it.</summary>
        public string JsonArrayPath { get; set; }

        /// <summary>XML: name of the element that represents one record; null finds the most frequent one.</summary>
        public string XmlRowElement { get; set; }

        /// <summary>SQL: table named in the INSERT statements to read (null: the first one found).</summary>
        public string SqlSourceTable { get; set; }

        /// <summary>Culture for numbers and dates written as text ("" = invariant). ISO formats are always accepted.</summary>
        public string CultureName { get; set; } = string.Empty;

        /// <summary>Optional exact date format (for example dd.MM.yyyy), tried before the culture's formats.</summary>
        public string DateFormat { get; set; }

        /// <summary>Remove leading and trailing white space from text values.</summary>
        public bool TrimValues { get; set; } = true;

        /// <summary>Treat empty text as an empty value (NULL / default) for text columns too.</summary>
        public bool EmptyTextIsNull { get; set; } = true;

        public ImportFileOptions Clone()
        {
            return (ImportFileOptions)MemberwiseClone();
        }

        /// <summary>Stable text describing the options, used to tell whether a validation still applies.</summary>
        public string Fingerprint()
        {
            return string.Join("|", FilePath, Format, SheetName, HasHeaderRow, Delimiter, EncodingName, JsonArrayPath, XmlRowElement,
                SqlSourceTable, CultureName, DateFormat, TrimValues, EmptyTextIsNull);
        }
    }

    public sealed class ImportSourceColumn
    {
        public ImportSourceColumn(int ordinal, string name)
        {
            Ordinal = ordinal;
            Name = name;
        }

        public int Ordinal { get; }

        public string Name { get; }

        public override string ToString()
        {
            return Name;
        }
    }

    /// <summary>What a file contains: columns, the first rows and the choices it offers (sheets, tables, elements).</summary>
    public sealed class ImportFileInfo
    {
        public ImportFileFormat Format { get; set; }

        public string FilePath { get; set; }

        public string FileName { get; set; }

        public long SizeBytes { get; set; }

        public DateTime LastWriteUtc { get; set; }

        public IReadOnlyList<ImportSourceColumn> Columns { get; set; } = new ImportSourceColumn[0];

        /// <summary>The first rows (at most <see cref="ImportFileOptions.DefaultPreviewRows"/>), values as read.</summary>
        public IReadOnlyList<object[]> PreviewRows { get; set; } = new object[0][];

        /// <summary>True when the file has more rows than the preview.</summary>
        public bool HasMoreRows { get; set; }

        /// <summary>Excel: worksheet names.</summary>
        public IReadOnlyList<string> Sheets { get; set; } = new string[0];

        /// <summary>XML: candidate record elements, most frequent first.</summary>
        public IReadOnlyList<string> XmlRowElements { get; set; } = new string[0];

        /// <summary>JSON: paths of arrays of objects.</summary>
        public IReadOnlyList<string> JsonArrayPaths { get; set; } = new string[0];

        /// <summary>SQL: tables named in INSERT statements.</summary>
        public IReadOnlyList<string> SqlTables { get; set; } = new string[0];

        /// <summary>The options actually used (detected delimiter, encoding, sheet, path or element filled in).</summary>
        public ImportFileOptions EffectiveOptions { get; set; }

        public IReadOnlyList<string> Warnings { get; set; } = new string[0];
    }

    /// <summary>One user table of a database.</summary>
    public sealed class ImportTableItem
    {
        public string Schema { get; set; }

        public string Name { get; set; }

        public long? RowCount { get; set; }

        public string FullName => Schema + "." + Name;

        public override string ToString()
        {
            return FullName;
        }
    }

    /// <summary>A column of a table, from the SQL Server catalog.</summary>
    public sealed class TableColumnInfo
    {
        public int Ordinal { get; set; }

        public string Name { get; set; }

        /// <summary>System type name (alias types resolved), lower case: int, nvarchar, decimal, ...</summary>
        public string TypeName { get; set; }

        /// <summary>Alias (user-defined) type name, when the column uses one.</summary>
        public string UserTypeName { get; set; }

        /// <summary>Characters for char types, bytes for binary types; -1 for (max).</summary>
        public int MaxLength { get; set; }

        public int Precision { get; set; }

        public int Scale { get; set; }

        public bool IsNullable { get; set; }

        public bool IsIdentity { get; set; }

        public bool IsComputed { get; set; }

        public bool IsRowVersion => TypeName == "timestamp" || TypeName == "rowversion";

        /// <summary>Temporal period column (GENERATED ALWAYS AS ROW START/END) or other generated column.</summary>
        public bool IsGeneratedAlways { get; set; }

        public bool HasDefault { get; set; }

        /// <summary>Default definition as stored by SQL Server, for display only.</summary>
        public string DefaultDefinition { get; set; }

        public bool IsPrimaryKey { get; set; }

        public string CollationName { get; set; }

        /// <summary>False for computed, rowversion and generated columns.</summary>
        public bool CanImport => !IsComputed && !IsRowVersion && !IsGeneratedAlways;

        /// <summary>A value must be supplied: NOT NULL, no default, not identity and importable.</summary>
        public bool IsRequired => CanImport && !IsNullable && !HasDefault && !IsIdentity;

        public string NotImportableReason => IsComputed ? "computed column" : IsRowVersion ? "rowversion column" : IsGeneratedAlways ? "generated by SQL Server" : null;

        /// <summary>For example nvarchar(50), decimal(18,2), varbinary(max).</summary>
        public string DisplayType
        {
            get
            {
                switch (TypeName)
                {
                    case "char":
                    case "varchar":
                    case "nchar":
                    case "nvarchar":
                    case "binary":
                    case "varbinary":
                        return TypeName + "(" + (MaxLength < 0 ? "max" : MaxLength.ToString(System.Globalization.CultureInfo.InvariantCulture)) + ")";
                    case "decimal":
                    case "numeric":
                        return TypeName + "(" + Precision.ToString(System.Globalization.CultureInfo.InvariantCulture) + "," + Scale.ToString(System.Globalization.CultureInfo.InvariantCulture) + ")";
                    case "datetime2":
                    case "time":
                    case "datetimeoffset":
                        return Scale == 7 ? TypeName : TypeName + "(" + Scale.ToString(System.Globalization.CultureInfo.InvariantCulture) + ")";
                    default:
                        return TypeName;
                }
            }
        }

        public override string ToString()
        {
            return Name;
        }
    }

    /// <summary>A table's structure as the importer needs it.</summary>
    public sealed class TableSchemaInfo
    {
        public string DatabaseName { get; set; }

        public string Schema { get; set; }

        public string Name { get; set; }

        public int ObjectId { get; set; }

        public IReadOnlyList<TableColumnInfo> Columns { get; set; } = new TableColumnInfo[0];

        /// <summary>Unique indexes and constraints other than the primary key (column names).</summary>
        public IReadOnlyList<IReadOnlyList<string>> UniqueKeys { get; set; } = new IReadOnlyList<string>[0];

        public long? RowCount { get; set; }

        public int TriggerCount { get; set; }

        /// <summary>Foreign keys in other tables that reference this table.</summary>
        public int ReferencedByCount { get; set; }

        public bool IsSystemVersioned { get; set; }

        public bool IsMemoryOptimized { get; set; }

        public string FullName => Schema + "." + Name;

        public IReadOnlyList<TableColumnInfo> PrimaryKey => Columns.Where(c => c.IsPrimaryKey).ToArray();

        public TableColumnInfo IdentityColumn => Columns.FirstOrDefault(c => c.IsIdentity);

        public TableColumnInfo Find(string columnName)
        {
            return Columns.FirstOrDefault(c => string.Equals(c.Name, columnName, StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>True when the columns are the primary key or a unique key (in any order).</summary>
        public bool IsUniqueKey(IEnumerable<string> columnNames)
        {
            var wanted = new HashSet<string>(columnNames, StringComparer.OrdinalIgnoreCase);
            if (wanted.Count == 0)
            {
                return false;
            }

            IReadOnlyList<TableColumnInfo> primaryKey = PrimaryKey;
            if (primaryKey.Count > 0 && primaryKey.All(c => wanted.Contains(c.Name)))
            {
                return true;
            }

            return UniqueKeys.Any(key => key.Count > 0 && key.All(wanted.Contains));
        }
    }

    /// <summary>Source column for one destination column.</summary>
    public sealed class ImportColumnMapping
    {
        public string TargetColumn { get; set; }

        /// <summary>Source column name; null when the destination column is not imported.</summary>
        public string SourceColumn { get; set; }

        public ImportEmptyValueHandling EmptyValues { get; set; }

        /// <summary>Used to match existing records (Update, Upsert; Insert Only duplicate check).</summary>
        public bool IsKey { get; set; }

        public bool IsMapped => !string.IsNullOrEmpty(SourceColumn);

        public ImportColumnMapping Clone()
        {
            return (ImportColumnMapping)MemberwiseClone();
        }
    }

    /// <summary>One validation finding.</summary>
    public sealed class ImportIssue
    {
        /// <summary>1-based data row number (0 for problems that concern the whole file).</summary>
        public long RowNumber { get; set; }

        /// <summary>Where the row is in the file: "line 12", "row 13", "record 5", "statement 2, row 3".</summary>
        public string Location { get; set; }

        public string Column { get; set; }

        public ImportIssueSeverity Severity { get; set; }

        public string Message { get; set; }

        /// <summary>The offending value, shortened for display. Never stored in the history.</summary>
        public string Value { get; set; }
    }

    /// <summary>Lifecycle of a data operation (import, export, query, table edit) in the central history.</summary>
    public enum DataOperationStatus
    {
        Running,
        Succeeded,

        /// <summary>Finished, but some rows were skipped (invalid rows left out, existing keys skipped).</summary>
        CompletedWithWarnings,

        /// <summary>Some batches were committed before a failure (per-batch transactions).</summary>
        PartiallyCompleted,
        Failed,
        Cancelled,

        /// <summary>The application ended while the operation was running.</summary>
        Interrupted
    }

    public static class DataOperationTypes
    {
        public const string Import = "Import";
        public const string Export = "Export";
        public const string Query = "Query";
        public const string TableEdit = "TableEdit";
        public const string ObjectExecution = "ObjectExecution";
    }

    /// <summary>One entry of the central data-operation history (dbo.DataOperation, schema version 10).</summary>
    public sealed class DataOperationRecord
    {
        public Guid DataOperationId { get; set; }

        public string OperationType { get; set; }

        public string ServerName { get; set; }

        public string DatabaseName { get; set; }

        /// <summary>Table or object (schema.name), or several separated by commas.</summary>
        public string ObjectName { get; set; }

        public bool IsProduction { get; set; }

        /// <summary>File name only (never the folder).</summary>
        public string SourceName { get; set; }

        public string SourceFormat { get; set; }

        public string FileSha256 { get; set; }

        public long? FileSizeBytes { get; set; }

        public string Mode { get; set; }

        public string TransactionMode { get; set; }

        public int? BatchSize { get; set; }

        public DataOperationStatus Status { get; set; }

        public string StatusMessage { get; set; }

        public long? RowsRead { get; set; }

        public long? RowsInserted { get; set; }

        public long? RowsUpdated { get; set; }

        public long? RowsDeleted { get; set; }

        public long? RowsSkipped { get; set; }

        public long? RowsRejected { get; set; }

        public long? RowsReturned { get; set; }

        /// <summary>Rows changed by a custom query (INSERT, UPDATE, DELETE and MERGE together). Schema version 12.</summary>
        public long? RowsAffected { get; set; }

        public int? ErrorNumber { get; set; }

        public string ErrorMessage { get; set; }

        /// <summary>Options and mapping summary (masked; never values from the file).</summary>
        public string Details { get; set; }

        public long? BackupHistoryId { get; set; }

        public string ExecutedBy { get; set; }

        public string MachineName { get; set; }

        public string AppVersion { get; set; }

        public DateTime StartedUtc { get; set; }

        /// <summary>
        /// When the operation starts, Running operations of the same user and machine that started before this time are marked
        /// Interrupted: the time this application instance started, as older ones cannot still be running. Operations of this
        /// instance (the other tables of a multi-table export, an import running on another page) are left alone.
        /// Null marks all of them (schema version 10 behaviour). Not stored.
        /// </summary>
        public DateTime? InterruptRunningBeforeUtc { get; set; }

        public DateTime? CompletedUtc { get; set; }

        public long? DurationMs { get; set; }
    }

    /// <summary>A history entry with its issues (row number, column and message; values are never stored).</summary>
    public sealed class DataOperationDetail
    {
        public DataOperationRecord Operation { get; set; }

        public IReadOnlyList<ImportIssue> Issues { get; set; } = new ImportIssue[0];
    }

    /// <summary>Filters for the data-operation history (all optional).</summary>
    public sealed class DataOperationSearchCriteria
    {
        public string OperationType { get; set; }

        public string ServerName { get; set; }

        public string DatabaseName { get; set; }

        public string ObjectName { get; set; }

        public DataOperationStatus? Status { get; set; }

        public DateTime? FromUtc { get; set; }

        public DateTime? ToUtc { get; set; }

        public string Text { get; set; }

        public int Top { get; set; } = 200;
    }
}

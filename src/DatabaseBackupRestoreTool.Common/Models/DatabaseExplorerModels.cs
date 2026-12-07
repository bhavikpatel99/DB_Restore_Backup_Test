using System;
using System.Collections.Generic;

namespace DatabaseBackupRestoreTool.Common.Models
{
    /// <summary>The kinds of objects the Database Explorer lists (one tree folder each).</summary>
    public enum ExplorerObjectKind
    {
        Table,
        View,
        Procedure,
        Function,

        /// <summary>A DML trigger on a table or view.</summary>
        Trigger,

        /// <summary>A database-scoped DDL trigger (no schema, no parent table).</summary>
        DatabaseTrigger
    }

    /// <summary>One user object of a database (system objects shipped with SQL Server are not listed).</summary>
    public sealed class ExplorerObject
    {
        public int ObjectId { get; set; }

        /// <summary>Schema; null for database triggers.</summary>
        public string Schema { get; set; }

        public string Name { get; set; }

        public ExplorerObjectKind Kind { get; set; }

        /// <summary>sys.objects.type (U, V, P, FN, IF, TF, TR, ...).</summary>
        public string TypeCode { get; set; }

        /// <summary>sys.objects.type_desc, e.g. SQL_INLINE_TABLE_VALUED_FUNCTION.</summary>
        public string TypeDescription { get; set; }

        /// <summary>Table or view of a DML trigger.</summary>
        public string ParentSchema { get; set; }

        public string ParentName { get; set; }

        public int? ParentObjectId { get; set; }

        public DateTime? CreatedUtc { get; set; }

        public DateTime? ModifiedUtc { get; set; }

        /// <summary>Rows of a table (from the partition catalog, without reading the table).</summary>
        public long? RowCount { get; set; }

        /// <summary>Triggers only.</summary>
        public bool IsDisabled { get; set; }

        public string FullName => Schema == null ? Name : Schema + "." + Name;

        public string ParentFullName => ParentName == null ? null : ParentSchema + "." + ParentName;

        public override string ToString()
        {
            return FullName;
        }
    }

    public sealed class ExplorerSchema
    {
        public string Name { get; set; }

        public string Owner { get; set; }

        public int ObjectCount { get; set; }
    }

    /// <summary>The objects and schemas of one database, as read for the tree.</summary>
    public sealed class DatabaseContents
    {
        /// <summary>At most this many objects are listed per database.</summary>
        public const int MaxObjects = 20000;

        public string DatabaseName { get; set; }

        public IReadOnlyList<ExplorerObject> Objects { get; set; } = new ExplorerObject[0];

        public IReadOnlyList<ExplorerSchema> Schemas { get; set; } = new ExplorerSchema[0];

        /// <summary>True when the database has more than <see cref="MaxObjects"/> objects; the rest are not listed.</summary>
        public bool Truncated { get; set; }

        public DateTime ReadUtc { get; set; }
    }

    public enum ExplorerDependencyDirection
    {
        /// <summary>The selected object uses this object.</summary>
        References,

        /// <summary>This object uses the selected object.</summary>
        ReferencedBy
    }

    public sealed class ExplorerDependency
    {
        public ExplorerDependencyDirection Direction { get; set; }

        /// <summary>Another database, for three-part names; null for the same database.</summary>
        public string DatabaseName { get; set; }

        public string Schema { get; set; }

        public string Name { get; set; }

        /// <summary>sys.objects.type_desc, or null when the name does not resolve to an object.</summary>
        public string ObjectType { get; set; }

        /// <summary>"Foreign key FK_x", "Trigger", "Code", "Code (schema-bound)".</summary>
        public string Via { get; set; }

        public bool IsResolved { get; set; }

        public string FullName => (DatabaseName == null ? string.Empty : DatabaseName + ".") + (string.IsNullOrEmpty(Schema) ? Name : Schema + "." + Name);
    }

    /// <summary>A foreign key of another table that references the selected table.</summary>
    public sealed class ExplorerIncomingForeignKey
    {
        public string Name { get; set; }

        public string ReferencingSchema { get; set; }

        public string ReferencingTable { get; set; }

        public IList<string> Columns { get; set; } = new List<string>();

        public IList<string> ReferencedColumns { get; set; } = new List<string>();

        public string DeleteAction { get; set; }

        public string UpdateAction { get; set; }

        public bool IsDisabled { get; set; }

        public bool IsNotTrusted { get; set; }
    }

    public sealed class ExplorerParameter
    {
        public string Name { get; set; }

        /// <summary>e.g. nvarchar(50), decimal(18, 2), dbo.IdList READONLY.</summary>
        public string TypeText { get; set; }

        public bool IsOutput { get; set; }

        public bool IsReadOnly { get; set; }

        /// <summary>Known only for CLR modules; T-SQL defaults are part of the definition.</summary>
        public bool HasDefault { get; set; }
    }

    public sealed class ExplorerColumn
    {
        public string Name { get; set; }

        public string TypeText { get; set; }

        public bool IsNullable { get; set; }
    }

    public sealed class ExplorerProperty
    {
        public ExplorerProperty()
        {
        }

        public ExplorerProperty(string group, string name, string value)
        {
            Group = group;
            Name = name;
            Value = value;
        }

        public string Group { get; set; }

        public string Name { get; set; }

        public string Value { get; set; }
    }

    /// <summary>Everything the explorer shows about one object, read from the catalog only (never from the data).</summary>
    public sealed class ExplorerObjectDetails
    {
        public ExplorerObject Object { get; set; }

        /// <summary>The CREATE text of a view, procedure, function or trigger; null when hidden.</summary>
        public string Definition { get; set; }

        /// <summary>Why <see cref="Definition"/> is null (encrypted, or no VIEW DEFINITION permission).</summary>
        public string DefinitionNote { get; set; }

        public IList<ExplorerParameter> Parameters { get; set; } = new List<ExplorerParameter>();

        /// <summary>Result columns of a view or table-valued function.</summary>
        public IList<ExplorerColumn> Columns { get; set; } = new List<ExplorerColumn>();

        public IList<ExplorerProperty> Properties { get; set; } = new List<ExplorerProperty>();

        public IList<ExplorerDependency> Dependencies { get; set; } = new List<ExplorerDependency>();

        public IList<ExplorerIncomingForeignKey> IncomingForeignKeys { get; set; } = new List<ExplorerIncomingForeignKey>();

        /// <summary>DML triggers defined on a table or view.</summary>
        public IList<ExplorerObject> Triggers { get; set; } = new List<ExplorerObject>();
    }

    /// <summary>One page of table rows as read by the Database Explorer (never the whole table).</summary>
    public sealed class TableDataPage
    {
        /// <summary>Large values (max types, text, xml, ...) are read up to this many characters or bytes.</summary>
        public const int MaxCellLength = 4000;

        public const int DefaultPageSize = 200;

        public const int MaxPageSize = 5000;

        /// <summary>The columns read, in table order.</summary>
        public IReadOnlyList<TableColumnInfo> Columns { get; set; } = new TableColumnInfo[0];

        /// <summary>Cell values (null for SQL NULL), one array per row, in <see cref="Columns"/> order.</summary>
        public IList<object[]> Rows { get; set; } = new List<object[]>();

        /// <summary>Per row: which cells were cut at <see cref="MaxCellLength"/>; null for a row with none.</summary>
        public IList<bool[]> TruncatedCells { get; set; } = new List<bool[]>();

        /// <summary>Rows skipped before this page.</summary>
        public long Offset { get; set; }

        public int PageSize { get; set; }

        /// <summary>True when more rows follow this page.</summary>
        public bool HasMoreRows { get; set; }

        /// <summary>Rows matching the search and filters, when known.</summary>
        public long? TotalRows { get; set; }

        /// <summary>True when <see cref="TotalRows"/> comes from the catalog (no filter), not from COUNT_BIG.</summary>
        public bool TotalRowsIsEstimate { get; set; }

        /// <summary>Why the total is unknown (for example the count timed out).</summary>
        public string CountNote { get; set; }

        public TimeSpan Elapsed { get; set; }

        public bool IsTruncated(int row, int column)
        {
            bool[] cells = row >= 0 && row < TruncatedCells.Count ? TruncatedCells[row] : null;
            return cells != null && column >= 0 && column < cells.Length && cells[column];
        }
    }
}

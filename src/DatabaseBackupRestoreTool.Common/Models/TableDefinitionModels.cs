using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace DatabaseBackupRestoreTool.Common.Models
{
    /// <summary>
    /// The full structure of a table as read from the SQL Server catalog: columns, keys, indexes, check constraints and
    /// foreign keys. Used to script CREATE TABLE statements (Data Export "structure"; later Schema Comparison and the
    /// Object Manager).
    /// </summary>
    public sealed class TableDefinition
    {
        public string DatabaseName { get; set; }

        public string Schema { get; set; }

        public string Name { get; set; }

        public string FullName => Schema + "." + Name;

        public int ObjectId { get; set; }

        /// <summary>The database default collation (column collations equal to it are not scripted).</summary>
        public string DatabaseCollation { get; set; }

        /// <summary>0 = normal, 1 = history table, 2 = system-versioned (temporal).</summary>
        public int TemporalType { get; set; }

        public bool IsMemoryOptimized { get; set; }

        public long? RowCount { get; set; }

        public IList<TableDefinitionColumn> Columns { get; set; } = new List<TableDefinitionColumn>();

        /// <summary>Primary key, unique constraints and indexes (clustered and nonclustered rowstore only).</summary>
        public IList<TableIndexDefinition> Indexes { get; set; } = new List<TableIndexDefinition>();

        public IList<TableCheckDefinition> CheckConstraints { get; set; } = new List<TableCheckDefinition>();

        public IList<TableForeignKeyDefinition> ForeignKeys { get; set; } = new List<TableForeignKeyDefinition>();

        /// <summary>Index kinds the script leaves out (columnstore, XML, spatial, full-text), by name.</summary>
        public IList<string> SkippedIndexes { get; set; } = new List<string>();

        public TableIndexDefinition PrimaryKey => Indexes.FirstOrDefault(i => i.IsPrimaryKey);
    }

    public sealed class TableDefinitionColumn
    {
        public int Ordinal { get; set; }

        public string Name { get; set; }

        /// <summary>System type name, lower case; CLR types by their name (hierarchyid, geography, geometry).</summary>
        public string TypeName { get; set; }

        /// <summary>Alias type (schema.name) the column was declared with, or null. Scripts use the base type.</summary>
        public string AliasTypeName { get; set; }

        /// <summary>Characters for character types, bytes for binary types, -1 for (max).</summary>
        public int MaxLength { get; set; }

        public int Precision { get; set; }

        public int Scale { get; set; }

        public bool IsNullable { get; set; }

        public bool IsIdentity { get; set; }

        /// <summary>Identity seed and increment as SQL Server stores them (numeric text).</summary>
        public string IdentitySeed { get; set; }

        public string IdentityIncrement { get; set; }

        public bool IsComputed { get; set; }

        public string ComputedDefinition { get; set; }

        public bool IsPersisted { get; set; }

        public string CollationName { get; set; }

        /// <summary>Name of the default constraint; null when SQL Server named it (the script lets the server name it again).</summary>
        public string DefaultName { get; set; }

        public string DefaultDefinition { get; set; }

        public bool IsRowGuidCol { get; set; }

        public bool IsSparse { get; set; }

        /// <summary>0 = no, 1 = AS ROW START, 2 = AS ROW END (temporal period columns), other values = other generated columns.</summary>
        public int GeneratedAlwaysType { get; set; }

        /// <summary>The XML schema collection of a typed xml column, or null.</summary>
        public string XmlSchemaCollection { get; set; }

        public bool IsRowVersion => TypeName == "timestamp" || TypeName == "rowversion";

        /// <summary>For example nvarchar(50), decimal(18,2), varbinary(max), datetime2(3).</summary>
        public string SqlType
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
                        return TypeName + "(" + (MaxLength < 0 ? "max" : MaxLength.ToString(CultureInfo.InvariantCulture)) + ")";
                    case "decimal":
                    case "numeric":
                        return TypeName + "(" + Precision.ToString(CultureInfo.InvariantCulture) + ", " + Scale.ToString(CultureInfo.InvariantCulture) + ")";
                    case "datetime2":
                    case "time":
                    case "datetimeoffset":
                        return TypeName + "(" + Scale.ToString(CultureInfo.InvariantCulture) + ")";
                    case "float":
                        return Precision == 53 || Precision == 0 ? "float" : "float(" + Precision.ToString(CultureInfo.InvariantCulture) + ")";
                    case "timestamp":
                        return "rowversion";
                    default:
                        return TypeName;
                }
            }
        }
    }

    public sealed class TableIndexColumn
    {
        public string Name { get; set; }

        public bool Descending { get; set; }
    }

    public sealed class TableIndexDefinition
    {
        public string Name { get; set; }

        /// <summary>True when SQL Server generated the name of the constraint (the script leaves the name out).</summary>
        public bool IsSystemNamed { get; set; }

        public bool IsPrimaryKey { get; set; }

        public bool IsUniqueConstraint { get; set; }

        public bool IsUnique { get; set; }

        public bool IsClustered { get; set; }

        public bool IsDisabled { get; set; }

        public bool IgnoreDuplicateKey { get; set; }

        /// <summary>Filtered index predicate, or null.</summary>
        public string FilterDefinition { get; set; }

        public IList<TableIndexColumn> KeyColumns { get; set; } = new List<TableIndexColumn>();

        public IList<string> IncludedColumns { get; set; } = new List<string>();

        /// <summary>Primary key or unique constraint (scripted inside CREATE TABLE).</summary>
        public bool IsConstraint => IsPrimaryKey || IsUniqueConstraint;
    }

    public sealed class TableCheckDefinition
    {
        public string Name { get; set; }

        public bool IsSystemNamed { get; set; }

        public string Definition { get; set; }

        public bool IsDisabled { get; set; }
    }

    public sealed class TableForeignKeyDefinition
    {
        public string Name { get; set; }

        public IList<string> Columns { get; set; } = new List<string>();

        public string ReferencedSchema { get; set; }

        public string ReferencedTable { get; set; }

        public IList<string> ReferencedColumns { get; set; } = new List<string>();

        /// <summary>NO_ACTION, CASCADE, SET_NULL or SET_DEFAULT.</summary>
        public string DeleteAction { get; set; }

        public string UpdateAction { get; set; }

        public bool IsDisabled { get; set; }

        public bool NotForReplication { get; set; }
    }
}

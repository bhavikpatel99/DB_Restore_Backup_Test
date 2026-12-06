using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using DatabaseBackupRestoreTool.Common.Helpers;
using DatabaseBackupRestoreTool.Common.Models;

namespace DatabaseBackupRestoreTool.Data.Schema
{
    /// <summary>
    /// Scripts a table read by <see cref="SqlTableDefinitionReader"/> as T-SQL batches that are safe to run more than once:
    /// <list type="bullet">
    /// <item>CREATE SCHEMA when the schema is missing;</item>
    /// <item>CREATE TABLE when the table does not exist, with columns (character columns with their collation, always
    /// written), identity, defaults, computed columns, the primary key, unique and check constraints;</item>
    /// <item>CREATE INDEX for each other index that does not exist;</item>
    /// <item>foreign keys separately (<see cref="ScriptForeignKeys"/>), added only when the referenced table exists.</item>
    /// </list>
    /// The scripts never drop or alter existing objects. Names are quoted like QUOTENAME and literals escaped. Names that
    /// SQL Server generated (constraints) are left out so the target server names them again.
    /// </summary>
    public static class TableScriptGenerator
    {
        private static readonly Regex SafeCollation = new Regex("^[A-Za-z0-9_]+$", RegexOptions.CultureInvariant);

        /// <summary>[name] with ] doubled, like QUOTENAME.</summary>
        public static string QuoteName(string name)
        {
            Guard.NotNull(name, nameof(name));
            return "[" + name.Replace("]", "]]") + "]";
        }

        /// <summary>[schema].[name].</summary>
        public static string QuoteName(string schema, string name)
        {
            return QuoteName(schema) + "." + QuoteName(name);
        }

        /// <summary>N'text' with quotes doubled.</summary>
        public static string UnicodeLiteral(string text)
        {
            return "N'" + (text ?? string.Empty).Replace("'", "''") + "'";
        }

        /// <summary>The batches that create the schema (if needed), the table and its indexes. No GO lines.</summary>
        public static IReadOnlyList<string> ScriptTable(TableDefinition table)
        {
            Guard.NotNull(table, nameof(table));
            var batches = new List<string>();
            string fullName = QuoteName(table.Schema, table.Name);
            if (!string.Equals(table.Schema, "dbo", StringComparison.OrdinalIgnoreCase))
            {
                batches.Add("IF SCHEMA_ID(" + UnicodeLiteral(table.Schema) + ") IS NULL\r\n    EXEC(" + UnicodeLiteral("CREATE SCHEMA " + QuoteName(table.Schema)) + ");");
            }

            var lines = new List<string>();
            foreach (TableDefinitionColumn column in table.Columns.OrderBy(c => c.Ordinal))
            {
                lines.Add(ColumnDefinition(table, column));
            }

            foreach (TableIndexDefinition constraint in table.Indexes.Where(i => i.IsConstraint && !i.IsDisabled))
            {
                lines.Add(KeyConstraint(constraint));
            }

            foreach (TableCheckDefinition check in table.CheckConstraints.Where(c => !string.IsNullOrEmpty(c.Definition)))
            {
                lines.Add((check.IsSystemNamed && !check.IsDisabled ? string.Empty : "CONSTRAINT " + QuoteName(check.Name) + " ") + "CHECK " + check.Definition);
            }

            var create = new StringBuilder();
            create.Append("IF OBJECT_ID(").Append(UnicodeLiteral(fullName)).Append(", N'U') IS NULL\r\nBEGIN\r\n");
            create.Append("    CREATE TABLE ").Append(fullName).Append("\r\n    (\r\n");
            for (int i = 0; i < lines.Count; i++)
            {
                create.Append("        ").Append(lines[i]).Append(i < lines.Count - 1 ? ",\r\n" : "\r\n");
            }

            create.Append("    );\r\n");
            foreach (TableCheckDefinition check in table.CheckConstraints.Where(c => c.IsDisabled && !string.IsNullOrEmpty(c.Definition)))
            {
                create.Append("    ALTER TABLE ").Append(fullName).Append(" NOCHECK CONSTRAINT ").Append(QuoteName(check.Name)).Append(";\r\n");
            }

            create.Append("END");
            batches.Add(create.ToString());

            foreach (TableIndexDefinition index in table.Indexes.Where(i => !i.IsConstraint && !i.IsDisabled).OrderBy(i => i.IsClustered ? 0 : 1))
            {
                batches.Add("IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(" + UnicodeLiteral(fullName) + ") AND name = " + UnicodeLiteral(index.Name) + ")\r\n    "
                            + CreateIndex(fullName, index));
            }

            return batches;
        }

        /// <summary>One batch per foreign key; each is added only when it is missing and the referenced table exists.</summary>
        public static IReadOnlyList<string> ScriptForeignKeys(TableDefinition table)
        {
            Guard.NotNull(table, nameof(table));
            string fullName = QuoteName(table.Schema, table.Name);
            var batches = new List<string>();
            foreach (TableForeignKeyDefinition foreignKey in table.ForeignKeys.Where(f => f.Columns.Count > 0))
            {
                string referenced = QuoteName(foreignKey.ReferencedSchema, foreignKey.ReferencedTable);
                var text = new StringBuilder();
                text.Append("IF OBJECT_ID(").Append(UnicodeLiteral(QuoteName(table.Schema, foreignKey.Name))).Append(", N'F') IS NULL")
                    .Append(" AND OBJECT_ID(").Append(UnicodeLiteral(referenced)).Append(", N'U') IS NOT NULL\r\n");
                text.Append("    ALTER TABLE ").Append(fullName).Append(foreignKey.IsDisabled ? " WITH NOCHECK" : " WITH CHECK")
                    .Append(" ADD CONSTRAINT ").Append(QuoteName(foreignKey.Name))
                    .Append(" FOREIGN KEY (").Append(string.Join(", ", foreignKey.Columns.Select(QuoteName))).Append(")")
                    .Append(" REFERENCES ").Append(referenced).Append(" (").Append(string.Join(", ", foreignKey.ReferencedColumns.Select(QuoteName))).Append(")");
                string onDelete = Action(foreignKey.DeleteAction);
                if (onDelete != null)
                {
                    text.Append(" ON DELETE ").Append(onDelete);
                }

                string onUpdate = Action(foreignKey.UpdateAction);
                if (onUpdate != null)
                {
                    text.Append(" ON UPDATE ").Append(onUpdate);
                }

                if (foreignKey.NotForReplication)
                {
                    text.Append(" NOT FOR REPLICATION");
                }

                text.Append(";");
                if (foreignKey.IsDisabled)
                {
                    text.Append("\r\nIF OBJECT_ID(").Append(UnicodeLiteral(QuoteName(table.Schema, foreignKey.Name))).Append(", N'F') IS NOT NULL\r\n    ALTER TABLE ")
                        .Append(fullName).Append(" NOCHECK CONSTRAINT ").Append(QuoteName(foreignKey.Name)).Append(";");
                }

                batches.Add(text.ToString());
            }

            return batches;
        }

        /// <summary>What the script leaves out or changes, for the user (one sentence each).</summary>
        public static IReadOnlyList<string> Notes(TableDefinition table)
        {
            Guard.NotNull(table, nameof(table));
            var notes = new List<string>();
            string[] aliases = table.Columns.Where(c => c.AliasTypeName != null).Select(c => c.Name + " (" + c.AliasTypeName + ")").ToArray();
            if (aliases.Length > 0)
            {
                notes.Add("Columns with alias types are scripted with the base type: " + string.Join(", ", aliases) + ".");
            }

            string[] typedXml = table.Columns.Where(c => c.XmlSchemaCollection != null).Select(c => c.Name).ToArray();
            if (typedXml.Length > 0)
            {
                notes.Add("XML schema collections are not scripted; these columns become untyped xml: " + string.Join(", ", typedXml) + ".");
            }

            if (table.TemporalType == 2)
            {
                notes.Add("System versioning is not scripted: the period columns become ordinary datetime2 columns and the history table is not created.");
            }

            if (table.IsMemoryOptimized)
            {
                notes.Add("The table is memory-optimized; the script creates a disk-based table.");
            }

            if (table.SkippedIndexes.Count > 0)
            {
                notes.Add("Columnstore, XML, spatial and hash indexes are not scripted: " + string.Join(", ", table.SkippedIndexes) + ".");
            }

            string[] disabled = table.Indexes.Where(i => i.IsDisabled).Select(i => i.Name).ToArray();
            if (disabled.Length > 0)
            {
                notes.Add("Disabled indexes are not scripted: " + string.Join(", ", disabled) + ".");
            }

            notes.Add("Storage options (filegroups, partitioning, compression) are not scripted; the table is created on the default filegroup.");
            return notes;
        }

        private static string ColumnDefinition(TableDefinition table, TableDefinitionColumn column)
        {
            var text = new StringBuilder(QuoteName(column.Name));
            if (column.IsComputed && !string.IsNullOrEmpty(column.ComputedDefinition))
            {
                text.Append(" AS ").Append(column.ComputedDefinition);
                if (column.IsPersisted)
                {
                    text.Append(" PERSISTED");
                    if (!column.IsNullable)
                    {
                        text.Append(" NOT NULL");
                    }
                }

                return text.ToString();
            }

            text.Append(' ').Append(column.SqlType);
            if (column.IsSparse)
            {
                text.Append(" SPARSE");
            }

            // Always explicit (also when it is the source database's default): the table keeps its comparison rules and,
            // for char/varchar, its code page in a database or on a server with another default collation.
            if (!string.IsNullOrEmpty(column.CollationName) && SafeCollation.IsMatch(column.CollationName))
            {
                text.Append(" COLLATE ").Append(column.CollationName);
            }

            if (column.IsIdentity)
            {
                text.Append(" IDENTITY(").Append(Numeric(column.IdentitySeed, "1")).Append(", ").Append(Numeric(column.IdentityIncrement, "1")).Append(")");
            }

            if (column.IsRowGuidCol)
            {
                text.Append(" ROWGUIDCOL");
            }

            text.Append(column.IsNullable ? " NULL" : " NOT NULL");
            if (!string.IsNullOrEmpty(column.DefaultDefinition))
            {
                if (!string.IsNullOrEmpty(column.DefaultName))
                {
                    text.Append(" CONSTRAINT ").Append(QuoteName(column.DefaultName));
                }

                text.Append(" DEFAULT ").Append(column.DefaultDefinition);
            }

            return text.ToString();
        }

        private static string KeyConstraint(TableIndexDefinition index)
        {
            var text = new StringBuilder();
            if (!index.IsSystemNamed)
            {
                text.Append("CONSTRAINT ").Append(QuoteName(index.Name)).Append(' ');
            }

            text.Append(index.IsPrimaryKey ? "PRIMARY KEY" : "UNIQUE").Append(index.IsClustered ? " CLUSTERED" : " NONCLUSTERED");
            text.Append(" (").Append(KeyColumns(index)).Append(")");
            if (index.IgnoreDuplicateKey)
            {
                text.Append(" WITH (IGNORE_DUP_KEY = ON)");
            }

            return text.ToString();
        }

        private static string CreateIndex(string fullName, TableIndexDefinition index)
        {
            var text = new StringBuilder("CREATE ");
            if (index.IsUnique)
            {
                text.Append("UNIQUE ");
            }

            text.Append(index.IsClustered ? "CLUSTERED" : "NONCLUSTERED").Append(" INDEX ").Append(QuoteName(index.Name))
                .Append(" ON ").Append(fullName).Append(" (").Append(KeyColumns(index)).Append(")");
            if (index.IncludedColumns.Count > 0)
            {
                text.Append(" INCLUDE (").Append(string.Join(", ", index.IncludedColumns.Select(QuoteName))).Append(")");
            }

            if (!string.IsNullOrEmpty(index.FilterDefinition))
            {
                text.Append(" WHERE ").Append(index.FilterDefinition);
            }

            if (index.IgnoreDuplicateKey)
            {
                text.Append(" WITH (IGNORE_DUP_KEY = ON)");
            }

            return text.Append(";").ToString();
        }

        private static string KeyColumns(TableIndexDefinition index)
        {
            return string.Join(", ", index.KeyColumns.Select(c => QuoteName(c.Name) + (c.Descending ? " DESC" : " ASC")));
        }

        private static string Action(string action)
        {
            switch ((action ?? string.Empty).ToUpperInvariant())
            {
                case "CASCADE":
                    return "CASCADE";
                case "SET_NULL":
                    return "SET NULL";
                case "SET_DEFAULT":
                    return "SET DEFAULT";
                default:
                    return null;
            }
        }

        /// <summary>The identity seed or increment, only when it is a plain number (it is put into the script as is).</summary>
        private static string Numeric(string value, string fallback)
        {
            decimal parsed;
            return !string.IsNullOrEmpty(value) && decimal.TryParse(value, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out parsed)
                ? parsed.ToString(CultureInfo.InvariantCulture)
                : fallback;
        }
    }
}

using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using DatabaseBackupRestoreTool.Common.Helpers;
using DatabaseBackupRestoreTool.Common.Models;
using Microsoft.Data.SqlClient;

namespace DatabaseBackupRestoreTool.Data.Schema
{
    /// <summary>Reads the full structure of a table from the SQL Server catalog views (read-only).</summary>
    public interface ITableDefinitionReader
    {
        /// <summary>The table's definition, or null when it does not exist or is not visible to the login.</summary>
        Task<TableDefinition> ReadAsync(string connectionString, string schema, string table, CancellationToken cancellationToken);
    }

    /// <summary>
    /// Catalog queries only (sys.tables, columns, identity_columns, computed_columns, default_constraints, indexes,
    /// index_columns, key_constraints, check_constraints, foreign_keys, foreign_key_columns). The table name is a parameter;
    /// nothing is concatenated into SQL text. Needs VIEW DEFINITION on the table.
    /// </summary>
    public sealed class SqlTableDefinitionReader : ITableDefinitionReader
    {
        private const string DefinitionSql = @"
DECLARE @id int = OBJECT_ID(QUOTENAME(@Schema) + N'.' + QUOTENAME(@Table), N'U');

SELECT t.object_id, s.name, t.name,
       ISNULL(OBJECTPROPERTY(t.object_id, 'TableTemporalType'), 0),
       ISNULL(OBJECTPROPERTY(t.object_id, 'TableIsMemoryOptimized'), 0),
       CONVERT(nvarchar(128), DATABASEPROPERTYEX(DB_NAME(), 'Collation')),
       (SELECT SUM(p.rows) FROM sys.partitions AS p WHERE p.object_id = t.object_id AND p.index_id IN (0, 1)),
       DB_NAME()
FROM sys.tables AS t
INNER JOIN sys.schemas AS s ON s.schema_id = t.schema_id
WHERE t.object_id = @id;

SELECT c.column_id, c.name,
       CASE WHEN ut.is_user_defined = 0 OR ut.is_assembly_type = 1 THEN ut.name ELSE TYPE_NAME(c.system_type_id) END,
       CASE WHEN ut.is_user_defined = 1 AND ut.is_assembly_type = 0 THEN SCHEMA_NAME(ut.schema_id) + N'.' + ut.name END,
       c.max_length, c.precision, c.scale, c.is_nullable, c.is_identity,
       CONVERT(nvarchar(40), idc.seed_value), CONVERT(nvarchar(40), idc.increment_value),
       c.is_computed, cc.definition, ISNULL(cc.is_persisted, 0), c.collation_name,
       dc.name, dc.definition, ISNULL(dc.is_system_named, 0), c.is_rowguidcol, c.is_sparse,
       ISNULL(COLUMNPROPERTY(c.object_id, c.name, 'GeneratedAlwaysType'), 0),
       CASE WHEN xsc.xml_collection_id IS NOT NULL THEN SCHEMA_NAME(xsc.schema_id) + N'.' + xsc.name END
FROM sys.columns AS c
INNER JOIN sys.types AS ut ON ut.user_type_id = c.user_type_id
LEFT JOIN sys.identity_columns AS idc ON idc.object_id = c.object_id AND idc.column_id = c.column_id
LEFT JOIN sys.computed_columns AS cc ON cc.object_id = c.object_id AND cc.column_id = c.column_id
LEFT JOIN sys.default_constraints AS dc ON dc.object_id = c.default_object_id
LEFT JOIN sys.xml_schema_collections AS xsc ON xsc.xml_collection_id = c.xml_collection_id AND c.xml_collection_id <> 0
WHERE c.object_id = @id
ORDER BY c.column_id;

SELECT i.index_id, i.name, i.is_primary_key, i.is_unique_constraint, i.is_unique, i.type, i.filter_definition,
       i.ignore_dup_key, i.is_disabled, ISNULL(kc.is_system_named, 0)
FROM sys.indexes AS i
LEFT JOIN sys.key_constraints AS kc ON kc.parent_object_id = i.object_id AND kc.unique_index_id = i.index_id
WHERE i.object_id = @id AND i.type > 0 AND i.is_hypothetical = 0
ORDER BY CASE WHEN i.is_primary_key = 1 THEN 0 WHEN i.is_unique_constraint = 1 THEN 1 ELSE 2 END, i.index_id;

SELECT ic.index_id, c.name, ic.is_descending_key, ic.is_included_column
FROM sys.index_columns AS ic
INNER JOIN sys.columns AS c ON c.object_id = ic.object_id AND c.column_id = ic.column_id
WHERE ic.object_id = @id
ORDER BY ic.index_id, ic.is_included_column, ic.key_ordinal, ic.index_column_id;

SELECT ck.name, ck.is_system_named, ck.definition, ck.is_disabled
FROM sys.check_constraints AS ck
WHERE ck.parent_object_id = @id
ORDER BY ck.name;

SELECT fk.object_id, fk.name, SCHEMA_NAME(rt.schema_id), rt.name, fk.delete_referential_action_desc, fk.update_referential_action_desc,
       fk.is_disabled, fk.is_not_for_replication
FROM sys.foreign_keys AS fk
INNER JOIN sys.tables AS rt ON rt.object_id = fk.referenced_object_id
WHERE fk.parent_object_id = @id
ORDER BY fk.name;

SELECT fkc.constraint_object_id, pc.name, rc.name
FROM sys.foreign_key_columns AS fkc
INNER JOIN sys.foreign_keys AS fk ON fk.object_id = fkc.constraint_object_id
INNER JOIN sys.columns AS pc ON pc.object_id = fkc.parent_object_id AND pc.column_id = fkc.parent_column_id
INNER JOIN sys.columns AS rc ON rc.object_id = fkc.referenced_object_id AND rc.column_id = fkc.referenced_column_id
WHERE fk.parent_object_id = @id
ORDER BY fkc.constraint_object_id, fkc.constraint_column_id;";

        public async Task<TableDefinition> ReadAsync(string connectionString, string schema, string table, CancellationToken cancellationToken)
        {
            Guard.NotNullOrWhiteSpace(schema, nameof(schema));
            Guard.NotNullOrWhiteSpace(table, nameof(table));
            using (var connection = new SqlConnection(connectionString))
            {
                await connection.OpenAsync(cancellationToken).ConfigureAwait(false);
                using (var command = new SqlCommand(DefinitionSql, connection) { CommandTimeout = 60 })
                {
                    command.Parameters.Add("@Schema", SqlDbType.NVarChar, 128).Value = schema;
                    command.Parameters.Add("@Table", SqlDbType.NVarChar, 128).Value = table;
                    using (SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false))
                    {
                        if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                        {
                            return null;
                        }

                        var definition = new TableDefinition
                        {
                            ObjectId = reader.GetInt32(0),
                            Schema = reader.GetString(1),
                            Name = reader.GetString(2),
                            TemporalType = Int(reader, 3),
                            IsMemoryOptimized = Int(reader, 4) == 1,
                            DatabaseCollation = Text(reader, 5),
                            RowCount = reader.IsDBNull(6) ? (long?)null : Convert.ToInt64(reader.GetValue(6), CultureInfo.InvariantCulture),
                            DatabaseName = Text(reader, 7)
                        };

                        await reader.NextResultAsync(cancellationToken).ConfigureAwait(false);
                        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                        {
                            definition.Columns.Add(ReadColumn(reader));
                        }

                        await reader.NextResultAsync(cancellationToken).ConfigureAwait(false);
                        var indexes = new Dictionary<int, TableIndexDefinition>();
                        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                        {
                            int indexId = reader.GetInt32(0);
                            byte type = reader.GetByte(5);
                            string name = Text(reader, 1);
                            if (type != 1 && type != 2)
                            {
                                // XML (3), spatial (4), columnstore (5, 6) and hash (7) indexes are not scripted.
                                definition.SkippedIndexes.Add(name);
                                continue;
                            }

                            var index = new TableIndexDefinition
                            {
                                Name = name,
                                IsPrimaryKey = reader.GetBoolean(2),
                                IsUniqueConstraint = reader.GetBoolean(3),
                                IsUnique = reader.GetBoolean(4),
                                IsClustered = type == 1,
                                FilterDefinition = Text(reader, 6),
                                IgnoreDuplicateKey = reader.GetBoolean(7),
                                IsDisabled = reader.GetBoolean(8),
                                IsSystemNamed = Convert.ToBoolean(reader.GetValue(9), CultureInfo.InvariantCulture)
                            };
                            indexes[indexId] = index;
                            definition.Indexes.Add(index);
                        }

                        await reader.NextResultAsync(cancellationToken).ConfigureAwait(false);
                        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                        {
                            TableIndexDefinition index;
                            if (!indexes.TryGetValue(reader.GetInt32(0), out index))
                            {
                                continue;
                            }

                            if (reader.GetBoolean(3))
                            {
                                index.IncludedColumns.Add(reader.GetString(1));
                            }
                            else
                            {
                                index.KeyColumns.Add(new TableIndexColumn { Name = reader.GetString(1), Descending = reader.GetBoolean(2) });
                            }
                        }

                        await reader.NextResultAsync(cancellationToken).ConfigureAwait(false);
                        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                        {
                            definition.CheckConstraints.Add(new TableCheckDefinition
                            {
                                Name = reader.GetString(0),
                                IsSystemNamed = reader.GetBoolean(1),
                                Definition = Text(reader, 2),
                                IsDisabled = reader.GetBoolean(3)
                            });
                        }

                        await reader.NextResultAsync(cancellationToken).ConfigureAwait(false);
                        var foreignKeys = new Dictionary<int, TableForeignKeyDefinition>();
                        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                        {
                            var foreignKey = new TableForeignKeyDefinition
                            {
                                Name = reader.GetString(1),
                                ReferencedSchema = reader.GetString(2),
                                ReferencedTable = reader.GetString(3),
                                DeleteAction = Text(reader, 4),
                                UpdateAction = Text(reader, 5),
                                IsDisabled = reader.GetBoolean(6),
                                NotForReplication = reader.GetBoolean(7)
                            };
                            foreignKeys[reader.GetInt32(0)] = foreignKey;
                            definition.ForeignKeys.Add(foreignKey);
                        }

                        await reader.NextResultAsync(cancellationToken).ConfigureAwait(false);
                        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                        {
                            TableForeignKeyDefinition foreignKey;
                            if (foreignKeys.TryGetValue(reader.GetInt32(0), out foreignKey))
                            {
                                foreignKey.Columns.Add(reader.GetString(1));
                                foreignKey.ReferencedColumns.Add(reader.GetString(2));
                            }
                        }

                        definition.Indexes = definition.Indexes.Where(i => i.KeyColumns.Count > 0).ToList();
                        return definition;
                    }
                }
            }
        }

        private static TableDefinitionColumn ReadColumn(SqlDataReader reader)
        {
            string type = reader.GetString(2).ToLowerInvariant();
            int maxLength = Convert.ToInt32(reader.GetValue(4), CultureInfo.InvariantCulture);
            if (type == "sysname")
            {
                type = "nvarchar";
            }

            if (maxLength > 0 && (type == "nchar" || type == "nvarchar"))
            {
                maxLength /= 2;
            }

            bool systemNamedDefault = Convert.ToBoolean(reader.GetValue(17), CultureInfo.InvariantCulture);
            return new TableDefinitionColumn
            {
                Ordinal = reader.GetInt32(0),
                Name = reader.GetString(1),
                TypeName = type,
                AliasTypeName = Text(reader, 3),
                MaxLength = maxLength,
                Precision = Convert.ToInt32(reader.GetValue(5), CultureInfo.InvariantCulture),
                Scale = Convert.ToInt32(reader.GetValue(6), CultureInfo.InvariantCulture),
                IsNullable = reader.GetBoolean(7),
                IsIdentity = reader.GetBoolean(8),
                IdentitySeed = Text(reader, 9),
                IdentityIncrement = Text(reader, 10),
                IsComputed = reader.GetBoolean(11),
                ComputedDefinition = Text(reader, 12),
                IsPersisted = Convert.ToBoolean(reader.GetValue(13), CultureInfo.InvariantCulture),
                CollationName = Text(reader, 14),
                DefaultName = systemNamedDefault ? null : Text(reader, 15),
                DefaultDefinition = Text(reader, 16),
                IsRowGuidCol = reader.GetBoolean(18),
                IsSparse = reader.GetBoolean(19),
                GeneratedAlwaysType = Int(reader, 20),
                XmlSchemaCollection = Text(reader, 21)
            };
        }

        private static string Text(SqlDataReader reader, int ordinal)
        {
            return reader.IsDBNull(ordinal) ? null : Convert.ToString(reader.GetValue(ordinal), CultureInfo.InvariantCulture);
        }

        private static int Int(SqlDataReader reader, int ordinal)
        {
            return reader.IsDBNull(ordinal) ? 0 : Convert.ToInt32(reader.GetValue(ordinal), CultureInfo.InvariantCulture);
        }
    }
}

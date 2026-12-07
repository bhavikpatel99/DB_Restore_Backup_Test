using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using DatabaseBackupRestoreTool.Common.Models;
using DatabaseBackupRestoreTool.Data.SqlServer;
using Microsoft.Data.SqlClient;

namespace DatabaseBackupRestoreTool.Data.Explorer
{
    public interface ISqlDatabaseBrowser
    {
        /// <summary>The user objects and schemas of the database named in the connection string.</summary>
        Task<DatabaseContents> ReadContentsAsync(string connectionString, CancellationToken cancellationToken);

        /// <summary>Definition, parameters, columns, dependencies and properties of one object; null when it no longer exists.</summary>
        Task<ExplorerObjectDetails> ReadObjectAsync(string connectionString, ExplorerObjectKind kind, int objectId, CancellationToken cancellationToken);
    }

    /// <summary>
    /// Catalog views only (sys.objects, schemas, sql_modules, parameters, columns, triggers, trigger_events,
    /// sql_expression_dependencies, foreign_keys, partitions, allocation_units, ...). Never reads table data. Every value
    /// is a parameter; nothing is concatenated into the SQL text. Objects the login cannot see are simply not listed.
    /// </summary>
    public sealed class SqlDatabaseBrowser : ISqlDatabaseBrowser
    {
        private const int QueryTimeoutSeconds = 60;

        private static readonly string ObjectTypes = "'U','V','P','PC','X','RF','FN','IF','TF','FS','FT','AF','TR','TA'";

        internal static readonly string ContentsQuery = @"
SET NOCOUNT ON;
SELECT TOP (@max) o.object_id, s.name AS SchemaName, o.name, RTRIM(o.type) AS TypeCode, o.type_desc, o.create_date, o.modify_date,
       o.parent_object_id, ps.name AS ParentSchema, p.name AS ParentName, tr.is_disabled,
       CASE WHEN o.type = 'U' THEN (SELECT SUM(pt.rows) FROM sys.partitions AS pt WHERE pt.object_id = o.object_id AND pt.index_id IN (0, 1)) END AS RowsCount
FROM sys.objects AS o
JOIN sys.schemas AS s ON s.schema_id = o.schema_id
LEFT JOIN sys.objects AS p ON p.object_id = o.parent_object_id AND o.parent_object_id <> 0
LEFT JOIN sys.schemas AS ps ON ps.schema_id = p.schema_id
LEFT JOIN sys.triggers AS tr ON tr.object_id = o.object_id
WHERE o.type IN (" + ObjectTypes + @") AND o.is_ms_shipped = 0
ORDER BY s.name, o.name;

SELECT t.object_id, t.name, t.create_date, t.modify_date, t.is_disabled, t.type_desc
FROM sys.triggers AS t
WHERE t.parent_class = 0 AND t.is_ms_shipped = 0
ORDER BY t.name;

SELECT s.name, USER_NAME(s.principal_id) AS OwnerName,
       (SELECT COUNT(*) FROM sys.objects AS o WHERE o.schema_id = s.schema_id AND o.is_ms_shipped = 0 AND o.type IN (" + ObjectTypes + @")) AS ObjectCount
FROM sys.schemas AS s
WHERE s.schema_id < 16384
ORDER BY s.name;";

        internal static readonly string ObjectQuery = @"
SET NOCOUNT ON;
SELECT o.object_id, s.name AS SchemaName, o.name, RTRIM(o.type) AS TypeCode, o.type_desc, o.create_date, o.modify_date,
       o.parent_object_id, ps.name AS ParentSchema, p.name AS ParentName, tr.is_disabled, tr.is_instead_of_trigger,
       m.definition, ISNULL(CAST(OBJECTPROPERTY(o.object_id, 'IsEncrypted') AS int), 0) AS IsEncrypted, m.uses_ansi_nulls, m.uses_quoted_identifier,
       m.is_schema_bound, CASE WHEN m.execute_as_principal_id IS NULL THEN NULL WHEN m.execute_as_principal_id = -2 THEN N'OWNER' ELSE USER_NAME(m.execute_as_principal_id) END AS ExecuteAs,
       USER_NAME(OBJECTPROPERTY(o.object_id, 'OwnerId')) AS OwnerName,
       CAST((SELECT TOP (1) ep.value FROM sys.extended_properties AS ep WHERE ep.class = 1 AND ep.major_id = o.object_id AND ep.minor_id = 0 AND ep.name = N'MS_Description') AS nvarchar(4000)) AS Description
FROM sys.objects AS o
JOIN sys.schemas AS s ON s.schema_id = o.schema_id
LEFT JOIN sys.objects AS p ON p.object_id = o.parent_object_id AND o.parent_object_id <> 0
LEFT JOIN sys.schemas AS ps ON ps.schema_id = p.schema_id
LEFT JOIN sys.triggers AS tr ON tr.object_id = o.object_id
LEFT JOIN sys.sql_modules AS m ON m.object_id = o.object_id
WHERE o.object_id = @id AND o.is_ms_shipped = 0;

SELECT pr.name, TYPE_NAME(pr.user_type_id) AS TypeName, SCHEMA_NAME(ty.schema_id) AS TypeSchema, ty.is_user_defined, ty.is_table_type,
       pr.max_length, pr.precision, pr.scale, pr.is_output, pr.has_default_value, pr.is_readonly, pr.parameter_id
FROM sys.parameters AS pr
JOIN sys.types AS ty ON ty.user_type_id = pr.user_type_id
WHERE pr.object_id = @id
ORDER BY pr.parameter_id;

SELECT c.name, TYPE_NAME(c.user_type_id) AS TypeName, SCHEMA_NAME(ty.schema_id) AS TypeSchema, ty.is_user_defined, ty.is_table_type,
       c.max_length, c.precision, c.scale, c.is_nullable
FROM sys.columns AS c
JOIN sys.types AS ty ON ty.user_type_id = c.user_type_id
WHERE c.object_id = @id AND EXISTS (SELECT 1 FROM sys.objects AS o WHERE o.object_id = @id AND o.type IN ('V', 'IF', 'TF', 'FT'))
ORDER BY c.column_id;

SELECT te.type_desc FROM sys.trigger_events AS te WHERE te.object_id = @id ORDER BY te.type_desc;

SELECT d.referenced_database_name, d.referenced_schema_name, d.referenced_entity_name, d.referenced_id, ro.type_desc,
       SCHEMA_NAME(ro.schema_id) AS ResolvedSchema, d.is_schema_bound_reference
FROM sys.sql_expression_dependencies AS d
LEFT JOIN sys.objects AS ro ON ro.object_id = d.referenced_id
WHERE d.referencing_id = @id AND d.referencing_class = 1 AND d.referenced_class = 1
  AND (d.referenced_id IS NULL OR d.referenced_id <> @id)
  AND NOT (d.referenced_id IS NULL AND d.referenced_schema_name IS NULL AND d.referenced_entity_name IN (N'inserted', N'deleted')
           AND EXISTS (SELECT 1 FROM sys.triggers AS t WHERE t.object_id = @id))
  AND (d.referenced_minor_id = 0 OR NOT EXISTS (SELECT 1 FROM sys.sql_expression_dependencies AS d2
       WHERE d2.referencing_id = d.referencing_id AND d2.referenced_id = d.referenced_id AND d2.referenced_minor_id = 0));

SELECT DISTINCT SCHEMA_NAME(o.schema_id) AS SchemaName, o.name, o.type_desc, d.is_schema_bound_reference
FROM sys.sql_expression_dependencies AS d
JOIN sys.objects AS o ON o.object_id = d.referencing_id
WHERE d.referenced_id = @id AND d.referencing_class = 1 AND d.referencing_id <> @id
  AND NOT (o.parent_object_id = @id AND o.type IN ('C', 'D', 'TR', 'TA'));

SELECT fk.name, SCHEMA_NAME(t.schema_id) AS SchemaName, t.name AS TableName, fk.delete_referential_action_desc, fk.update_referential_action_desc,
       fk.is_disabled, fk.is_not_trusted, pc.name AS ColumnName, rc.name AS ReferencedColumn, fk.object_id AS ForeignKeyId
FROM sys.foreign_keys AS fk
JOIN sys.tables AS t ON t.object_id = fk.parent_object_id
JOIN sys.foreign_key_columns AS fkc ON fkc.constraint_object_id = fk.object_id
JOIN sys.columns AS pc ON pc.object_id = fkc.parent_object_id AND pc.column_id = fkc.parent_column_id
JOIN sys.columns AS rc ON rc.object_id = fkc.referenced_object_id AND rc.column_id = fkc.referenced_column_id
WHERE fk.referenced_object_id = @id
ORDER BY fk.name, fkc.constraint_column_id;

SELECT fk.name, SCHEMA_NAME(t.schema_id) AS SchemaName, t.name AS TableName
FROM sys.foreign_keys AS fk
JOIN sys.tables AS t ON t.object_id = fk.referenced_object_id
WHERE fk.parent_object_id = @id AND fk.referenced_object_id <> @id;

SELECT tr.object_id, tr.name, tr.is_disabled, tr.create_date, tr.modify_date, tr.is_instead_of_trigger
FROM sys.triggers AS tr
WHERE tr.parent_id = @id AND tr.parent_class = 1
ORDER BY tr.name;";

        internal static readonly string TablePropertiesQuery = @"
SET NOCOUNT ON;
SELECT t.lock_escalation_desc, t.temporal_type_desc, SCHEMA_NAME(h.schema_id) AS HistorySchema, h.name AS HistoryTable,
       t.is_memory_optimized, t.durability_desc, t.is_replicated, t.uses_ansi_nulls, t.is_tracked_by_cdc,
       ds.name AS DataSpace, ds.type_desc AS DataSpaceType, lds.name AS LobDataSpace,
       (SELECT COUNT(*) FROM sys.partitions AS p WHERE p.object_id = t.object_id AND p.index_id IN (0, 1)) AS PartitionCount,
       (SELECT TOP (1) p.data_compression_desc FROM sys.partitions AS p WHERE p.object_id = t.object_id AND p.index_id IN (0, 1) ORDER BY p.partition_number) AS Compression,
       (SELECT SUM(p.rows) FROM sys.partitions AS p WHERE p.object_id = t.object_id AND p.index_id IN (0, 1)) AS RowsCount,
       (SELECT SUM(a.total_pages) FROM sys.partitions AS p JOIN sys.allocation_units AS a ON a.container_id = CASE WHEN a.type = 2 THEN p.partition_id ELSE p.hobt_id END WHERE p.object_id = t.object_id) AS ReservedPages,
       (SELECT SUM(a.used_pages) FROM sys.partitions AS p JOIN sys.allocation_units AS a ON a.container_id = CASE WHEN a.type = 2 THEN p.partition_id ELSE p.hobt_id END WHERE p.object_id = t.object_id) AS UsedPages,
       (SELECT SUM(a.used_pages) FROM sys.partitions AS p JOIN sys.allocation_units AS a ON a.container_id = CASE WHEN a.type = 2 THEN p.partition_id ELSE p.hobt_id END WHERE p.object_id = t.object_id AND p.index_id IN (0, 1)) AS DataPages,
       (SELECT COUNT(*) FROM sys.indexes AS i WHERE i.object_id = t.object_id AND i.index_id > 0 AND i.is_hypothetical = 0) AS IndexCount,
       (SELECT COUNT(*) FROM sys.triggers AS tr WHERE tr.parent_id = t.object_id) AS TriggerCount,
       ic.name AS IdentityColumn, CAST(ic.seed_value AS nvarchar(40)) AS IdentitySeed, CAST(ic.increment_value AS nvarchar(40)) AS IdentityIncrement,
       CAST(IDENT_CURRENT(QUOTENAME(SCHEMA_NAME(t.schema_id)) + N'.' + QUOTENAME(t.name)) AS nvarchar(40)) AS IdentityCurrent,
       CASE WHEN EXISTS (SELECT 1 FROM sys.change_tracking_tables AS ct WHERE ct.object_id = t.object_id) THEN 1 ELSE 0 END AS ChangeTracking
FROM sys.tables AS t
LEFT JOIN sys.tables AS h ON h.object_id = t.history_table_id
LEFT JOIN sys.indexes AS ix ON ix.object_id = t.object_id AND ix.index_id IN (0, 1)
LEFT JOIN sys.data_spaces AS ds ON ds.data_space_id = ix.data_space_id
LEFT JOIN sys.data_spaces AS lds ON lds.data_space_id = t.lob_data_space_id
LEFT JOIN sys.identity_columns AS ic ON ic.object_id = t.object_id
WHERE t.object_id = @id;";

        internal static readonly string ViewPropertiesQuery = @"
SET NOCOUNT ON;
SELECT v.with_check_option, CASE WHEN EXISTS (SELECT 1 FROM sys.indexes AS i WHERE i.object_id = v.object_id AND i.index_id = 1) THEN 1 ELSE 0 END AS IsIndexed,
       (SELECT COUNT(*) FROM sys.triggers AS tr WHERE tr.parent_id = v.object_id) AS TriggerCount
FROM sys.views AS v WHERE v.object_id = @id;";

        internal static readonly string DatabaseTriggerQuery = @"
SET NOCOUNT ON;
SELECT t.object_id, t.name, t.create_date, t.modify_date, t.is_disabled, t.type_desc, m.definition,
       CAST(CASE WHEN m.object_id IS NOT NULL AND m.definition IS NULL THEN 1 ELSE 0 END AS int) AS Hidden
FROM sys.triggers AS t
LEFT JOIN sys.sql_modules AS m ON m.object_id = t.object_id
WHERE t.object_id = @id AND t.parent_class = 0;

SELECT te.type_desc FROM sys.trigger_events AS te WHERE te.object_id = @id ORDER BY te.type_desc;";

        public async Task<DatabaseContents> ReadContentsAsync(string connectionString, CancellationToken cancellationToken)
        {
            var objects = new List<ExplorerObject>();
            var schemas = new List<ExplorerSchema>();
            string database;
            using (SqlConnection connection = await OpenAsync(connectionString, cancellationToken).ConfigureAwait(false))
            using (SqlCommand command = Command(connection, ContentsQuery))
            {
                database = connection.Database;
                command.Parameters.Add("@max", SqlDbType.Int).Value = DatabaseContents.MaxObjects + 1;
                using (SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false))
                {
                    while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                    {
                        objects.Add(ReadObject(reader));
                    }

                    await reader.NextResultAsync(cancellationToken).ConfigureAwait(false);
                    while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                    {
                        objects.Add(new ExplorerObject
                        {
                            ObjectId = reader.GetInt32(0),
                            Name = reader.GetString(1),
                            Kind = ExplorerObjectKind.DatabaseTrigger,
                            TypeCode = "TR",
                            TypeDescription = "DATABASE_DDL_TRIGGER",
                            CreatedUtc = reader.GetDateTime(2),
                            ModifiedUtc = reader.GetDateTime(3),
                            IsDisabled = reader.GetBoolean(4)
                        });
                    }

                    await reader.NextResultAsync(cancellationToken).ConfigureAwait(false);
                    while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                    {
                        schemas.Add(new ExplorerSchema
                        {
                            Name = reader.GetString(0),
                            Owner = reader.GetNullableString("OwnerName"),
                            ObjectCount = reader.GetInt32(2)
                        });
                    }
                }
            }

            bool truncated = objects.Count(o => o.Kind != ExplorerObjectKind.DatabaseTrigger) > DatabaseContents.MaxObjects;
            if (truncated)
            {
                ExplorerObject last = objects.Last(o => o.Kind != ExplorerObjectKind.DatabaseTrigger);
                objects.Remove(last);
            }

            return new DatabaseContents
            {
                DatabaseName = database,
                Objects = objects,
                Schemas = schemas,
                Truncated = truncated,
                ReadUtc = DateTime.UtcNow
            };
        }

        public async Task<ExplorerObjectDetails> ReadObjectAsync(string connectionString, ExplorerObjectKind kind, int objectId, CancellationToken cancellationToken)
        {
            using (SqlConnection connection = await OpenAsync(connectionString, cancellationToken).ConfigureAwait(false))
            {
                return kind == ExplorerObjectKind.DatabaseTrigger
                    ? await ReadDatabaseTriggerAsync(connection, objectId, cancellationToken).ConfigureAwait(false)
                    : await ReadSchemaObjectAsync(connection, objectId, cancellationToken).ConfigureAwait(false);
            }
        }

        private static async Task<ExplorerObjectDetails> ReadSchemaObjectAsync(SqlConnection connection, int objectId, CancellationToken cancellationToken)
        {
            var details = new ExplorerObjectDetails();
            bool encrypted = false;
            string owner = null, description = null, executeAs = null;
            bool? ansiNulls = null, quotedIdentifier = null, schemaBound = null, insteadOf = null;
            var events = new List<string>();
            using (SqlCommand command = Command(connection, ObjectQuery))
            {
                command.Parameters.Add("@id", SqlDbType.Int).Value = objectId;
                using (SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false))
                {
                    if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                    {
                        return null;
                    }

                    details.Object = ReadObject(reader);
                    details.Definition = reader.GetNullableString("definition");
                    encrypted = reader.GetInt32(reader.GetOrdinal("IsEncrypted")) == 1;
                    ansiNulls = NullableBool(reader, "uses_ansi_nulls");
                    quotedIdentifier = NullableBool(reader, "uses_quoted_identifier");
                    schemaBound = NullableBool(reader, "is_schema_bound");
                    insteadOf = NullableBool(reader, "is_instead_of_trigger");
                    executeAs = reader.GetNullableString("ExecuteAs");
                    owner = reader.GetNullableString("OwnerName");
                    description = reader.GetNullableString("Description");

                    await reader.NextResultAsync(cancellationToken).ConfigureAwait(false);
                    while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                    {
                        string name = reader.GetString(0);
                        string type = TypeText(reader);
                        bool readOnly = reader.GetBoolean(reader.GetOrdinal("is_readonly"));
                        if (reader.GetInt32(reader.GetOrdinal("parameter_id")) == 0)
                        {
                            details.Properties.Add(new ExplorerProperty("Definition", "Returns", type));
                            continue;
                        }

                        details.Parameters.Add(new ExplorerParameter
                        {
                            Name = name,
                            TypeText = type + (readOnly ? " READONLY" : string.Empty),
                            IsOutput = reader.GetBoolean(reader.GetOrdinal("is_output")),
                            IsReadOnly = readOnly,
                            HasDefault = reader.GetBoolean(reader.GetOrdinal("has_default_value"))
                        });
                    }

                    await reader.NextResultAsync(cancellationToken).ConfigureAwait(false);
                    while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                    {
                        details.Columns.Add(new ExplorerColumn
                        {
                            Name = reader.GetString(0),
                            TypeText = TypeText(reader),
                            IsNullable = reader.GetBoolean(reader.GetOrdinal("is_nullable"))
                        });
                    }

                    await reader.NextResultAsync(cancellationToken).ConfigureAwait(false);
                    while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                    {
                        events.Add(reader.GetString(0));
                    }

                    await reader.NextResultAsync(cancellationToken).ConfigureAwait(false);
                    while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                    {
                        bool resolved = !reader.IsDBNull(3) && !reader.IsDBNull(4);
                        details.Dependencies.Add(new ExplorerDependency
                        {
                            Direction = ExplorerDependencyDirection.References,
                            DatabaseName = reader.GetNullableString("referenced_database_name"),
                            Schema = resolved ? reader.GetNullableString("ResolvedSchema") : reader.GetNullableString("referenced_schema_name"),
                            Name = reader.GetNullableString("referenced_entity_name"),
                            ObjectType = reader.GetNullableString("type_desc"),
                            IsResolved = resolved,
                            Via = reader.GetBoolean(6) ? "Code (schema-bound)" : "Code"
                        });
                    }

                    await reader.NextResultAsync(cancellationToken).ConfigureAwait(false);
                    while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                    {
                        details.Dependencies.Add(new ExplorerDependency
                        {
                            Direction = ExplorerDependencyDirection.ReferencedBy,
                            Schema = reader.GetNullableString("SchemaName"),
                            Name = reader.GetString(1),
                            ObjectType = reader.GetNullableString("type_desc"),
                            IsResolved = true,
                            Via = reader.GetBoolean(3) ? "Code (schema-bound)" : "Code"
                        });
                    }

                    await reader.NextResultAsync(cancellationToken).ConfigureAwait(false);
                    ExplorerIncomingForeignKey current = null;
                    int currentId = 0;
                    while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                    {
                        int id = reader.GetInt32(reader.GetOrdinal("ForeignKeyId"));
                        if (current == null || id != currentId)
                        {
                            currentId = id;
                            current = new ExplorerIncomingForeignKey
                            {
                                Name = reader.GetString(0),
                                ReferencingSchema = reader.GetString(1),
                                ReferencingTable = reader.GetString(2),
                                DeleteAction = reader.GetNullableString("delete_referential_action_desc"),
                                UpdateAction = reader.GetNullableString("update_referential_action_desc"),
                                IsDisabled = reader.GetBoolean(5),
                                IsNotTrusted = reader.GetBoolean(6)
                            };
                            details.IncomingForeignKeys.Add(current);
                        }

                        current.Columns.Add(reader.GetString(7));
                        current.ReferencedColumns.Add(reader.GetString(8));
                    }

                    foreach (ExplorerIncomingForeignKey fk in details.IncomingForeignKeys)
                    {
                        details.Dependencies.Add(new ExplorerDependency
                        {
                            Direction = ExplorerDependencyDirection.ReferencedBy,
                            Schema = fk.ReferencingSchema,
                            Name = fk.ReferencingTable,
                            ObjectType = "USER_TABLE",
                            IsResolved = true,
                            Via = "Foreign key " + fk.Name
                        });
                    }

                    await reader.NextResultAsync(cancellationToken).ConfigureAwait(false);
                    while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                    {
                        details.Dependencies.Add(new ExplorerDependency
                        {
                            Direction = ExplorerDependencyDirection.References,
                            Schema = reader.GetString(1),
                            Name = reader.GetString(2),
                            ObjectType = "USER_TABLE",
                            IsResolved = true,
                            Via = "Foreign key " + reader.GetString(0)
                        });
                    }

                    await reader.NextResultAsync(cancellationToken).ConfigureAwait(false);
                    while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                    {
                        var trigger = new ExplorerObject
                        {
                            ObjectId = reader.GetInt32(0),
                            Schema = details.Object.Schema,
                            Name = reader.GetString(1),
                            Kind = ExplorerObjectKind.Trigger,
                            TypeCode = "TR",
                            IsDisabled = reader.GetBoolean(2),
                            CreatedUtc = reader.GetDateTime(3),
                            ModifiedUtc = reader.GetDateTime(4),
                            ParentSchema = details.Object.Schema,
                            ParentName = details.Object.Name,
                            ParentObjectId = objectId,
                            TypeDescription = reader.GetBoolean(5) ? "INSTEAD OF trigger" : "AFTER trigger"
                        };
                        details.Triggers.Add(trigger);
                        details.Dependencies.Add(new ExplorerDependency
                        {
                            Direction = ExplorerDependencyDirection.ReferencedBy,
                            Schema = trigger.Schema,
                            Name = trigger.Name,
                            ObjectType = "SQL_TRIGGER",
                            IsResolved = true,
                            Via = "Trigger on this " + (details.Object.Kind == ExplorerObjectKind.View ? "view" : "table")
                        });
                    }
                }
            }

            ExplorerObject obj = details.Object;
            if (details.Definition == null && obj.Kind != ExplorerObjectKind.Table)
            {
                details.DefinitionNote = encrypted
                    ? "The definition is encrypted (WITH ENCRYPTION) and cannot be shown."
                    : "The definition is not visible: the login needs VIEW DEFINITION on this object.";
            }

            AddCommonProperties(details, owner, description);
            if (obj.Kind == ExplorerObjectKind.Table)
            {
                await AddTablePropertiesAsync(connection, details, cancellationToken).ConfigureAwait(false);
            }
            else
            {
                if (obj.Kind == ExplorerObjectKind.View)
                {
                    await AddViewPropertiesAsync(connection, details, cancellationToken).ConfigureAwait(false);
                }

                if (obj.Kind == ExplorerObjectKind.Trigger)
                {
                    details.Properties.Add(new ExplorerProperty("Trigger", "Table or view", obj.ParentFullName));
                    details.Properties.Add(new ExplorerProperty("Trigger", "Type", insteadOf == true ? "INSTEAD OF" : "AFTER"));
                    details.Properties.Add(new ExplorerProperty("Trigger", "Events", events.Count == 0 ? "-" : string.Join(", ", events)));
                    details.Properties.Add(new ExplorerProperty("Trigger", "Status", obj.IsDisabled ? "Disabled" : "Enabled"));
                }

                details.Properties.Add(new ExplorerProperty("Definition", "Encrypted", encrypted ? "Yes" : "No"));
                if (schemaBound.HasValue)
                {
                    details.Properties.Add(new ExplorerProperty("Definition", "Schema-bound", schemaBound.Value ? "Yes" : "No"));
                }

                if (ansiNulls.HasValue)
                {
                    details.Properties.Add(new ExplorerProperty("Definition", "ANSI_NULLS", ansiNulls.Value ? "ON" : "OFF"));
                }

                if (quotedIdentifier.HasValue)
                {
                    details.Properties.Add(new ExplorerProperty("Definition", "QUOTED_IDENTIFIER", quotedIdentifier.Value ? "ON" : "OFF"));
                }

                if (!string.IsNullOrEmpty(executeAs))
                {
                    details.Properties.Add(new ExplorerProperty("Definition", "EXECUTE AS", executeAs));
                }

                if (details.Parameters.Count > 0)
                {
                    details.Properties.Add(new ExplorerProperty("Definition", "Parameters", details.Parameters.Count.ToString(CultureInfo.InvariantCulture)));
                }
            }

            return details;
        }

        private static async Task<ExplorerObjectDetails> ReadDatabaseTriggerAsync(SqlConnection connection, int objectId, CancellationToken cancellationToken)
        {
            var details = new ExplorerObjectDetails();
            using (SqlCommand command = Command(connection, DatabaseTriggerQuery))
            {
                command.Parameters.Add("@id", SqlDbType.Int).Value = objectId;
                using (SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false))
                {
                    if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                    {
                        return null;
                    }

                    details.Object = new ExplorerObject
                    {
                        ObjectId = reader.GetInt32(0),
                        Name = reader.GetString(1),
                        Kind = ExplorerObjectKind.DatabaseTrigger,
                        TypeCode = "TR",
                        TypeDescription = "DATABASE_DDL_TRIGGER",
                        CreatedUtc = reader.GetDateTime(2),
                        ModifiedUtc = reader.GetDateTime(3),
                        IsDisabled = reader.GetBoolean(4)
                    };
                    details.Definition = reader.GetNullableString("definition");
                    if (details.Definition == null)
                    {
                        details.DefinitionNote = "The definition is not visible (encrypted, or the login needs VIEW DEFINITION on the database).";
                    }

                    var events = new List<string>();
                    await reader.NextResultAsync(cancellationToken).ConfigureAwait(false);
                    while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                    {
                        events.Add(reader.GetString(0));
                    }

                    AddCommonProperties(details, null, null);
                    details.Properties.Add(new ExplorerProperty("Trigger", "Scope", "Database (DDL)"));
                    details.Properties.Add(new ExplorerProperty("Trigger", "Events", events.Count == 0 ? "-" : string.Join(", ", events)));
                    details.Properties.Add(new ExplorerProperty("Trigger", "Status", details.Object.IsDisabled ? "Disabled" : "Enabled"));
                }
            }

            return details;
        }

        private static void AddCommonProperties(ExplorerObjectDetails details, string owner, string description)
        {
            ExplorerObject obj = details.Object;
            details.Properties.Insert(0, new ExplorerProperty("General", "Name", obj.FullName));
            details.Properties.Insert(1, new ExplorerProperty("General", "Type", Describe(obj.TypeDescription)));
            details.Properties.Insert(2, new ExplorerProperty("General", "Object id", obj.ObjectId.ToString(CultureInfo.InvariantCulture)));
            int index = 3;
            if (!string.IsNullOrEmpty(owner))
            {
                details.Properties.Insert(index++, new ExplorerProperty("General", "Owner", owner));
            }

            details.Properties.Insert(index++, new ExplorerProperty("General", "Created", Date(obj.CreatedUtc)));
            details.Properties.Insert(index++, new ExplorerProperty("General", "Last modified", Date(obj.ModifiedUtc)));
            if (!string.IsNullOrEmpty(description))
            {
                details.Properties.Insert(index, new ExplorerProperty("General", "Description", description));
            }
        }

        private static async Task AddTablePropertiesAsync(SqlConnection connection, ExplorerObjectDetails details, CancellationToken cancellationToken)
        {
            using (SqlCommand command = Command(connection, TablePropertiesQuery))
            {
                command.Parameters.Add("@id", SqlDbType.Int).Value = details.Object.ObjectId;
                using (SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false))
                {
                    if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                    {
                        return;
                    }

                    var list = details.Properties;
                    long? rows = NullableLong(reader, "RowsCount");
                    list.Add(new ExplorerProperty("Storage", "Rows", rows.HasValue ? rows.Value.ToString("N0", CultureInfo.InvariantCulture) : "-"));
                    list.Add(new ExplorerProperty("Storage", "Reserved space", Pages(NullableLong(reader, "ReservedPages"))));
                    list.Add(new ExplorerProperty("Storage", "Used space", Pages(NullableLong(reader, "UsedPages"))));
                    list.Add(new ExplorerProperty("Storage", "Data space", Pages(NullableLong(reader, "DataPages"))));
                    long? used = NullableLong(reader, "UsedPages"), data = NullableLong(reader, "DataPages");
                    list.Add(new ExplorerProperty("Storage", "Index space", used.HasValue && data.HasValue ? Pages(used.Value - data.Value) : "-"));
                    list.Add(new ExplorerProperty("Storage", "Filegroup / partition scheme", Join(reader.GetNullableString("DataSpace"), reader.GetNullableString("DataSpaceType"))));
                    string lob = reader.GetNullableString("LobDataSpace");
                    if (!string.IsNullOrEmpty(lob))
                    {
                        list.Add(new ExplorerProperty("Storage", "Text/image filegroup", lob));
                    }

                    list.Add(new ExplorerProperty("Storage", "Partitions", reader.GetInt32(reader.GetOrdinal("PartitionCount")).ToString(CultureInfo.InvariantCulture)));
                    list.Add(new ExplorerProperty("Storage", "Data compression", reader.GetNullableString("Compression") ?? "-"));
                    list.Add(new ExplorerProperty("Structure", "Indexes", reader.GetInt32(reader.GetOrdinal("IndexCount")).ToString(CultureInfo.InvariantCulture)));
                    list.Add(new ExplorerProperty("Structure", "Triggers", reader.GetInt32(reader.GetOrdinal("TriggerCount")).ToString(CultureInfo.InvariantCulture)));
                    string identity = reader.GetNullableString("IdentityColumn");
                    if (!string.IsNullOrEmpty(identity))
                    {
                        list.Add(new ExplorerProperty("Structure", "Identity column", identity + " (seed " + reader.GetNullableString("IdentitySeed") + ", increment "
                                                                                + reader.GetNullableString("IdentityIncrement") + ", current " + (reader.GetNullableString("IdentityCurrent") ?? "-") + ")"));
                    }

                    string temporal = reader.GetNullableString("temporal_type_desc");
                    if (!string.IsNullOrEmpty(temporal) && temporal != "NON_TEMPORAL_TABLE")
                    {
                        string history = reader.GetNullableString("HistoryTable");
                        list.Add(new ExplorerProperty("Options", "Temporal", Describe(temporal) + (history == null ? string.Empty : " (history " + reader.GetNullableString("HistorySchema") + "." + history + ")")));
                    }

                    if (reader.GetBoolean(reader.GetOrdinal("is_memory_optimized")))
                    {
                        list.Add(new ExplorerProperty("Options", "Memory-optimized", "Yes, durability " + reader.GetNullableString("durability_desc")));
                    }

                    list.Add(new ExplorerProperty("Options", "Lock escalation", reader.GetNullableString("lock_escalation_desc") ?? "-"));
                    list.Add(new ExplorerProperty("Options", "Change tracking", reader.GetInt32(reader.GetOrdinal("ChangeTracking")) == 1 ? "On" : "Off"));
                    list.Add(new ExplorerProperty("Options", "Change data capture", reader.GetBoolean(reader.GetOrdinal("is_tracked_by_cdc")) ? "On" : "Off"));
                    list.Add(new ExplorerProperty("Options", "Replicated", reader.GetBoolean(reader.GetOrdinal("is_replicated")) ? "Yes" : "No"));
                    bool? ansi = NullableBool(reader, "uses_ansi_nulls");
                    list.Add(new ExplorerProperty("Options", "ANSI_NULLS", ansi.HasValue ? (ansi.Value ? "ON" : "OFF") : "-"));
                }
            }
        }

        private static async Task AddViewPropertiesAsync(SqlConnection connection, ExplorerObjectDetails details, CancellationToken cancellationToken)
        {
            using (SqlCommand command = Command(connection, ViewPropertiesQuery))
            {
                command.Parameters.Add("@id", SqlDbType.Int).Value = details.Object.ObjectId;
                using (SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false))
                {
                    if (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                    {
                        details.Properties.Add(new ExplorerProperty("View", "WITH CHECK OPTION", reader.GetBoolean(0) ? "Yes" : "No"));
                        details.Properties.Add(new ExplorerProperty("View", "Indexed view", reader.GetInt32(1) == 1 ? "Yes" : "No"));
                        details.Properties.Add(new ExplorerProperty("View", "Triggers", reader.GetInt32(2).ToString(CultureInfo.InvariantCulture)));
                    }
                }
            }
        }

        private static ExplorerObject ReadObject(SqlDataReader reader)
        {
            string type = reader.GetString(reader.GetOrdinal("TypeCode"));
            int parent = reader.GetInt32(reader.GetOrdinal("parent_object_id"));
            int disabled = reader.GetOrdinal("is_disabled");
            int rows = -1;
            for (int i = 0; i < reader.FieldCount; i++)
            {
                if (reader.GetName(i) == "RowsCount")
                {
                    rows = i;
                }
            }

            return new ExplorerObject
            {
                ObjectId = reader.GetInt32(reader.GetOrdinal("object_id")),
                Schema = reader.GetString(reader.GetOrdinal("SchemaName")),
                Name = reader.GetString(reader.GetOrdinal("name")),
                TypeCode = type,
                TypeDescription = reader.GetNullableString("type_desc"),
                Kind = KindOf(type),
                CreatedUtc = reader.GetNullableDateTime("create_date"),
                ModifiedUtc = reader.GetNullableDateTime("modify_date"),
                ParentObjectId = parent == 0 ? (int?)null : parent,
                ParentSchema = reader.GetNullableString("ParentSchema"),
                ParentName = reader.GetNullableString("ParentName"),
                IsDisabled = !reader.IsDBNull(disabled) && reader.GetBoolean(disabled),
                RowCount = rows >= 0 && !reader.IsDBNull(rows) ? System.Convert.ToInt64(reader.GetValue(rows), CultureInfo.InvariantCulture) : (long?)null
            };
        }

        internal static ExplorerObjectKind KindOf(string type)
        {
            switch ((type ?? string.Empty).Trim())
            {
                case "U":
                    return ExplorerObjectKind.Table;
                case "V":
                    return ExplorerObjectKind.View;
                case "P":
                case "PC":
                case "X":
                case "RF":
                    return ExplorerObjectKind.Procedure;
                case "TR":
                case "TA":
                    return ExplorerObjectKind.Trigger;
                default:
                    return ExplorerObjectKind.Function;
            }
        }

        /// <summary>nvarchar(50), decimal(18, 2), nvarchar(max), dbo.MyType.</summary>
        internal static string TypeText(SqlDataReader reader)
        {
            string name = reader.GetNullableString("TypeName") ?? "?";
            bool userDefined = reader.GetBoolean(reader.GetOrdinal("is_user_defined"));
            if (userDefined)
            {
                return reader.GetNullableString("TypeSchema") + "." + name;
            }

            short maxLength = reader.GetInt16(reader.GetOrdinal("max_length"));
            byte precision = reader.GetByte(reader.GetOrdinal("precision"));
            byte scale = reader.GetByte(reader.GetOrdinal("scale"));
            return TypeText(name, maxLength, precision, scale);
        }

        internal static string TypeText(string name, int maxLength, int precision, int scale)
        {
            switch (name)
            {
                case "char":
                case "varchar":
                case "binary":
                case "varbinary":
                    return name + "(" + (maxLength < 0 ? "max" : maxLength.ToString(CultureInfo.InvariantCulture)) + ")";
                case "nchar":
                case "nvarchar":
                    return name + "(" + (maxLength < 0 ? "max" : (maxLength / 2).ToString(CultureInfo.InvariantCulture)) + ")";
                case "decimal":
                case "numeric":
                    return name + "(" + precision.ToString(CultureInfo.InvariantCulture) + ", " + scale.ToString(CultureInfo.InvariantCulture) + ")";
                case "datetime2":
                case "time":
                case "datetimeoffset":
                    return name + "(" + scale.ToString(CultureInfo.InvariantCulture) + ")";
                default:
                    return name;
            }
        }

        /// <summary>USER_TABLE -> User table; SQL_INLINE_TABLE_VALUED_FUNCTION -> SQL inline table valued function.</summary>
        public static string Describe(string typeDescription)
        {
            if (string.IsNullOrEmpty(typeDescription))
            {
                return "-";
            }

            string text = typeDescription.Replace('_', ' ').ToLowerInvariant();
            text = text.Replace("sql ", "SQL ").Replace("clr ", "CLR ").Replace("ddl ", "DDL ");
            return char.ToUpperInvariant(text[0]) + text.Substring(1);
        }

        private static string Pages(long? pages)
        {
            if (!pages.HasValue)
            {
                return "-";
            }

            double kb = pages.Value * 8.0;
            return kb >= 1024 * 1024
                ? (kb / 1024 / 1024).ToString("N2", CultureInfo.InvariantCulture) + " GB"
                : kb >= 1024 ? (kb / 1024).ToString("N2", CultureInfo.InvariantCulture) + " MB" : kb.ToString("N0", CultureInfo.InvariantCulture) + " KB";
        }

        private static string Join(string a, string b)
        {
            return string.IsNullOrEmpty(a) ? "-" : string.IsNullOrEmpty(b) ? a : a + " (" + Describe(b) + ")";
        }

        private static string Date(DateTime? value)
        {
            return value.HasValue ? value.Value.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture) : "-";
        }

        private static bool? NullableBool(SqlDataReader reader, string column)
        {
            int ordinal = reader.GetOrdinal(column);
            return reader.IsDBNull(ordinal) ? (bool?)null : reader.GetBoolean(ordinal);
        }

        private static long? NullableLong(SqlDataReader reader, string column)
        {
            int ordinal = reader.GetOrdinal(column);
            return reader.IsDBNull(ordinal) ? (long?)null : System.Convert.ToInt64(reader.GetValue(ordinal), CultureInfo.InvariantCulture);
        }

        private static async Task<SqlConnection> OpenAsync(string connectionString, CancellationToken cancellationToken)
        {
            var connection = new SqlConnection(SqlScriptExecutor.PrepareConnectionString(connectionString));
            try
            {
                await connection.OpenAsync(cancellationToken).ConfigureAwait(false);
                return connection;
            }
            catch
            {
                connection.Dispose();
                throw;
            }
        }

        private static SqlCommand Command(SqlConnection connection, string sql)
        {
            SqlCommand command = connection.CreateCommand();
            command.CommandType = CommandType.Text;
            command.CommandText = sql;
            command.CommandTimeout = QueryTimeoutSeconds;
            return command;
        }
    }
}

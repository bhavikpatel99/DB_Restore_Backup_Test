using System;
using System.Collections.Generic;
using System.Linq;

namespace DatabaseBackupRestoreTool.Business.SqlText
{
    /// <summary>
    /// T-SQL word lists. <see cref="Reserved"/> is the SQL Server reserved keyword list: these words can never be
    /// unquoted identifiers, so changing their letter case can never change a query, even in a database with a
    /// case-sensitive collation. Data types and built-in functions are not reserved (a column can be called "date"),
    /// so the formatter never changes their case.
    /// </summary>
    public static class SqlKeywords
    {
        public static readonly IReadOnlyCollection<string> Reserved = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "ADD", "ALL", "ALTER", "AND", "ANY", "AS", "ASC", "AUTHORIZATION", "BACKUP", "BEGIN", "BETWEEN", "BREAK", "BROWSE",
            "BULK", "BY", "CASCADE", "CASE", "CHECK", "CHECKPOINT", "CLOSE", "CLUSTERED", "COALESCE", "COLLATE", "COLUMN", "COMMIT",
            "COMPUTE", "CONSTRAINT", "CONTAINS", "CONTAINSTABLE", "CONTINUE", "CONVERT", "CREATE", "CROSS", "CURRENT", "CURRENT_DATE",
            "CURRENT_TIME", "CURRENT_TIMESTAMP", "CURRENT_USER", "CURSOR", "DATABASE", "DBCC", "DEALLOCATE", "DECLARE", "DEFAULT",
            "DELETE", "DENY", "DESC", "DISK", "DISTINCT", "DISTRIBUTED", "DOUBLE", "DROP", "DUMP", "ELSE", "END", "ERRLVL", "ESCAPE",
            "EXCEPT", "EXEC", "EXECUTE", "EXISTS", "EXIT", "EXTERNAL", "FETCH", "FILE", "FILLFACTOR", "FOR", "FOREIGN", "FREETEXT",
            "FREETEXTTABLE", "FROM", "FULL", "FUNCTION", "GOTO", "GRANT", "GROUP", "HAVING", "HOLDLOCK", "IDENTITY", "IDENTITY_INSERT",
            "IDENTITYCOL", "IF", "IN", "INDEX", "INNER", "INSERT", "INTERSECT", "INTO", "IS", "JOIN", "KEY", "KILL", "LEFT", "LIKE",
            "LINENO", "LOAD", "MERGE", "NATIONAL", "NOCHECK", "NONCLUSTERED", "NOT", "NULL", "NULLIF", "OF", "OFF", "OFFSETS", "ON",
            "OPEN", "OPENDATASOURCE", "OPENQUERY", "OPENROWSET", "OPENXML", "OPTION", "OR", "ORDER", "OUTER", "OVER", "PERCENT",
            "PIVOT", "PLAN", "PRECISION", "PRIMARY", "PRINT", "PROC", "PROCEDURE", "PUBLIC", "RAISERROR", "READ", "READTEXT",
            "RECONFIGURE", "REFERENCES", "REPLICATION", "RESTORE", "RESTRICT", "RETURN", "REVERT", "REVOKE", "RIGHT", "ROLLBACK",
            "ROWCOUNT", "ROWGUIDCOL", "RULE", "SAVE", "SCHEMA", "SECURITYAUDIT", "SELECT", "SEMANTICKEYPHRASETABLE",
            "SEMANTICSIMILARITYDETAILSTABLE", "SEMANTICSIMILARITYTABLE", "SESSION_USER", "SET", "SETUSER", "SHUTDOWN", "SOME",
            "STATISTICS", "SYSTEM_USER", "TABLE", "TABLESAMPLE", "TEXTSIZE", "THEN", "TO", "TOP", "TRAN", "TRANSACTION", "TRIGGER",
            "TRUNCATE", "TRY_CONVERT", "TSEQUAL", "UNION", "UNIQUE", "UNPIVOT", "UPDATE", "UPDATETEXT", "USE", "USER", "VALUES",
            "VARYING", "VIEW", "WAITFOR", "WHEN", "WHERE", "WHILE", "WITH", "WITHIN", "WRITETEXT"
        };

        /// <summary>Non-reserved words that are coloured as keywords (never re-cased: they can be identifiers).</summary>
        public static readonly IReadOnlyCollection<string> Contextual = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "TRY", "CATCH", "THROW", "NOCOUNT", "XACT_ABORT", "ANSI_NULLS", "QUOTED_IDENTIFIER", "ANSI_PADDING", "ANSI_WARNINGS",
            "ARITHABORT", "CONCAT_NULL_YIELDS_NULL", "NUMERIC_ROUNDABORT", "OUTPUT", "OUT", "RETURNS", "APPLY", "PARTITION", "ROWS",
            "RANGE", "PRECEDING", "FOLLOWING", "UNBOUNDED", "ROW", "OFFSET", "NEXT", "ONLY", "FIRST", "LAST", "MATCHED", "SOURCE",
            "TARGET", "ISOLATION", "LEVEL", "COMMITTED", "UNCOMMITTED", "REPEATABLE", "SERIALIZABLE", "SNAPSHOT", "NOLOCK",
            "READPAST", "UPDLOCK", "ROWLOCK", "TABLOCK", "TABLOCKX", "XLOCK", "PAGLOCK", "INCLUDE", "PERSISTED", "SPARSE",
            "LOGIN", "ROLE", "SEQUENCE", "SYNONYM", "TYPE", "PARTITION", "ENCRYPTION", "RECOMPILE", "SCHEMABINDING", "CALLER",
            "OWNER", "SELF", "MAXDOP", "OPTIMIZE", "UNKNOWN", "NOWAIT", "DELAY", "TIME", "STATUSONLY", "AT", "ZONE",
            "LOCAL", "GLOBAL", "STATIC", "KEYSET", "DYNAMIC", "FAST_FORWARD", "READ_ONLY", "SCROLL", "FORWARD_ONLY", "RAW",
            "AUTO", "PATH", "EXPLICIT", "ELEMENTS", "ROOT", "JSON", "WITHOUT_ARRAY_WRAPPER", "INCLUDE_NULL_VALUES", "XMLNAMESPACES"
        };

        public static readonly IReadOnlyCollection<string> DataTypes = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "bigint", "binary", "bit", "char", "cursor", "date", "datetime", "datetime2", "datetimeoffset", "decimal", "float",
            "geography", "geometry", "hierarchyid", "image", "int", "money", "nchar", "ntext", "numeric", "nvarchar", "real",
            "rowversion", "smalldatetime", "smallint", "smallmoney", "sql_variant", "sysname", "text", "time", "timestamp",
            "tinyint", "uniqueidentifier", "varbinary", "varchar", "xml", "max", "json", "vector"
        };

        public static readonly IReadOnlyCollection<string> Functions = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "ABS", "AVG", "CAST", "CEILING", "CHARINDEX", "CHECKSUM", "CHOOSE", "CONCAT", "CONCAT_WS", "COUNT", "COUNT_BIG",
            "CUME_DIST", "DATALENGTH", "DATEADD", "DATEDIFF", "DATEDIFF_BIG", "DATEFROMPARTS", "DATENAME", "DATEPART", "DATE_BUCKET",
            "DATETRUNC", "DAY", "DB_ID", "DB_NAME", "DENSE_RANK", "EOMONTH", "ERROR_LINE", "ERROR_MESSAGE", "ERROR_NUMBER",
            "ERROR_PROCEDURE", "ERROR_SEVERITY", "ERROR_STATE", "EXP", "FIRST_VALUE", "FLOOR", "FORMAT", "FORMATMESSAGE",
            "GETDATE", "GETUTCDATE", "GREATEST", "GROUPING", "HASHBYTES", "HOST_NAME", "IIF", "ISDATE", "ISJSON", "ISNULL", "ISNUMERIC",
            "JSON_ARRAY", "JSON_MODIFY", "JSON_OBJECT", "JSON_QUERY", "JSON_VALUE", "LAG", "LAST_VALUE", "LEAD", "LEAST", "LEFT",
            "LEN", "LOG", "LOG10", "LOWER", "LTRIM", "MAX", "MIN", "MONTH", "NCHAR", "NEWID", "NEWSEQUENTIALID", "NTILE",
            "OBJECT_ID", "OBJECT_NAME", "OBJECT_SCHEMA_NAME", "PARSE", "PATINDEX", "PERCENT_RANK", "PERCENTILE_CONT",
            "PERCENTILE_DISC", "POWER", "QUOTENAME", "RAND", "RANK", "REPLACE", "REPLICATE", "REVERSE", "ROUND", "ROW_NUMBER",
            "RTRIM", "SCHEMA_ID", "SCHEMA_NAME", "SCOPE_IDENTITY", "SERVERPROPERTY", "SIGN", "SPACE", "SQRT", "SQUARE", "STDEV",
            "STR", "STRING_AGG", "STRING_ESCAPE", "STRING_SPLIT", "STUFF", "SUBSTRING", "SUM", "SUSER_NAME", "SUSER_SNAME",
            "SWITCHOFFSET", "SYSDATETIME", "SYSDATETIMEOFFSET", "SYSUTCDATETIME", "TODATETIMEOFFSET", "TRANSLATE", "TRIM",
            "TRY_CAST", "TRY_PARSE", "TYPE_NAME", "UNICODE", "UPPER", "USER_NAME", "VAR", "YEAR", "OPENJSON", "DB_NAME",
            "ORIGINAL_LOGIN", "APP_NAME", "XACT_STATE", "IDENT_CURRENT", "COL_NAME", "COLUMNPROPERTY", "OBJECTPROPERTY",
            "DATABASEPROPERTYEX", "HAS_PERMS_BY_NAME", "IS_MEMBER", "IS_SRVROLEMEMBER", "COMPRESS", "DECOMPRESS"
        };

        /// <summary>Everything offered by code completion as a keyword, upper case, sorted.</summary>
        public static readonly IReadOnlyList<string> CompletionKeywords =
            Reserved.Concat(Contextual).Select(w => w.ToUpperInvariant()).Distinct().OrderBy(w => w, StringComparer.Ordinal).ToArray();

        public static bool IsReserved(string word)
        {
            return word != null && ((HashSet<string>)Reserved).Contains(word);
        }

        public static bool IsContextual(string word)
        {
            return word != null && ((HashSet<string>)Contextual).Contains(word);
        }

        public static bool IsDataType(string word)
        {
            return word != null && ((HashSet<string>)DataTypes).Contains(word);
        }

        public static bool IsFunction(string word)
        {
            return word != null && ((HashSet<string>)Functions).Contains(word);
        }
    }
}

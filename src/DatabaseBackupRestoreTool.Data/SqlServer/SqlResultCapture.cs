using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using DatabaseBackupRestoreTool.Common.Models;
using Microsoft.Data.SqlClient;

namespace DatabaseBackupRestoreTool.Data.SqlServer
{
    /// <summary>Reads all result sets of a command, keeping the column names, the row count and the first rows of each.</summary>
    internal static class SqlResultCapture
    {
        public const int MaxSets = 20;
        public const int MaxRows = 20;
        public const int MaxColumns = 50;
        public const int MaxValueLength = 500;

        /// <summary>Reads every result set to the end. Returns the samples; <paramref name="totals"/> receives the number of rows and result sets.</summary>
        public static async Task<List<SqlResultSetSample>> ReadAsync(SqlDataReader reader, CancellationToken cancellationToken, Action<long, int> totals)
        {
            var samples = new List<SqlResultSetSample>();
            long rows = 0;
            int sets = 0;
            do
            {
                if (reader.FieldCount == 0)
                {
                    continue;
                }

                sets++;
                bool keep = samples.Count < MaxSets;
                int columns = Math.Min(reader.FieldCount, MaxColumns);
                var names = new string[columns];
                for (int i = 0; i < columns; i++)
                {
                    names[i] = reader.GetName(i);
                }

                var sampled = new List<string[]>();
                long count = 0;
                while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                {
                    count++;
                    if (keep && sampled.Count < MaxRows)
                    {
                        var values = new string[columns];
                        for (int i = 0; i < columns; i++)
                        {
                            values[i] = Format(reader.IsDBNull(i) ? null : reader.GetValue(i));
                        }

                        sampled.Add(values);
                    }
                }

                rows += count;
                if (keep)
                {
                    samples.Add(new SqlResultSetSample { Columns = names, RowCount = count, Rows = sampled });
                }
            }
            while (await reader.NextResultAsync(cancellationToken).ConfigureAwait(false));

            totals?.Invoke(rows, sets);
            return samples;
        }

        /// <summary>
        /// SQL Server style text for a value: invariant numbers, bit as 1/0, ISO dates, binary as 0x..., NULL as null.
        /// </summary>
        public static string Format(object value)
        {
            if (value == null || value is DBNull)
            {
                return null;
            }

            string text;
            if (value is bool)
            {
                text = (bool)value ? "1" : "0";
            }
            else if (value is DateTime)
            {
                var date = (DateTime)value;
                text = date.TimeOfDay == TimeSpan.Zero ? date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) : date.ToString("yyyy-MM-dd HH:mm:ss.FFFFFFF", CultureInfo.InvariantCulture).TrimEnd('.');
            }
            else if (value is DateTimeOffset)
            {
                text = ((DateTimeOffset)value).ToString("yyyy-MM-dd HH:mm:ss.FFFFFFF zzz", CultureInfo.InvariantCulture).Replace(". ", " ");
            }
            else if (value is byte[])
            {
                var bytes = (byte[])value;
                text = "0x" + BitConverter.ToString(bytes, 0, Math.Min(bytes.Length, MaxValueLength / 2)).Replace("-", string.Empty);
            }
            else if (value is IFormattable)
            {
                text = ((IFormattable)value).ToString(null, CultureInfo.InvariantCulture);
            }
            else
            {
                text = Convert.ToString(value, CultureInfo.InvariantCulture);
            }

            return text.Length > MaxValueLength ? text.Substring(0, MaxValueLength) + "..." : text;
        }
    }
}

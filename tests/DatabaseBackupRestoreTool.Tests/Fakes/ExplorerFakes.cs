using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using DatabaseBackupRestoreTool.Common.Models;
using DatabaseBackupRestoreTool.Data.Explorer;
using Microsoft.Data.SqlClient;

namespace DatabaseBackupRestoreTool.Tests.Fakes
{
    internal sealed class FakeDatabaseBrowser : ISqlDatabaseBrowser
    {
        public DatabaseContents Contents { get; set; } = new DatabaseContents();

        public Dictionary<int, ExplorerObjectDetails> Details { get; } = new Dictionary<int, ExplorerObjectDetails>();

        public List<string> ConnectionStrings { get; } = new List<string>();

        public Task<DatabaseContents> ReadContentsAsync(string connectionString, CancellationToken cancellationToken)
        {
            ConnectionStrings.Add(connectionString);
            return Task.FromResult(Contents);
        }

        public Task<ExplorerObjectDetails> ReadObjectAsync(string connectionString, ExplorerObjectKind kind, int objectId, CancellationToken cancellationToken)
        {
            ConnectionStrings.Add(connectionString);
            ExplorerObjectDetails details;
            return Task.FromResult(Details.TryGetValue(objectId, out details) ? details : null);
        }
    }

    internal sealed class FakeTablePageReader : ISqlTablePageReader
    {
        public List<TablePageQuery> Queries { get; } = new List<TablePageQuery>();

        public List<string> ConnectionStrings { get; } = new List<string>();

        public List<object[]> Rows { get; } = new List<object[]>();

        public Exception Failure { get; set; }

        public Task<TableDataPage> ReadPageAsync(string connectionString, TablePageQuery query, CancellationToken cancellationToken)
        {
            ConnectionStrings.Add(connectionString);
            Queries.Add(query);
            if (Failure != null)
            {
                throw Failure;
            }

            var page = new TableDataPage { Columns = query.Table.Columns, Offset = query.Offset, PageSize = query.PageSize };
            foreach (object[] row in Rows.Skip((int)query.Offset).Take(query.PageSize))
            {
                page.Rows.Add(row);
                page.TruncatedCells.Add(null);
            }

            page.HasMoreRows = Rows.Count > query.Offset + query.PageSize;
            page.TotalRows = Rows.Count;
            return Task.FromResult(page);
        }
    }

    internal sealed class FakeTableEditor : ISqlTableEditor
    {
        public List<TableEditPlan> Plans { get; } = new List<TableEditPlan>();

        public List<string> ConnectionStrings { get; } = new List<string>();

        public Func<TableEditPlan, TableEditOutcome> Behavior { get; set; }

        public Task<TableEditOutcome> ApplyAsync(string connectionString, TableEditPlan plan, CancellationToken cancellationToken)
        {
            ConnectionStrings.Add(connectionString);
            Plans.Add(plan);
            if (Behavior != null)
            {
                return Task.FromResult(Behavior(plan));
            }

            return Task.FromResult(new TableEditOutcome
            {
                Succeeded = true,
                Inserted = plan.Changes.Count(c => c.Kind == TableRowChangeKind.Insert),
                Updated = plan.Changes.Count(c => c.Kind == TableRowChangeKind.Update),
                Deleted = plan.Changes.Count(c => c.Kind == TableRowChangeKind.Delete)
            });
        }
    }
}

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using DatabaseBackupRestoreTool.Business.Interfaces;
using DatabaseBackupRestoreTool.Business.Models;
using DatabaseBackupRestoreTool.Common.Helpers;
using DatabaseBackupRestoreTool.Common.Logging;
using DatabaseBackupRestoreTool.Common.Models;
using DatabaseBackupRestoreTool.Common.Security;
using DatabaseBackupRestoreTool.UI.Controls;
using DatabaseBackupRestoreTool.UI.Infrastructure;
using DatabaseBackupRestoreTool.UI.Models;
using DatabaseBackupRestoreTool.UI.Navigation;
using DatabaseBackupRestoreTool.UI.Services;
using DatabaseBackupRestoreTool.UI.Theme;

namespace DatabaseBackupRestoreTool.UI.Forms
{
    /// <summary>
    /// Database Explorer (Phase 13): the connected server's databases and their tables, views, stored procedures,
    /// functions, triggers and schemas in a tree (read from the catalog only). A table shows its rows one page at a time
    /// (search, filters and sorting run on the server; the whole table is never loaded) and its columns, keys, foreign
    /// keys, indexes, constraints, dependencies and properties. Rows are changed only in the explicit edit mode: every
    /// typed value is checked against the column type, changes are highlighted until saved, and saving runs
    /// parameterized INSERT, UPDATE and DELETE statements in one transaction after a confirmation for bulk changes,
    /// deletes and production. Search and filter values and cell values are never logged.
    /// </summary>
    public partial class DatabaseExplorerForm : Form, IModulePage, IApplicationCloseGuard
    {
        private const int QueryScriptRows = 1000;
        private const string AllFiltersText = "all filters (AND)";

        private static readonly int[] PageSizes = { 100, 200, 500, 1000, 2000, 5000 };
        private static readonly ExportFilterOperator[] Operators = (ExportFilterOperator[])Enum.GetValues(typeof(ExportFilterOperator));
        private static readonly Color ModifiedBack = Color.FromArgb(254, 249, 195);
        private static readonly Color NewBack = Color.FromArgb(220, 252, 231);
        private static readonly Color DeletedBack = Color.FromArgb(254, 226, 226);
        private static readonly Color ErrorBack = Color.FromArgb(254, 202, 202);
        private static readonly Color EditOnBack = Color.FromArgb(254, 243, 199);
        private static readonly Color EditOnFore = Color.FromArgb(146, 64, 14);

        private readonly IDatabaseExplorerService _explorer;
        private readonly IActiveConnectionContext _activeConnection;
        private readonly INavigationService _navigation;
        private readonly IDialogService _dialogs;
        private readonly IStatusService _status;
        private readonly IAppLogger _logger;
        private readonly RoleGate _gate;
        private readonly Font _strikeFont;
        private readonly Font _italicFont;

        private readonly Dictionary<string, DatabaseContents> _contents = new Dictionary<string, DatabaseContents>(StringComparer.OrdinalIgnoreCase);
        private ExplorerServer _server;
        private string _loadedFingerprint;
        private TreeNode _selectedNode;

        // The object on the right.
        private ExplorerDatabaseItem _database;
        private ExplorerTableInfo _table;
        private ExplorerObjectDetails _details;

        // The data tab.
        private readonly List<GridRow> _rows = new List<GridRow>();
        private readonly List<ExportSort> _sort = new List<ExportSort>();
        private readonly List<ExportFilter> _filters = new List<ExportFilter>();
        private TableDataPage _page;
        private string _search;
        private bool _matchAll = true;
        private bool _editMode;
        private bool _filtersVisible;
        private bool _dataLoaded;

        private bool _isBusy;
        private bool _isSaving;
        private bool _suppressEvents;
        private CancellationTokenSource _operation;

        // Reading a database's objects for the tree is independent of the object on the right; cancelled on refresh, disconnect and close.
        private CancellationTokenSource _treeLoads = new CancellationTokenSource();

        public DatabaseExplorerForm(
            IDatabaseExplorerService explorer,
            IActiveConnectionContext activeConnection,
            INavigationService navigation,
            IDialogService dialogs,
            IStatusService status,
            IAppLogger logger,
            IAuthorizationService authorization)
        {
            _explorer = explorer;
            _activeConnection = activeConnection;
            _navigation = navigation;
            _dialogs = dialogs;
            _status = status;
            _logger = logger.ForContext<DatabaseExplorerForm>();

            _gate = new RoleGate(authorization, this, UpdateButtons);
            InitializeComponent();
            _gate.ToolTip = toolTip;
            _strikeFont = new Font(dgvData.Font, FontStyle.Strikeout);
            _italicFont = new Font(dgvData.Font, FontStyle.Italic);
            Disposed += (sender, e) =>
            {
                _gate.Dispose();
                _strikeFont.Dispose();
                _italicFont.Dispose();
            };

            FillChoices();
            ApplyTheme();
            ShowFilters(false);
            ShowNotConnected();

            _activeConnection.Changed += ActiveConnection_Changed;
            Disposed += (sender, e) =>
            {
                _activeConnection.Changed -= ActiveConnection_Changed;
                CancelOperation();
                _treeLoads.Cancel();
            };
        }

        // ------------------------------------------------------------------ IModulePage / close guard

        public void OnNavigatedTo()
        {
            if (_isSaving)
            {
                return;
            }

            string fingerprint = CurrentFingerprint();
            if (fingerprint == null)
            {
                ShowNotConnected();
            }
            else if (_server == null || fingerprint != _loadedFingerprint)
            {
                LoadServer(true);
            }
        }

        public bool CanNavigateAway()
        {
            // The page stays open in the background: pending edits are kept (and still need Save or Discard).
            if (HasPendingEdits())
            {
                _status.SetStatus("Unsaved changes to " + _table.FullName + " are kept in the Database Explorer until you save or discard them.", BadgeKind.Warning);
            }

            return true;
        }

        public bool CanCloseApplication()
        {
            if (_isSaving)
            {
                _dialogs.ShowWarning("Database Explorer", "Changes are being saved to " + _table.FullName + ". Wait until the save has finished before closing the application.");
                return false;
            }

            return !HasPendingEdits()
                   || _dialogs.Confirm("Database Explorer", "The changes to " + _table.FullName + " have not been saved.\r\n\r\nClose the application and discard them?");
        }

        // ------------------------------------------------------------------ setup

        private void FillChoices()
        {
            _suppressEvents = true;
            try
            {
                cboMatch.Items.AddRange(new object[] { new ComboItem<bool>(AllFiltersText, true), new ComboItem<bool>("any filter (OR)", false) });
                cboMatch.SelectedIndex = 0;
                foreach (int size in PageSizes)
                {
                    cboPageSize.Items.Add(new ComboItem<int>(size.ToString("N0", CultureInfo.CurrentCulture), size));
                }

                cboPageSize.SelectedIndex = Array.IndexOf(PageSizes, TableDataPage.DefaultPageSize);
                colFilterOperator.Items.AddRange(Operators.Select(o => (object)ExportFilter.Describe(o)).ToArray());
            }
            finally
            {
                _suppressEvents = false;
            }
        }

        private void ApplyTheme()
        {
            AutoScrollMinSize = new Size(UiScale.Px(980), UiScale.Px(640));
            BackColor = tlpRoot.BackColor = splitMain.BackColor = AppTheme.ContentBackground;
            splitMain.Panel1.BackColor = splitMain.Panel2.BackColor = AppTheme.ContentBackground;
            lblTreeTitle.Font = lblObjectTitle.Font = AppTheme.HeadingFont;
            lblTreeTitle.ForeColor = lblObjectTitle.ForeColor = AppTheme.TextPrimary;
            lblBannerTitle.Font = AppTheme.SemiboldFont;
            lblBannerTitle.ForeColor = AppTheme.TextPrimary;
            foreach (Label label in new[] { lblBannerDetail, lblTreeInfo, lblObjectInfo, lblSortInfo, lblEditInfo, lblFilterNote, lblRows, lblDefinitionNote, lblSearch, lblPageSize })
            {
                label.ForeColor = AppTheme.TextSecondary;
            }

            ThemeHelper.StylePrimaryButton(btnSave);
            foreach (Button button in new[] { btnRefresh, btnSearch, btnFilters, btnReload, btnAddRow, btnDeleteRows, btnSetNull, btnDiscard, btnApplyFilters, btnClearFilters,
                         btnFirst, btnPrevious, btnNext, btnLast, btnCopy, btnExportRows, btnExportTable, btnImport, btnOpenQuery })
            {
                ThemeHelper.StyleSecondaryButton(button);
            }

            foreach (DataGridView grid in new[] { dgvData, dgvFilters, dgvColumns, dgvKeys, dgvForeignKeys, dgvIndexes, dgvConstraints, dgvDependencies, dgvProperties, dgvParameters })
            {
                ThemeHelper.StyleGrid(grid);
            }

            dgvData.RowHeadersVisible = true;
            dgvData.RowHeadersWidth = UiScale.Px(64);
            dgvData.SelectionMode = DataGridViewSelectionMode.CellSelect;
            dgvData.MultiSelect = true;
            dgvData.ReadOnly = true;
            dgvData.RowTemplate.Height = UiScale.Px(24);
            dgvData.DefaultCellStyle.WrapMode = DataGridViewTriState.False;
            dgvData.ShowCellErrors = true;
            ThemeHelper.EnableDoubleBuffering(dgvData);
            dgvFilters.ReadOnly = false;
            dgvFilters.AllowUserToAddRows = dgvFilters.AllowUserToDeleteRows = true;
            dgvFilters.RowTemplate.Height = UiScale.Px(26);
            dgvFilters.SelectionMode = DataGridViewSelectionMode.CellSelect;
            rtbDefinition.BackColor = AppTheme.Surface;
            rtbDefinition.ForeColor = AppTheme.TextPrimary;
            tvObjects.BackColor = AppTheme.Surface;
            tvObjects.ForeColor = AppTheme.TextPrimary;
            tvObjects.ItemHeight = UiScale.Px(22);
            chkEditMode.FlatStyle = FlatStyle.Flat;
            chkEditMode.FlatAppearance.CheckedBackColor = EditOnBack;
            ShowEditModeState();
            foreach (TabPage page in tabObject.TabPages)
            {
                page.BackColor = AppTheme.Surface;
            }

            NativeMethods.SetCueBanner(txtFilter, "Find objects by name");
            NativeMethods.SetCueBanner(txtSearch, "Text in any text column");
            toolTip.SetToolTip(txtFilter, "Show only the objects whose name contains this text (in the databases that are open in the tree)");
            toolTip.SetToolTip(txtSearch, "Find rows that contain this text in any text column. The text is sent as a parameter and never logged.");
            toolTip.SetToolTip(btnFilters, "Show or hide the column filters");
            toolTip.SetToolTip(btnReload, "Read the current page again");
            toolTip.SetToolTip(chkEditMode, "Allow changing, adding and deleting rows. Changes are saved only when you choose Save changes.");
            toolTip.SetToolTip(btnAddRow, "Add a new row at the end of the page (columns left empty get their default)");
            toolTip.SetToolTip(btnDeleteRows, "Mark the selected rows for deletion (choose again to keep them). Delete key.");
            toolTip.SetToolTip(btnSetNull, "Set the selected cells to NULL (Ctrl+0)");
            toolTip.SetToolTip(btnSave, "Check the changes, confirm them and save them in one transaction");
            toolTip.SetToolTip(btnDiscard, "Forget the changes that have not been saved");
            toolTip.SetToolTip(btnCopy, "Copy the selected cells (Ctrl+C; Ctrl+Shift+C with column names)");
            toolTip.SetToolTip(btnExportRows, "Write the selected rows to a CSV, Excel, JSON, XML or SQL INSERT file");
            toolTip.SetToolTip(btnExportTable, "Open Data Export with this table ticked (all rows, with filters and options)");
            toolTip.SetToolTip(btnImport, "Open Data Import with this table as the target");
            toolTip.SetToolTip(btnOpenQuery, "Open a SELECT TOP " + QueryScriptRows + " script in the Query Editor. It is not run until you choose Execute.");
            toolTip.SetToolTip(dgvData, "Click a column header to sort (Shift+click adds a column to the sort)");
        }

        // ------------------------------------------------------------------ server and tree

        private async void LoadServer(bool announce)
        {
            if (_isBusy)
            {
                return;
            }

            if (!_activeConnection.IsConnected)
            {
                ShowNotConnected();
                return;
            }

            try
            {
                OperationResult<ExplorerServer> result;
                using (BeginOperation(announce ? "Reading the databases of the server..." : null))
                {
                    result = await _explorer.LoadServerAsync(_operation.Token);
                }

                if (IsDisposed)
                {
                    return;
                }

                if (!result.Succeeded)
                {
                    badgeTarget.SetStatus(new StatusDisplay("Error", BadgeKind.Danger));
                    lblBannerDetail.Text = result.Message;
                    _status.SetStatus(result.Message, BadgeKind.Danger);
                    return;
                }

                ShowServer(result.Value);
                if (announce)
                {
                    _status.SetStatus(result.Value.Databases.Count + " database(s) on " + result.Value.ServerName + ".");
                }
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception ex)
            {
                HandleUnexpected("Reading the databases", ex);
            }
        }

        private void ShowServer(ExplorerServer server)
        {
            string previousDatabase = _database == null ? server.ConnectedDatabase : _database.Name;
            string previousObject = _table != null ? _table.FullName : _details != null && _details.Object != null ? _details.Object.FullName : null;
            _server = server;
            _loadedFingerprint = CurrentFingerprint();
            ResetTreeLoads();
            _contents.Clear();
            ClearObject();

            tvObjects.BeginUpdate();
            try
            {
                tvObjects.Nodes.Clear();
                TreeNode root = new TreeNode(server.ServerName + (string.IsNullOrEmpty(server.ProfileName) ? string.Empty : "  (" + server.ProfileName + ")"))
                {
                    Tag = new NodeInfo(NodeKind.Server),
                    NodeFont = AppTheme.SemiboldFont
                };
                tvObjects.Nodes.Add(root);
                TreeNode system = new TreeNode("System Databases") { Tag = new NodeInfo(NodeKind.Folder) { Text = "System Databases" } };
                foreach (ExplorerDatabaseItem database in server.Databases)
                {
                    TreeNode node = DatabaseNode(database);
                    (database.IsSystem ? system.Nodes : root.Nodes).Add(node);
                }

                if (system.Nodes.Count > 0)
                {
                    root.Nodes.Insert(0, system);
                }

                root.Expand();
            }
            finally
            {
                tvObjects.EndUpdate();
            }

            UpdateBanner();
            lblTreeInfo.Text = server.Databases.Count + " database(s). Expand a database to see its objects.";
            TreeNode select = FindDatabaseNode(previousDatabase);
            if (select != null)
            {
                _pendingObject = previousObject;
                select.Expand();
                tvObjects.SelectedNode = select;
            }
            else
            {
                tvObjects.SelectedNode = tvObjects.Nodes[0];
            }

            UpdateButtons();
        }

        // The object to select again once its database has been read (after a refresh).
        private string _pendingObject;

        private static TreeNode DatabaseNode(ExplorerDatabaseItem database)
        {
            string text = database.Name;
            if (!database.IsOnline)
            {
                text += "  (" + (database.State ?? "unknown").ToLowerInvariant() + ")";
            }
            else if (database.IsProduction)
            {
                text += "  [PRODUCTION]";
            }
            else if (database.IsToolDatabase)
            {
                text += "  (tool database)";
            }

            var node = new TreeNode(text) { Tag = new NodeInfo(NodeKind.Database) { Database = database } };
            if (!database.IsOnline)
            {
                node.ForeColor = AppTheme.TextMuted;
            }
            else
            {
                if (database.IsProduction)
                {
                    node.ForeColor = AppTheme.Danger;
                }

                node.Nodes.Add(new TreeNode("Loading...") { Tag = new NodeInfo(NodeKind.Message) });
            }

            return node;
        }

        private TreeNode FindDatabaseNode(string name)
        {
            if (name == null || tvObjects.Nodes.Count == 0)
            {
                return null;
            }

            return AllNodes(tvObjects.Nodes[0].Nodes).FirstOrDefault(n =>
            {
                NodeInfo info = Info(n);
                return info != null && info.Kind == NodeKind.Database && string.Equals(info.Database.Name, name, StringComparison.OrdinalIgnoreCase);
            });
        }

        private static IEnumerable<TreeNode> AllNodes(TreeNodeCollection nodes)
        {
            foreach (TreeNode node in nodes)
            {
                yield return node;
                foreach (TreeNode child in AllNodes(node.Nodes))
                {
                    yield return child;
                }
            }
        }

        private static NodeInfo Info(TreeNode node)
        {
            return node == null ? null : node.Tag as NodeInfo;
        }

        private void TvObjects_BeforeExpand(object sender, TreeViewCancelEventArgs e)
        {
            NodeInfo info = Info(e.Node);
            if (info != null && info.Kind == NodeKind.Database && !info.Loaded && info.Database.IsOnline)
            {
                LoadDatabase(e.Node, false);
            }
        }

        private async void LoadDatabase(TreeNode node, bool announce)
        {
            NodeInfo info = Info(node);
            if (info == null || info.Loading)
            {
                return;
            }

            info.Loading = true;
            ExplorerDatabaseItem database = info.Database;
            try
            {
                if (announce)
                {
                    _status.SetStatus("Reading the objects of " + database.Name + "...");
                }

                OperationResult<DatabaseContents> result = await _explorer.LoadDatabaseAsync(database.Name, _treeLoads.Token);

                if (IsDisposed || node.TreeView == null)
                {
                    return;
                }

                if (!result.Succeeded)
                {
                    node.Nodes.Clear();
                    node.Nodes.Add(new TreeNode(result.Message) { Tag = new NodeInfo(NodeKind.Message), ForeColor = AppTheme.Danger });
                    _status.SetStatus(result.Message, BadgeKind.Danger);
                    return;
                }

                _contents[database.Name] = result.Value;
                info.Loaded = true;
                FillDatabaseNode(node, result.Value);
                if (result.Value.Truncated)
                {
                    _status.SetStatus(database.Name + " has more than " + DatabaseContents.MaxObjects.ToString("N0", CultureInfo.CurrentCulture)
                                      + " objects; only the first are listed. Use the name filter to find others.", BadgeKind.Warning);
                }

                if (_selectedNode == node)
                {
                    ShowDatabase(node);
                }

                SelectPendingObject(node);
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception ex)
            {
                HandleUnexpected("Reading the objects of " + database.Name, ex);
            }
            finally
            {
                info.Loading = false;
            }
        }

        private void SelectPendingObject(TreeNode databaseNode)
        {
            string name = _pendingObject;
            _pendingObject = null;
            if (name == null)
            {
                return;
            }

            TreeNode match = AllNodes(databaseNode.Nodes).FirstOrDefault(n =>
            {
                NodeInfo info = Info(n);
                return info != null && info.Kind == NodeKind.Object && string.Equals(info.Object.FullName, name, StringComparison.OrdinalIgnoreCase);
            });
            if (match != null)
            {
                tvObjects.SelectedNode = match;
            }
        }

        private static readonly ExplorerObjectKind[][] FolderKinds =
        {
            new[] { ExplorerObjectKind.Table },
            new[] { ExplorerObjectKind.View },
            new[] { ExplorerObjectKind.Procedure },
            new[] { ExplorerObjectKind.Function },
            new[] { ExplorerObjectKind.Trigger, ExplorerObjectKind.DatabaseTrigger }
        };

        private static readonly string[] FolderNames = { "Tables", "Views", "Stored Procedures", "Functions", "Triggers" };

        /// <summary>Builds the folders of a database node, keeping the folders the user had expanded.</summary>
        private void FillDatabaseNode(TreeNode node, DatabaseContents contents)
        {
            var expanded = new HashSet<string>(node.Nodes.Cast<TreeNode>().Where(n => n.IsExpanded && Info(n) != null).Select(n => Info(n).Text ?? string.Empty));
            string filter = txtFilter.Text.Trim();
            bool filtering = filter.Length > 0;
            tvObjects.BeginUpdate();
            try
            {
                node.Nodes.Clear();
                for (int i = 0; i < FolderNames.Length; i++)
                {
                    ExplorerObjectKind[] kinds = FolderKinds[i];
                    List<ExplorerObject> objects = contents.Objects
                        .Where(o => kinds.Contains(o.Kind) && (!filtering || Matches(o, filter)))
                        .OrderBy(o => o.Kind == ExplorerObjectKind.DatabaseTrigger ? 1 : 0)
                        .ThenBy(o => o.Schema ?? string.Empty, StringComparer.OrdinalIgnoreCase)
                        .ThenBy(o => o.Name, StringComparer.OrdinalIgnoreCase)
                        .ToList();
                    var folder = new TreeNode(FolderNames[i] + " (" + objects.Count.ToString("N0", CultureInfo.CurrentCulture) + ")")
                    {
                        Tag = new NodeInfo(NodeKind.Folder) { Text = FolderNames[i], Database = Info(node).Database, Count = objects.Count }
                    };
                    foreach (ExplorerObject obj in objects)
                    {
                        folder.Nodes.Add(ObjectNode(Info(node).Database, obj));
                    }

                    node.Nodes.Add(folder);
                    if (expanded.Contains(FolderNames[i]) || (filtering && objects.Count > 0))
                    {
                        folder.Expand();
                    }
                }

                List<ExplorerSchema> schemas = contents.Schemas.Where(s => !filtering || s.Name.IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0).ToList();
                var schemaFolder = new TreeNode("Schemas (" + schemas.Count.ToString("N0", CultureInfo.CurrentCulture) + ")")
                {
                    Tag = new NodeInfo(NodeKind.Folder) { Text = "Schemas", Database = Info(node).Database, Count = schemas.Count }
                };
                foreach (ExplorerSchema schema in schemas)
                {
                    schemaFolder.Nodes.Add(new TreeNode(schema.Name + "  (" + schema.ObjectCount + ")")
                    {
                        Tag = new NodeInfo(NodeKind.Schema) { Database = Info(node).Database, Schema = schema },
                        ToolTipText = "Owner: " + schema.Owner
                    });
                }

                node.Nodes.Add(schemaFolder);
                if (expanded.Contains("Schemas"))
                {
                    schemaFolder.Expand();
                }
            }
            finally
            {
                tvObjects.EndUpdate();
            }
        }

        private static bool Matches(ExplorerObject obj, string filter)
        {
            return obj.Name.IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0
                   || (obj.Schema != null && (obj.Schema + "." + obj.Name).IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0);
        }

        private static TreeNode ObjectNode(ExplorerDatabaseItem database, ExplorerObject obj)
        {
            string text = obj.FullName;
            if (obj.Kind == ExplorerObjectKind.Trigger && obj.ParentName != null)
            {
                text += "  (on " + obj.ParentFullName + ")";
            }
            else if (obj.Kind == ExplorerObjectKind.DatabaseTrigger)
            {
                text += "  (database)";
            }

            if (obj.IsDisabled)
            {
                text += "  (disabled)";
            }

            var node = new TreeNode(text) { Tag = new NodeInfo(NodeKind.Object) { Database = database, Object = obj }, ToolTipText = obj.TypeDescription };
            if (obj.IsDisabled)
            {
                node.ForeColor = AppTheme.TextMuted;
            }

            if (obj.Kind == ExplorerObjectKind.Table && obj.RowCount.HasValue)
            {
                node.ToolTipText = "Table, about " + obj.RowCount.Value.ToString("N0", CultureInfo.CurrentCulture) + " row(s)";
            }

            return node;
        }

        private void TxtFilter_TextChanged(object sender, EventArgs e)
        {
            if (tvObjects.Nodes.Count == 0)
            {
                return;
            }

            foreach (TreeNode node in AllNodes(tvObjects.Nodes[0].Nodes).Where(n => Info(n) != null && Info(n).Kind == NodeKind.Database && Info(n).Loaded).ToList())
            {
                DatabaseContents contents;
                if (_contents.TryGetValue(Info(node).Database.Name, out contents))
                {
                    FillDatabaseNode(node, contents);
                }
            }
        }

        private void TvObjects_BeforeSelect(object sender, TreeViewCancelEventArgs e)
        {
            if (_suppressEvents || e.Node == _selectedNode)
            {
                return;
            }

            if (_isSaving)
            {
                _status.SetStatus("Wait until the changes are saved.", BadgeKind.Warning);
                e.Cancel = true;
                return;
            }

            if (!ConfirmDiscard("open another object"))
            {
                e.Cancel = true;
            }
        }

        private void TvObjects_AfterSelect(object sender, TreeViewEventArgs e)
        {
            _selectedNode = e.Node;
            NodeInfo info = Info(e.Node);
            if (info == null)
            {
                return;
            }

            switch (info.Kind)
            {
                case NodeKind.Server:
                    ShowServerProperties();
                    break;
                case NodeKind.Database:
                    ShowDatabase(e.Node);
                    break;
                case NodeKind.Folder:
                    ShowFolder(info);
                    break;
                case NodeKind.Schema:
                    ShowSchema(info);
                    break;
                case NodeKind.Object:
                    if (info.Object.Kind == ExplorerObjectKind.Table)
                    {
                        LoadTable(info.Database, info.Object);
                    }
                    else
                    {
                        LoadObject(info.Database, info.Object);
                    }

                    break;
            }
        }

        private void TvObjects_NodeMouseClick(object sender, TreeNodeMouseClickEventArgs e)
        {
            if (e.Button == MouseButtons.Right)
            {
                tvObjects.SelectedNode = e.Node;
            }
        }

        private void TvObjects_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.F5)
            {
                RefreshNode(tvObjects.SelectedNode);
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.Enter && Info(tvObjects.SelectedNode) != null && Info(tvObjects.SelectedNode).Kind == NodeKind.Object)
            {
                OpenDataTab();
                e.Handled = true;
            }
        }

        private void RefreshNode(TreeNode node)
        {
            NodeInfo info = Info(node);
            if (info == null || info.Kind == NodeKind.Server || _isBusy)
            {
                if (!_isBusy)
                {
                    RefreshServer();
                }

                return;
            }

            if (!ConfirmDiscard("refresh"))
            {
                return;
            }

            TreeNode databaseNode = node;
            while (databaseNode != null && (Info(databaseNode) == null || Info(databaseNode).Kind != NodeKind.Database))
            {
                databaseNode = databaseNode.Parent;
            }

            if (databaseNode == null)
            {
                return;
            }

            if (info.Kind == NodeKind.Object)
            {
                _pendingObject = info.Object.FullName;
            }

            DiscardEdits();
            Info(databaseNode).Loaded = false;
            _contents.Remove(Info(databaseNode).Database.Name);
            LoadDatabase(databaseNode, true);
        }

        // ------------------------------------------------------------------ right side: server, database, folder, schema

        private void ClearObject()
        {
            CancelPage();
            _table = null;
            _details = null;
            _page = null;
            _dataLoaded = false;
            _rows.Clear();
            _sort.Clear();
            _filters.Clear();
            _search = null;
            _editMode = false;
            _suppressEvents = true;
            try
            {
                chkEditMode.Checked = false;
                txtSearch.Text = string.Empty;
                dgvFilters.Rows.Clear();
            }
            finally
            {
                _suppressEvents = false;
            }

            ShowEditModeState();

            dgvData.RowCount = 0;
            dgvData.Columns.Clear();
            ShowTabs();
            lblObjectTitle.Text = "Select an object";
            lblObjectInfo.Text = "Select a database, table, view, procedure, function or trigger in the tree on the left.";
            lblObjectInfo.ForeColor = AppTheme.TextSecondary;
            UpdateButtons();
        }

        /// <summary>
        /// Shows exactly these pages, in this order. Pages are added and removed one at a time, keeping a page that
        /// stays selected, and the control is hidden rather than emptied (an empty TabControl does not paint on Mono).
        /// </summary>
        private string _tabsKey;

        private void ShowTabs(params TabPage[] pages)
        {
            if (pages.Length == 0)
            {
                tabObject.Visible = false;
                return;
            }

            // The selected tab is kept when the same kind of object is shown (table to table); otherwise the first tab opens.
            string key = string.Join(",", pages.Select(p => p.Name));
            bool sameKind = key == _tabsKey;
            _tabsKey = key;
            tabObject.Visible = true;
            int index = tabObject.SelectedIndex;
            TabPage selected = index >= 0 && index < tabObject.TabCount ? tabObject.TabPages[index] : null;
            TabPage keep = sameKind && selected != null && pages.Contains(selected) ? selected : pages[0];
            tabObject.SuspendLayout();
            try
            {
                if (!tabObject.TabPages.Contains(keep))
                {
                    tabObject.TabPages.Insert(0, keep);
                }

                tabObject.SelectedTab = keep;
                foreach (TabPage page in tabObject.TabPages.Cast<TabPage>().Where(p => !pages.Contains(p)).ToList())
                {
                    tabObject.TabPages.Remove(page);
                }

                for (int i = 0; i < pages.Length; i++)
                {
                    if (tabObject.TabPages.IndexOf(pages[i]) == i)
                    {
                        continue;
                    }

                    if (tabObject.TabPages.Contains(pages[i]))
                    {
                        if (pages[i] == keep)
                        {
                            // Move the other pages around the selected one instead of removing it.
                            continue;
                        }

                        tabObject.TabPages.Remove(pages[i]);
                    }

                    tabObject.TabPages.Insert(Math.Min(i, tabObject.TabCount), pages[i]);
                }

                tabObject.SelectedTab = keep;

                // When the selected index does not change, Mono does not show a page that was inserted at it
                // (and ignores TabPage.Visible); Control.Show does.
                keep.Show();
            }
            finally
            {
                tabObject.ResumeLayout();
            }
        }

        private void ShowServerProperties()
        {
            ClearObject();
            _database = null;
            UpdateBanner();
            if (_server == null)
            {
                return;
            }

            lblObjectTitle.Text = _server.ServerName;
            lblObjectInfo.Text = "SQL Server " + _server.ProductVersion + ". " + _server.Databases.Count + " database(s).";
            FillProperties(new[]
            {
                new ExplorerProperty("Server", "Name", _server.ServerName),
                new ExplorerProperty("Server", "Connection profile", _server.ProfileName),
                new ExplorerProperty("Server", "Product version", _server.ProductVersion),
                new ExplorerProperty("Server", "Connected database", _server.ConnectedDatabase),
                new ExplorerProperty("Server", "Databases", _server.Databases.Count(d => !d.IsSystem).ToString(CultureInfo.CurrentCulture) + " user, "
                                                             + _server.Databases.Count(d => d.IsSystem).ToString(CultureInfo.CurrentCulture) + " system"),
                new ExplorerProperty("Server", "Production databases", string.Join(", ", _server.Databases.Where(d => d.IsProduction).Select(d => d.Name)))
            });
            ShowTabs(tabProperties);
        }

        private void ShowDatabase(TreeNode node)
        {
            ClearObject();
            ExplorerDatabaseItem database = Info(node).Database;
            _database = database;
            UpdateBanner();
            lblObjectTitle.Text = database.Name;
            var properties = new List<ExplorerProperty>
            {
                new ExplorerProperty("Database", "Name", database.Name),
                new ExplorerProperty("Database", "State", database.State),
                new ExplorerProperty("Database", "System database", YesNo(database.IsSystem)),
                new ExplorerProperty("Database", "Production", YesNo(database.IsProduction)),
                new ExplorerProperty("Access", "Table data", database.DataRefusal ?? "can be viewed"),
                new ExplorerProperty("Access", "Changing rows", database.EditRefusal ?? database.DataRefusal ?? "allowed in edit mode")
            };
            DatabaseContents contents;
            if (_contents.TryGetValue(database.Name, out contents))
            {
                foreach (IGrouping<ExplorerObjectKind, ExplorerObject> group in contents.Objects.GroupBy(o => o.Kind).OrderBy(g => g.Key))
                {
                    properties.Add(new ExplorerProperty("Objects", KindText(group.Key, true), group.Count().ToString("N0", CultureInfo.CurrentCulture)));
                }

                properties.Add(new ExplorerProperty("Objects", "Schemas", contents.Schemas.Count.ToString("N0", CultureInfo.CurrentCulture)));
                properties.Add(new ExplorerProperty("Objects", "Read at", contents.ReadUtc.ToLocalTime().ToString("g", CultureInfo.CurrentCulture)));
            }

            lblObjectInfo.Text = !database.IsOnline
                ? "The database is " + (database.State ?? "not online").ToLowerInvariant() + "; its objects cannot be read."
                : database.DataRefusal != null
                    ? database.DataRefusal
                    : database.IsProduction ? "PRODUCTION database: viewing rows needs the DBA role; changing rows also needs the production policy." : "Expand the database to see its objects.";
            lblObjectInfo.ForeColor = database.IsProduction ? AppTheme.Danger : AppTheme.TextSecondary;
            FillProperties(properties);
            ShowTabs(tabProperties);
        }

        private void ShowFolder(NodeInfo info)
        {
            ClearObject();
            _database = info.Database;
            UpdateBanner();
            lblObjectTitle.Text = info.Text;
            lblObjectInfo.Text = info.Database == null
                ? "Databases that come with SQL Server. Their structure can be browsed; their rows cannot be viewed here."
                : info.Count.ToString("N0", CultureInfo.CurrentCulture) + " item(s) in " + info.Database.Name + ". Select one to see its details.";
        }

        private void ShowSchema(NodeInfo info)
        {
            ClearObject();
            _database = info.Database;
            UpdateBanner();
            lblObjectTitle.Text = "Schema " + info.Schema.Name;
            lblObjectInfo.Text = info.Schema.ObjectCount + " object(s), owned by " + info.Schema.Owner + ".";
            var properties = new List<ExplorerProperty>
            {
                new ExplorerProperty("Schema", "Name", info.Schema.Name),
                new ExplorerProperty("Schema", "Owner", info.Schema.Owner),
                new ExplorerProperty("Schema", "Objects", info.Schema.ObjectCount.ToString("N0", CultureInfo.CurrentCulture))
            };
            DatabaseContents contents;
            if (_contents.TryGetValue(info.Database.Name, out contents))
            {
                foreach (ExplorerObject obj in contents.Objects.Where(o => string.Equals(o.Schema, info.Schema.Name, StringComparison.OrdinalIgnoreCase))
                             .OrderBy(o => o.Kind).ThenBy(o => o.Name, StringComparer.OrdinalIgnoreCase).Take(1000))
                {
                    properties.Add(new ExplorerProperty(KindText(obj.Kind, true), obj.Name, obj.TypeDescription));
                }
            }

            FillProperties(properties);
            ShowTabs(tabProperties);
        }

        // ------------------------------------------------------------------ right side: view, procedure, function, trigger

        private async void LoadObject(ExplorerDatabaseItem database, ExplorerObject obj)
        {
            ClearObject();
            _database = database;
            UpdateBanner();
            lblObjectTitle.Text = obj.FullName;
            lblObjectInfo.Text = "Reading " + obj.FullName + "...";
            TreeNode requested = _selectedNode;
            try
            {
                OperationResult<ExplorerObjectDetails> result;
                using (BeginOperation(null, false))
                {
                    result = await _explorer.LoadObjectAsync(database.Name, obj, _operation.Token);
                }

                if (IsDisposed || _selectedNode != requested)
                {
                    return;
                }

                if (!result.Succeeded)
                {
                    lblObjectInfo.Text = result.Message;
                    lblObjectInfo.ForeColor = AppTheme.Danger;
                    _status.SetStatus(result.Message, BadgeKind.Danger);
                    return;
                }

                ShowObject(result.Value);
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception ex)
            {
                HandleUnexpected("Reading " + obj.FullName, ex);
            }
        }

        private void ShowObject(ExplorerObjectDetails details)
        {
            _details = details;
            ExplorerObject obj = details.Object;
            lblObjectTitle.Text = obj.FullName;
            var info = new StringBuilder(obj.TypeDescription ?? KindText(obj.Kind, false));
            if (obj.ParentName != null)
            {
                info.Append(" on ").Append(obj.ParentFullName);
            }

            if (obj.IsDisabled)
            {
                info.Append(" (disabled)");
            }

            if (obj.ModifiedUtc.HasValue)
            {
                info.Append(". Last changed ").Append(obj.ModifiedUtc.Value.ToLocalTime().ToString("g", CultureInfo.CurrentCulture));
            }

            lblObjectInfo.Text = info + ".";
            rtbDefinition.Text = details.Definition ?? string.Empty;
            lblDefinitionNote.Text = details.DefinitionNote ?? "The definition as stored in the database (read-only). Copy it, or change the object with a script.";
            lblDefinitionNote.ForeColor = details.Definition == null ? AppTheme.Warning : AppTheme.TextSecondary;

            var pages = new List<TabPage> { tabDefinition };
            if (obj.Kind == ExplorerObjectKind.Procedure || obj.Kind == ExplorerObjectKind.Function)
            {
                FillGrid(dgvParameters, new[] { Col("Parameter", 0, 30), Col("Type", 150), Col("Direction", 90), Col("Default", 90), Col("Read-only", 80) },
                    details.Parameters.Select(p => new object[]
                    {
                        string.IsNullOrEmpty(p.Name) ? "(return value)" : p.Name, p.TypeText, string.IsNullOrEmpty(p.Name) ? "Return" : p.IsOutput ? "Output" : "Input",
                        p.HasDefault ? "has default" : string.Empty, p.IsReadOnly ? "Yes" : string.Empty
                    }));
                pages.Add(tabParameters);
            }

            if (details.Columns.Count > 0)
            {
                FillGrid(dgvColumns, new[] { Col("#", 40), Col("Column", 0, 40), Col("Type", 150), Col("Nullable", 70) },
                    details.Columns.Select((c, i) => new object[] { i + 1, c.Name, c.TypeText, YesNo(c.IsNullable) }));
                pages.Add(tabColumns);
            }

            FillDependencies(details.Dependencies);
            FillProperties(details.Properties);
            pages.Add(tabDependencies);
            pages.Add(tabProperties);
            ShowTabs(pages.ToArray());
            UpdateButtons();
        }

        // ------------------------------------------------------------------ right side: table

        private async void LoadTable(ExplorerDatabaseItem database, ExplorerObject obj)
        {
            ClearObject();
            _database = database;
            UpdateBanner();
            lblObjectTitle.Text = obj.FullName;
            lblObjectInfo.Text = "Reading " + obj.FullName + "...";
            TreeNode requested = _selectedNode;
            try
            {
                OperationResult<ExplorerTableInfo> result;
                using (BeginOperation(null, false))
                {
                    result = await _explorer.LoadTableAsync(database.Name, obj.Schema, obj.Name, _operation.Token);
                }

                if (IsDisposed || _selectedNode != requested)
                {
                    return;
                }

                if (!result.Succeeded)
                {
                    lblObjectInfo.Text = result.Message;
                    lblObjectInfo.ForeColor = AppTheme.Danger;
                    _status.SetStatus(result.Message, BadgeKind.Danger);
                    return;
                }

                ShowTable(result.Value);
                if (result.Value.CanViewData && _gate.Allows(AppPermission.ViewTableData))
                {
                    LoadPage(0);
                }
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception ex)
            {
                HandleUnexpected("Reading " + obj.FullName, ex);
            }
        }

        private void ShowTable(ExplorerTableInfo table)
        {
            _table = table;
            _details = table.Details;
            TableSchemaInfo schema = table.Table;
            lblObjectTitle.Text = table.FullName;
            var info = new StringBuilder();
            info.Append(schema.Columns.Count).Append(" column(s)");
            if (schema.RowCount.HasValue)
            {
                info.Append(", about ").Append(schema.RowCount.Value.ToString("N0", CultureInfo.CurrentCulture)).Append(" row(s)");
            }

            info.Append(". ").Append(table.KeyDescription ?? "No primary or unique key.");
            if (table.DataRefusal != null)
            {
                info.Append("  Rows: ").Append(table.DataRefusal);
            }
            else if (table.EditRefusal != null)
            {
                info.Append("  Read-only: ").Append(table.EditRefusal);
            }

            lblObjectInfo.Text = info.ToString();
            lblObjectInfo.ForeColor = table.IsProduction ? AppTheme.Danger : AppTheme.TextSecondary;

            SetupDataColumns(table);
            FillTableTabs(table);
            ShowTabs(tabData, tabColumns, tabKeys, tabForeignKeys, tabIndexes, tabConstraints, tabDependencies, tabProperties);
            ShowRowsText(table.DataRefusal ?? (_gate.Allows(AppPermission.ViewTableData) ? string.Empty : "Your role cannot view table data."), table.DataRefusal != null);
            UpdateButtons();
        }

        private void FillTableTabs(ExplorerTableInfo table)
        {
            TableSchemaInfo schema = table.Table;
            TableDefinition definition = table.Definition;

            // Columns
            var rows = new List<object[]>();
            foreach (TableColumnInfo column in schema.Columns)
            {
                TableDefinitionColumn detail = definition == null ? null : definition.Columns.FirstOrDefault(c => string.Equals(c.Name, column.Name, StringComparison.OrdinalIgnoreCase));
                var notes = new List<string>();
                if (column.IsIdentity)
                {
                    notes.Add(detail == null ? "identity" : "identity(" + detail.IdentitySeed + ", " + detail.IdentityIncrement + ")");
                }

                if (column.IsComputed)
                {
                    notes.Add("computed" + (detail != null && detail.ComputedDefinition != null ? " " + detail.ComputedDefinition + (detail.IsPersisted ? " persisted" : string.Empty) : string.Empty));
                }

                if (column.IsRowVersion)
                {
                    notes.Add("rowversion (detects concurrent changes)");
                }

                if (column.IsGeneratedAlways)
                {
                    notes.Add("generated always");
                }

                if (detail != null && detail.IsSparse)
                {
                    notes.Add("sparse");
                }

                if (detail != null && detail.IsRowGuidCol)
                {
                    notes.Add("ROWGUIDCOL");
                }

                rows.Add(new object[]
                {
                    column.Ordinal, column.Name, column.DisplayType, YesNo(column.IsNullable), column.IsPrimaryKey ? "PK" : string.Empty,
                    column.DefaultDefinition ?? string.Empty, column.CollationName ?? string.Empty, string.Join("; ", notes)
                });
            }

            FillGrid(dgvColumns, new[] { Col("#", 40), Col("Column", 0, 30), Col("Type", 130), Col("Nullable", 64), Col("Key", 44), Col("Default", 0, 18), Col("Collation", 0, 18), Col("Notes", 0, 34) }, rows);

            // Primary key
            rows = new List<object[]>();
            TableIndexDefinition primaryKey = definition == null ? null : definition.PrimaryKey;
            if (primaryKey != null)
            {
                int ordinal = 0;
                foreach (TableIndexColumn column in primaryKey.KeyColumns)
                {
                    TableColumnInfo info = schema.Find(column.Name);
                    rows.Add(new object[] { primaryKey.Name, ++ordinal, column.Name, info == null ? string.Empty : info.DisplayType, column.Descending ? "Descending" : "Ascending", primaryKey.IsClustered ? "Clustered" : "Nonclustered" });
                }
            }
            else
            {
                foreach (TableColumnInfo column in schema.PrimaryKey)
                {
                    rows.Add(new object[] { "(primary key)", rows.Count + 1, column.Name, column.DisplayType, string.Empty, string.Empty });
                }
            }

            if (rows.Count == 0)
            {
                rows.Add(new object[] { "(none)", string.Empty, string.Empty, string.Empty, string.Empty, table.KeyColumns.Count > 0 ? "Rows are identified by: " + table.KeyDescription : "Rows cannot be identified: the table is read-only here." });
            }

            FillGrid(dgvKeys, new[] { Col("Constraint", 0, 30), Col("#", 40), Col("Column", 0, 30), Col("Type", 120), Col("Order", 90), Col("Index", 0, 40) }, rows);

            // Foreign keys, both directions
            rows = new List<object[]>();
            if (definition != null)
            {
                foreach (TableForeignKeyDefinition fk in definition.ForeignKeys)
                {
                    rows.Add(new object[]
                    {
                        "References", fk.Name, string.Join(", ", fk.Columns), fk.ReferencedSchema + "." + fk.ReferencedTable, string.Join(", ", fk.ReferencedColumns),
                        Action(fk.DeleteAction), Action(fk.UpdateAction), fk.IsDisabled ? "Disabled" : "Enabled"
                    });
                }
            }

            if (table.Details != null)
            {
                foreach (ExplorerIncomingForeignKey fk in table.Details.IncomingForeignKeys)
                {
                    rows.Add(new object[]
                    {
                        "Referenced by", fk.Name, string.Join(", ", fk.ReferencedColumns), fk.ReferencingSchema + "." + fk.ReferencingTable, string.Join(", ", fk.Columns),
                        Action(fk.DeleteAction), Action(fk.UpdateAction), fk.IsDisabled ? "Disabled" : fk.IsNotTrusted ? "Not trusted" : "Enabled"
                    });
                }
            }

            FillGrid(dgvForeignKeys, new[] { Col("Direction", 100), Col("Name", 0, 26), Col("Columns", 0, 18), Col("Other table", 0, 22), Col("Other columns", 0, 18), Col("On delete", 84), Col("On update", 84), Col("State", 80) }, rows);

            // Indexes
            rows = new List<object[]>();
            if (definition != null)
            {
                foreach (TableIndexDefinition index in definition.Indexes)
                {
                    string kind = (index.IsClustered ? "Clustered" : "Nonclustered") + (index.IsUnique ? ", unique" : string.Empty)
                                  + (index.IsPrimaryKey ? " (primary key)" : index.IsUniqueConstraint ? " (unique constraint)" : string.Empty);
                    rows.Add(new object[]
                    {
                        index.Name, kind, string.Join(", ", index.KeyColumns.Select(c => c.Name + (c.Descending ? " DESC" : string.Empty))),
                        string.Join(", ", index.IncludedColumns), index.FilterDefinition ?? string.Empty, index.IsDisabled ? "Disabled" : "Enabled"
                    });
                }

                foreach (string skipped in definition.SkippedIndexes)
                {
                    rows.Add(new object[] { skipped, "(not shown: special index type)", string.Empty, string.Empty, string.Empty, string.Empty });
                }
            }

            FillGrid(dgvIndexes, new[] { Col("Name", 0, 26), Col("Type", 0, 24), Col("Key columns", 0, 22), Col("Included", 0, 14), Col("Filter", 0, 14), Col("State", 74) }, rows);

            // Constraints: check, default, unique; and the table's triggers
            rows = new List<object[]>();
            if (definition != null)
            {
                foreach (TableCheckDefinition check in definition.CheckConstraints)
                {
                    rows.Add(new object[] { "Check", check.Name, string.Empty, check.Definition, check.IsDisabled ? "Disabled" : "Enabled" });
                }

                foreach (TableDefinitionColumn column in definition.Columns.Where(c => c.DefaultDefinition != null))
                {
                    rows.Add(new object[] { "Default", column.DefaultName ?? string.Empty, column.Name, column.DefaultDefinition, "Enabled" });
                }

                foreach (TableIndexDefinition index in definition.Indexes.Where(i => i.IsConstraint))
                {
                    rows.Add(new object[] { index.IsPrimaryKey ? "Primary key" : "Unique", index.Name, string.Join(", ", index.KeyColumns.Select(c => c.Name)), string.Empty, index.IsDisabled ? "Disabled" : "Enabled" });
                }
            }
            else
            {
                foreach (TableColumnInfo column in schema.Columns.Where(c => c.DefaultDefinition != null))
                {
                    rows.Add(new object[] { "Default", string.Empty, column.Name, column.DefaultDefinition, string.Empty });
                }
            }

            if (table.Details != null)
            {
                foreach (ExplorerObject trigger in table.Details.Triggers)
                {
                    rows.Add(new object[] { "Trigger", trigger.Name, string.Empty, trigger.TypeDescription, trigger.IsDisabled ? "Disabled" : "Enabled" });
                }
            }

            FillGrid(dgvConstraints, new[] { Col("Type", 90), Col("Name", 0, 28), Col("Column(s)", 0, 20), Col("Definition", 0, 40), Col("State", 74) }, rows);

            FillDependencies(table.Details == null ? new List<ExplorerDependency>() : table.Details.Dependencies);
            var properties = table.Details == null ? new List<ExplorerProperty>() : table.Details.Properties.ToList();
            properties.Add(new ExplorerProperty("Editing", "Rows identified by", table.KeyDescription ?? "(no primary or unique key)"));
            properties.Add(new ExplorerProperty("Editing", "Concurrency check", table.RowVersionColumn != null ? "rowversion column " + table.RowVersionColumn.Name : "values as read"));
            properties.Add(new ExplorerProperty("Editing", "Rows can be changed", table.CanEdit ? "Yes, in edit mode" : "No: " + (table.DataRefusal ?? table.EditRefusal)));
            foreach (string note in table.EditNotes)
            {
                properties.Add(new ExplorerProperty("Editing", "Note", note));
            }

            if (definition == null)
            {
                properties.Add(new ExplorerProperty("Editing", "Note", "Indexes, constraints and foreign keys could not be read (permissions)."));
            }

            FillProperties(properties);
        }

        private void FillDependencies(IEnumerable<ExplorerDependency> dependencies)
        {
            FillGrid(dgvDependencies, new[] { Col("Direction", 110), Col("Object", 0, 40), Col("Type", 0, 20), Col("Via", 0, 20), Col("Found", 60) },
                dependencies.OrderBy(d => d.Direction).ThenBy(d => d.FullName, StringComparer.OrdinalIgnoreCase).Select(d => new object[]
                {
                    d.Direction == ExplorerDependencyDirection.References ? "Uses" : "Used by", d.FullName, d.ObjectType ?? string.Empty, d.Via ?? string.Empty, d.IsResolved ? "Yes" : "No"
                }));
        }

        private void FillProperties(IEnumerable<ExplorerProperty> properties)
        {
            FillGrid(dgvProperties, new[] { Col("Group", 120), Col("Property", 0, 35), Col("Value", 0, 65) },
                properties.Select(p => new object[] { p.Group, p.Name, p.Value ?? string.Empty }));
        }

        private static GridColumn Col(string header, int width, int fill = 0)
        {
            return new GridColumn { Header = header, Width = width, Fill = fill };
        }

        private static void FillGrid(DataGridView grid, IList<GridColumn> columns, IEnumerable<object[]> rows)
        {
            grid.SuspendLayout();
            try
            {
                grid.Rows.Clear();
                if (grid.Columns.Count != columns.Count || !grid.Columns.Cast<DataGridViewColumn>().Select(c => c.HeaderText).SequenceEqual(columns.Select(c => c.Header)))
                {
                    grid.Columns.Clear();
                    foreach (GridColumn column in columns)
                    {
                        var gridColumn = new DataGridViewTextBoxColumn
                        {
                            HeaderText = column.Header,
                            Name = "c" + grid.Columns.Count.ToString(CultureInfo.InvariantCulture),
                            SortMode = DataGridViewColumnSortMode.Automatic,
                            ReadOnly = true
                        };
                        if (column.Fill > 0)
                        {
                            gridColumn.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
                            gridColumn.FillWeight = column.Fill;
                            gridColumn.MinimumWidth = UiScale.Px(60);
                        }
                        else
                        {
                            gridColumn.Width = UiScale.Px(column.Width);
                        }

                        grid.Columns.Add(gridColumn);
                    }
                }

                foreach (object[] row in rows)
                {
                    grid.Rows.Add(row);
                }
            }
            finally
            {
                grid.ResumeLayout();
            }
        }

        private static string Action(string action)
        {
            return string.IsNullOrEmpty(action) ? "No action" : action.Replace('_', ' ').ToLowerInvariant();
        }

        private static string YesNo(bool value)
        {
            return value ? "Yes" : "No";
        }

        private static string KindText(ExplorerObjectKind kind, bool plural)
        {
            switch (kind)
            {
                case ExplorerObjectKind.Table: return plural ? "Tables" : "Table";
                case ExplorerObjectKind.View: return plural ? "Views" : "View";
                case ExplorerObjectKind.Procedure: return plural ? "Stored procedures" : "Stored procedure";
                case ExplorerObjectKind.Function: return plural ? "Functions" : "Function";
                case ExplorerObjectKind.Trigger: return plural ? "Triggers" : "Trigger";
                default: return plural ? "Database triggers" : "Database trigger";
            }
        }

        private void TabObject_Selecting(object sender, TabControlCancelEventArgs e)
        {
            if (e.TabPage == tabData && _table != null && !_dataLoaded && _table.CanViewData && _gate.Allows(AppPermission.ViewTableData) && !_isBusy)
            {
                LoadPage(0);
            }
        }

        private void OpenDataTab()
        {
            if (_table != null && tabObject.TabPages.Contains(tabData))
            {
                tabObject.SelectedTab = tabData;
                dgvData.Focus();
            }
        }

        // ------------------------------------------------------------------ data: columns and pages

        private void SetupDataColumns(ExplorerTableInfo table)
        {
            dgvData.RowCount = 0;
            dgvData.Columns.Clear();
            var keys = new HashSet<string>(table.KeyColumns.Select(k => k.Name), StringComparer.OrdinalIgnoreCase);
            foreach (TableColumnInfo column in table.Table.Columns)
            {
                var gridColumn = new DataGridViewTextBoxColumn
                {
                    HeaderText = column.Name,
                    Name = "d" + dgvData.Columns.Count.ToString(CultureInfo.InvariantCulture),
                    SortMode = DataGridViewColumnSortMode.Programmatic,
                    ToolTipText = column.Name + " (" + column.DisplayType + (column.IsNullable ? ", NULL" : ", NOT NULL")
                                  + (keys.Contains(column.Name) ? ", key" : string.Empty)
                                  + (column.NotImportableReason != null ? ", " + column.NotImportableReason : column.IsIdentity ? ", identity" : string.Empty) + ")",
                    Width = UiScale.Px(WidthFor(column)),
                    MaxInputLength = 1 << 20
                };
                if (keys.Contains(column.Name))
                {
                    gridColumn.HeaderCell.Style.Font = AppTheme.SmallBoldFont;
                }

                if (IsNumeric(column))
                {
                    gridColumn.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
                }

                dgvData.Columns.Add(gridColumn);
            }

            colFilterColumn.Items.Clear();
            colFilterColumn.Items.AddRange(table.Table.Columns.Select(c => (object)c.Name).ToArray());
            UpdateSortGlyphs();
        }

        private static int WidthFor(TableColumnInfo column)
        {
            switch (column.TypeName)
            {
                case "bit":
                case "tinyint":
                case "smallint":
                    return 70;
                case "int":
                case "bigint":
                case "real":
                case "float":
                    return 90;
                case "date":
                case "time":
                    return 100;
                case "datetime":
                case "datetime2":
                case "smalldatetime":
                case "datetimeoffset":
                    return 170;
                case "uniqueidentifier":
                    return 260;
                default:
                    return column.MaxLength > 0 && column.MaxLength <= 20 ? 110 : 160;
            }
        }

        private static bool IsNumeric(TableColumnInfo column)
        {
            switch (column.TypeName)
            {
                case "tinyint":
                case "smallint":
                case "int":
                case "bigint":
                case "decimal":
                case "numeric":
                case "money":
                case "smallmoney":
                case "real":
                case "float":
                    return true;
                default:
                    return false;
            }
        }

        private int PageSize()
        {
            var item = cboPageSize.SelectedItem as ComboItem<int>;
            return item == null ? TableDataPage.DefaultPageSize : item.Value;
        }

        private async void LoadPage(long offset)
        {
            ExplorerTableInfo table = _table;
            if (table == null || _isSaving)
            {
                return;
            }

            CancelPage();
            var request = new TableDataRequest
            {
                Table = table,
                SearchText = _search,
                Filters = _filters.Select(f => f.Clone()).ToList(),
                MatchAllFilters = _matchAll,
                Sort = _sort.Select(s => s.Clone()).ToList(),
                Offset = Math.Max(0, offset),
                PageSize = PageSize(),
                CountRows = true
            };
            try
            {
                OperationResult<TableDataPage> result;
                using (BeginOperation("Reading rows of " + table.FullName + "..."))
                {
                    result = await _explorer.ReadPageAsync(request, _operation.Token);
                }

                if (IsDisposed || _table != table)
                {
                    return;
                }

                _dataLoaded = true;
                if (!result.Succeeded)
                {
                    ShowRowsText(result.Message, true);
                    _status.SetStatus(result.Message, BadgeKind.Danger);
                    return;
                }

                ShowPage(result.Value);
                if (!string.IsNullOrEmpty(result.Message))
                {
                    _status.SetStatus(result.Message, BadgeKind.Warning);
                }
                else
                {
                    _status.SetStatus(lblRows.Text);
                }
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception ex)
            {
                HandleUnexpected("Reading rows", ex);
            }
        }

        private void ShowPage(TableDataPage page)
        {
            _page = page;
            _rows.Clear();
            for (int i = 0; i < page.Rows.Count; i++)
            {
                object[] values = page.Rows[i];
                bool[] truncated = i < page.TruncatedCells.Count && page.TruncatedCells[i] != null ? page.TruncatedCells[i] : new bool[values.Length];
                _rows.Add(new GridRow(values, truncated, page.Offset + i + 1));
            }

            dgvData.RowCount = 0;
            dgvData.RowCount = _rows.Count;
            dgvData.Invalidate();

            long first = page.Offset + 1;
            long last = page.Offset + page.Rows.Count;
            string text;
            if (page.Rows.Count == 0)
            {
                text = page.Offset > 0 ? "No rows on this page. Go back with |< or <." : _search != null || _filters.Count > 0 ? "No rows match the search and filters." : "The table has no rows.";
            }
            else
            {
                text = "Rows " + first.ToString("N0", CultureInfo.CurrentCulture) + "-" + last.ToString("N0", CultureInfo.CurrentCulture);
                if (page.TotalRows.HasValue)
                {
                    text += " of " + (page.TotalRowsIsEstimate ? "about " : string.Empty) + page.TotalRows.Value.ToString("N0", CultureInfo.CurrentCulture);
                }
                else if (page.HasMoreRows)
                {
                    text += " (more follow)";
                }
            }

            if (_search != null || _filters.Count > 0)
            {
                text += "  (searched/filtered)";
            }

            text += "  " + ((long)page.Elapsed.TotalMilliseconds).ToString("N0", CultureInfo.CurrentCulture) + " ms.";
            if (!string.IsNullOrEmpty(page.CountNote))
            {
                text += " " + page.CountNote;
            }

            int truncatedCells = page.TruncatedCells.Sum(r => r == null ? 0 : r.Count(t => t));
            if (truncatedCells > 0)
            {
                text += " " + truncatedCells + " long value(s) show only their first " + TableDataPage.MaxCellLength.ToString("N0", CultureInfo.CurrentCulture) + " characters.";
            }

            ShowRowsText(text, false);
            UpdateButtons();
        }

        private void ShowRowsText(string text, bool error)
        {
            lblRows.Text = text ?? string.Empty;
            lblRows.ForeColor = error ? AppTheme.Danger : AppTheme.TextSecondary;
            toolTip.SetToolTip(lblRows, lblRows.Text);
        }

        private void GoToPage(long offset)
        {
            if (_table == null || _isBusy || !ConfirmDiscard("go to another page"))
            {
                return;
            }

            DiscardEdits();
            LoadPage(offset);
        }

        private void BtnFirst_Click(object sender, EventArgs e)
        {
            GoToPage(0);
        }

        private void BtnPrevious_Click(object sender, EventArgs e)
        {
            if (_page != null)
            {
                GoToPage(Math.Max(0, _page.Offset - PageSize()));
            }
        }

        private void BtnNext_Click(object sender, EventArgs e)
        {
            if (_page != null && _page.HasMoreRows)
            {
                GoToPage(_page.Offset + _page.Rows.Count);
            }
        }

        private void BtnLast_Click(object sender, EventArgs e)
        {
            if (_page != null && _page.TotalRows.HasValue && _page.TotalRows.Value > 0)
            {
                long size = PageSize();
                GoToPage((_page.TotalRows.Value - 1) / size * size);
            }
        }

        private void CboPageSize_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (_suppressEvents || _table == null || !_dataLoaded)
            {
                return;
            }

            GoToPage(_page == null ? 0 : _page.Offset / PageSize() * PageSize());
        }

        private void BtnReload_Click(object sender, EventArgs e)
        {
            GoToPage(_page == null ? 0 : _page.Offset);
        }

        // ------------------------------------------------------------------ data: search, filters, sorting

        private void TxtSearch_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                ApplySearch();
            }
        }

        private void BtnSearch_Click(object sender, EventArgs e)
        {
            ApplySearch();
        }

        private void ApplySearch()
        {
            if (_table == null || _isBusy || !ConfirmDiscard("search"))
            {
                return;
            }

            DiscardEdits();
            _search = txtSearch.Text.Length == 0 ? null : txtSearch.Text;
            LoadPage(0);
        }

        private void BtnFilters_Click(object sender, EventArgs e)
        {
            ShowFilters(!_filtersVisible);
        }

        private void ShowFilters(bool visible)
        {
            _filtersVisible = visible;
            tlpFilters.Visible = visible;
            tlpData.RowStyles[2].Height = visible ? 150 : 0;
            btnFilters.Text = visible ? "Hide &filters" : "&Filters" + (_filters.Count > 0 ? " (" + _filters.Count + ")" : string.Empty);
        }

        private void BtnApplyFilters_Click(object sender, EventArgs e)
        {
            if (_table == null || _isBusy)
            {
                return;
            }

            dgvFilters.EndEdit();
            var filters = new List<ExportFilter>();
            foreach (DataGridViewRow row in dgvFilters.Rows)
            {
                if (row.IsNewRow)
                {
                    continue;
                }

                string column = row.Cells[colFilterColumn.Index].Value as string;
                string op = row.Cells[colFilterOperator.Index].Value as string;
                if (string.IsNullOrEmpty(column) && string.IsNullOrEmpty(op))
                {
                    continue;
                }

                if (string.IsNullOrEmpty(column) || string.IsNullOrEmpty(op))
                {
                    _dialogs.ShowWarning("Filters", "Choose both the column and the operator of filter " + (row.Index + 1) + ".");
                    return;
                }

                ExportFilterOperator value = Operators.First(o => ExportFilter.Describe(o) == op);
                filters.Add(new ExportFilter
                {
                    Column = column,
                    Operator = value,
                    Value = ExportFilter.TakesNoValue(value) ? null : Convert.ToString(row.Cells[colFilterValue.Index].Value, CultureInfo.InvariantCulture) ?? string.Empty,
                    Value2 = value == ExportFilterOperator.Between ? Convert.ToString(row.Cells[colFilterValue2.Index].Value, CultureInfo.InvariantCulture) ?? string.Empty : null
                });
            }

            if (!ConfirmDiscard("filter"))
            {
                return;
            }

            DiscardEdits();
            _filters.Clear();
            _filters.AddRange(filters);
            var match = cboMatch.SelectedItem as ComboItem<bool>;
            _matchAll = match == null || match.Value;
            ShowFilters(_filtersVisible);
            LoadPage(0);
        }

        private void BtnClearFilters_Click(object sender, EventArgs e)
        {
            if (_table == null || _isBusy || !ConfirmDiscard("clear the filters"))
            {
                return;
            }

            DiscardEdits();
            dgvFilters.Rows.Clear();
            _filters.Clear();
            _search = null;
            txtSearch.Text = string.Empty;
            ShowFilters(_filtersVisible);
            LoadPage(0);
        }

        private void DgvFilters_CurrentCellDirtyStateChanged(object sender, EventArgs e)
        {
            if (dgvFilters.IsCurrentCellDirty && dgvFilters.CurrentCell is DataGridViewComboBoxCell)
            {
                dgvFilters.CommitEdit(DataGridViewDataErrorContexts.Commit);
            }
        }

        private void DgvFilters_DataError(object sender, DataGridViewDataErrorEventArgs e)
        {
            e.ThrowException = false;
        }

        private void DgvFilters_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter && e.Control)
            {
                e.Handled = true;
                BtnApplyFilters_Click(sender, EventArgs.Empty);
            }
        }

        private void DgvData_ColumnHeaderMouseClick(object sender, DataGridViewCellMouseEventArgs e)
        {
            if (_table == null || e.Button != MouseButtons.Left || e.ColumnIndex < 0 || _isBusy)
            {
                return;
            }

            if (!ConfirmDiscard("sort"))
            {
                return;
            }

            DiscardEdits();
            string column = _table.Table.Columns[e.ColumnIndex].Name;
            ExportSort existing = _sort.FirstOrDefault(s => string.Equals(s.Column, column, StringComparison.OrdinalIgnoreCase));
            if ((ModifierKeys & Keys.Shift) == Keys.Shift)
            {
                if (existing == null)
                {
                    _sort.Add(new ExportSort { Column = column });
                }
                else if (!existing.Descending)
                {
                    existing.Descending = true;
                }
                else
                {
                    _sort.Remove(existing);
                }
            }
            else
            {
                bool descending = existing != null && _sort.Count == 1 && !existing.Descending;
                _sort.Clear();
                _sort.Add(new ExportSort { Column = column, Descending = descending });
            }

            UpdateSortGlyphs();
            LoadPage(0);
        }

        private void UpdateSortGlyphs()
        {
            foreach (DataGridViewColumn column in dgvData.Columns)
            {
                ExportSort sort = _table == null ? null : _sort.FirstOrDefault(s => string.Equals(s.Column, _table.Table.Columns[column.Index].Name, StringComparison.OrdinalIgnoreCase));
                column.HeaderCell.SortGlyphDirection = sort == null ? SortOrder.None : sort.Descending ? SortOrder.Descending : SortOrder.Ascending;
            }

            lblSortInfo.Text = _sort.Count == 0
                ? "Sorted by the key"
                : "Sorted by " + string.Join(", ", _sort.Select(s => s.Column + (s.Descending ? " (desc)" : string.Empty)));
        }

        // ------------------------------------------------------------------ data: grid (virtual mode)

        private TableColumnInfo ColumnAt(int index)
        {
            return _table == null || index < 0 || index >= _table.Table.Columns.Count ? null : _table.Table.Columns[index];
        }

        private GridRow RowAt(int index)
        {
            return index >= 0 && index < _rows.Count ? _rows[index] : null;
        }

        private void DgvData_CellValueNeeded(object sender, DataGridViewCellValueEventArgs e)
        {
            GridRow row = RowAt(e.RowIndex);
            TableColumnInfo column = ColumnAt(e.ColumnIndex);
            if (row == null || column == null)
            {
                return;
            }

            int c = e.ColumnIndex;
            if (row.Texts[c] != null)
            {
                e.Value = row.Texts[c];
                return;
            }

            object value = row.Values[c];
            if (row.State == RowState.New && !row.Changed[c])
            {
                e.Value = HasServerValue(column) ? "(default)" : "NULL";
                return;
            }

            if (value == null || value is DBNull)
            {
                e.Value = "NULL";
                return;
            }

            string text = _explorer.CellText(value, column) ?? string.Empty;
            e.Value = row.Truncated[c] && !row.Changed[c] ? text + "..." : text;
        }

        private static bool HasServerValue(TableColumnInfo column)
        {
            return column.HasDefault || column.IsIdentity || column.IsComputed || column.IsRowVersion || column.IsGeneratedAlways;
        }

        private void DgvData_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            GridRow row = RowAt(e.RowIndex);
            if (row == null || e.ColumnIndex < 0)
            {
                return;
            }

            int c = e.ColumnIndex;
            if (row.Errors[c] != null)
            {
                e.CellStyle.BackColor = ErrorBack;
            }
            else if (row.State == RowState.Deleted)
            {
                e.CellStyle.BackColor = DeletedBack;
                e.CellStyle.ForeColor = AppTheme.TextMuted;
                e.CellStyle.Font = _strikeFont;
                return;
            }
            else if (row.State == RowState.New)
            {
                e.CellStyle.BackColor = NewBack;
            }
            else if (row.Changed[c])
            {
                e.CellStyle.BackColor = ModifiedBack;
            }

            bool isNull = row.Texts[c] == null && (row.Values[c] == null || row.Values[c] is DBNull || (row.State == RowState.New && !row.Changed[c]));
            if (isNull)
            {
                e.CellStyle.ForeColor = AppTheme.TextMuted;
                e.CellStyle.Font = _italicFont;
            }
            else if (row.Truncated[c] && !row.Changed[c])
            {
                e.CellStyle.ForeColor = AppTheme.TextSecondary;
            }
        }

        private void DgvData_CellErrorTextNeeded(object sender, DataGridViewCellErrorTextNeededEventArgs e)
        {
            GridRow row = RowAt(e.RowIndex);
            if (row != null && e.ColumnIndex >= 0)
            {
                e.ErrorText = row.Errors[e.ColumnIndex] ?? string.Empty;
            }
        }

        private void DgvData_CellToolTipTextNeeded(object sender, DataGridViewCellToolTipTextNeededEventArgs e)
        {
            GridRow row = RowAt(e.RowIndex);
            TableColumnInfo column = ColumnAt(e.ColumnIndex);
            if (row == null || column == null)
            {
                return;
            }

            int c = e.ColumnIndex;
            if (row.Errors[c] != null)
            {
                e.ToolTipText = row.Errors[c];
            }
            else if (_editMode)
            {
                string reason = _explorer.ReadOnlyReason(_table, column, row.State == RowState.New, row.Truncated[c] && !row.Changed[c]);
                e.ToolTipText = reason ?? (row.Changed[c] ? "Changed (not saved yet)" : null);
            }
            else if (row.Truncated[c])
            {
                e.ToolTipText = "Only the first " + TableDataPage.MaxCellLength.ToString("N0", CultureInfo.CurrentCulture) + " characters are loaded.";
            }
        }

        private void DgvData_RowPostPaint(object sender, DataGridViewRowPostPaintEventArgs e)
        {
            GridRow row = RowAt(e.RowIndex);
            if (row == null)
            {
                return;
            }

            string text = row.State == RowState.New ? "new" : row.Number.ToString("N0", CultureInfo.CurrentCulture);
            Color color = row.State == RowState.Deleted ? AppTheme.Danger : row.State == RowState.New ? AppTheme.Success : row.State == RowState.Modified ? AppTheme.Warning : AppTheme.TextMuted;
            var bounds = new Rectangle(e.RowBounds.Left, e.RowBounds.Top, dgvData.RowHeadersWidth - UiScale.Px(6), e.RowBounds.Height);
            TextRenderer.DrawText(e.Graphics, text, AppTheme.SmallFont, bounds, color, TextFormatFlags.Right | TextFormatFlags.VerticalCenter);
        }

        private void DgvData_CellBeginEdit(object sender, DataGridViewCellCancelEventArgs e)
        {
            GridRow row = RowAt(e.RowIndex);
            TableColumnInfo column = ColumnAt(e.ColumnIndex);
            if (!_editMode || row == null || column == null || _isBusy)
            {
                e.Cancel = true;
                return;
            }

            if (row.State == RowState.Deleted)
            {
                e.Cancel = true;
                _status.SetStatus("The row is marked for deletion. Choose Delete rows again to keep it.", BadgeKind.Warning);
                return;
            }

            string reason = _explorer.ReadOnlyReason(_table, column, row.State == RowState.New, row.Truncated[e.ColumnIndex] && !row.Changed[e.ColumnIndex]);
            if (reason != null)
            {
                e.Cancel = true;
                _status.SetStatus(column.Name + ": " + reason, BadgeKind.Warning);
            }
        }

        private void DgvData_EditingControlShowing(object sender, DataGridViewEditingControlShowingEventArgs e)
        {
            GridRow row = RowAt(dgvData.CurrentCell == null ? -1 : dgvData.CurrentCell.RowIndex);
            if (row == null)
            {
                return;
            }

            int c = dgvData.CurrentCell.ColumnIndex;
            bool showsPlaceholder = row.Texts[c] == null && (row.Values[c] == null || row.Values[c] is DBNull || (row.State == RowState.New && !row.Changed[c]));
            var box = e.Control as TextBox;
            if (box != null && showsPlaceholder)
            {
                box.Text = string.Empty;
            }
        }

        private void DgvData_CellParsing(object sender, DataGridViewCellParsingEventArgs e)
        {
            // Keep the typed text as it is: an empty cell is an empty value, NULL is set with Ctrl+0.
            e.Value = e.Value == null ? string.Empty : Convert.ToString(e.Value, CultureInfo.InvariantCulture);
            e.ParsingApplied = true;
        }

        private void DgvData_CellValuePushed(object sender, DataGridViewCellValueEventArgs e)
        {
            GridRow row = RowAt(e.RowIndex);
            TableColumnInfo column = ColumnAt(e.ColumnIndex);
            if (row == null || column == null || !_editMode)
            {
                return;
            }

            string text = e.Value as string ?? string.Empty;
            if (!row.Changed[e.ColumnIndex] && row.Texts[e.ColumnIndex] == null && row.State != RowState.New)
            {
                // Unchanged cell confirmed without typing: nothing to do.
                string current = row.Values[e.ColumnIndex] == null || row.Values[e.ColumnIndex] is DBNull ? null : _explorer.CellText(row.Values[e.ColumnIndex], column);
                if (current != null && string.Equals(current, text, StringComparison.Ordinal))
                {
                    return;
                }
            }

            ApplyText(row, e.ColumnIndex, text);
        }

        private void ApplyText(GridRow row, int c, string text)
        {
            TableColumnInfo column = ColumnAt(c);
            CellValidation check = _explorer.ValidateCell(column, text);
            if (!check.IsValid)
            {
                row.Texts[c] = text;
                row.Errors[c] = check.Error;
                _status.SetStatus(check.Error, BadgeKind.Danger);
            }
            else
            {
                row.Texts[c] = null;
                row.Errors[c] = null;
                SetValue(row, c, check.Value);
                if (check.Warning != null)
                {
                    _status.SetStatus(column.Name + ": " + check.Warning, BadgeKind.Warning);
                }
            }

            UpdateRowState(row);
            dgvData.InvalidateRow(_rows.IndexOf(row));
            UpdateButtons();
        }

        private void SetValue(GridRow row, int c, object value)
        {
            row.Values[c] = value;
            row.Changed[c] = row.State == RowState.New || !SameValue(row.Original[c], value, ColumnAt(c));
        }

        private bool SameValue(object original, object value, TableColumnInfo column)
        {
            bool originalNull = original == null || original is DBNull;
            bool valueNull = value == null || value is DBNull;
            if (originalNull || valueNull)
            {
                return originalNull && valueNull;
            }

            return string.Equals(_explorer.CellText(original, column), _explorer.CellText(value, column), StringComparison.Ordinal);
        }

        private static void UpdateRowState(GridRow row)
        {
            if (row.State == RowState.New || row.State == RowState.Deleted)
            {
                return;
            }

            row.State = row.Changed.Any(x => x) || row.Errors.Any(x => x != null) ? RowState.Modified : RowState.Unchanged;
        }

        private void DgvData_DataError(object sender, DataGridViewDataErrorEventArgs e)
        {
            e.ThrowException = false;
        }

        private void DgvData_SelectionChanged(object sender, EventArgs e)
        {
            UpdateButtons();
        }

        private void DgvData_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Control && e.KeyCode == Keys.C)
            {
                CopySelection(e.Shift);
                e.Handled = true;
            }
            else if (e.Control && (e.KeyCode == Keys.D0 || e.KeyCode == Keys.NumPad0))
            {
                SetSelectedNull();
                e.Handled = e.SuppressKeyPress = true;
            }
            else if (e.KeyCode == Keys.Delete && _editMode)
            {
                DeleteSelectedRows();
                e.Handled = true;
            }
        }

        // ------------------------------------------------------------------ data: edit mode

        private void ChkEditMode_CheckedChanged(object sender, EventArgs e)
        {
            if (_suppressEvents)
            {
                return;
            }

            bool on = chkEditMode.Checked;
            if (on)
            {
                string refusal = _table == null ? "Select a table."
                    : !_gate.Allows(AppPermission.EditTableData) ? "Your role cannot change table data."
                    : !_table.CanEdit ? (_table.DataRefusal ?? _table.EditRefusal)
                    : !_dataLoaded ? "The rows have not been read yet."
                    : null;
                if (refusal != null)
                {
                    SetEditCheck(false);
                    _dialogs.ShowWarning("Edit mode", refusal);
                    return;
                }
            }
            else if (!ConfirmDiscard("leave edit mode"))
            {
                SetEditCheck(true);
                return;
            }
            else
            {
                DiscardEdits();
            }

            _editMode = on;
            dgvData.ReadOnly = !on;
            ShowEditModeState();
            if (on)
            {
                _status.SetStatus(_table.IsProduction
                    ? "Edit mode on a PRODUCTION table: saving needs the DBA role, the production policy and the typed database name" + (_table.EditNotes.Count > 0 ? ". " + _table.EditNotes[0] : ".")
                    : "Edit mode: type in a cell to change it (Ctrl+0 for NULL). Changes are highlighted and saved only with Save changes.",
                    _table.IsProduction ? BadgeKind.Danger : BadgeKind.Info);
            }

            UpdateButtons();
        }

        /// <summary>The toggle button shows clearly whether rows can be changed.</summary>
        private void ShowEditModeState()
        {
            chkEditMode.Text = _editMode ? "&Editing: ON" : "&Edit mode";
            chkEditMode.BackColor = _editMode ? EditOnBack : AppTheme.Surface;
            chkEditMode.ForeColor = _editMode ? EditOnFore : AppTheme.TextPrimary;
            chkEditMode.Font = _editMode ? AppTheme.SemiboldFont : AppTheme.BaseFont;
            chkEditMode.FlatAppearance.BorderColor = _editMode ? AppTheme.Warning : AppTheme.Border;
        }

        private void SetEditCheck(bool value)
        {
            _suppressEvents = true;
            try
            {
                chkEditMode.Checked = value;
            }
            finally
            {
                _suppressEvents = false;
            }
        }

        private void BtnAddRow_Click(object sender, EventArgs e)
        {
            if (!_editMode || _table == null)
            {
                return;
            }

            int count = _table.Table.Columns.Count;
            var row = new GridRow(new object[count], new bool[count], (_page == null ? 0 : _page.Offset) + _rows.Count + 1) { State = RowState.New };
            _rows.Add(row);
            dgvData.RowCount = _rows.Count;
            int columnIndex = 0;
            for (int i = 0; i < count; i++)
            {
                if (_explorer.ReadOnlyReason(_table, _table.Table.Columns[i], true, false) == null)
                {
                    columnIndex = i;
                    break;
                }
            }

            dgvData.ClearSelection();
            if (dgvData.ColumnCount > 0)
            {
                dgvData.CurrentCell = dgvData.Rows[_rows.Count - 1].Cells[columnIndex];
            }

            dgvData.Focus();
            UpdateButtons();
        }

        private void BtnDeleteRows_Click(object sender, EventArgs e)
        {
            DeleteSelectedRows();
        }

        private void DeleteSelectedRows()
        {
            if (!_editMode || _isBusy)
            {
                return;
            }

            List<int> indexes = SelectedRowIndexes();
            if (indexes.Count == 0)
            {
                return;
            }

            List<GridRow> rows = indexes.Select(i => _rows[i]).ToList();
            bool undelete = rows.Where(r => r.State != RowState.New).All(r => r.State == RowState.Deleted) && rows.Any(r => r.State == RowState.Deleted);
            foreach (GridRow row in rows)
            {
                if (row.State == RowState.New)
                {
                    _rows.Remove(row);
                }
                else if (undelete)
                {
                    row.State = RowState.Unchanged;
                    UpdateRowState(row);
                }
                else
                {
                    row.State = RowState.Deleted;
                }
            }

            dgvData.RowCount = _rows.Count;
            dgvData.Invalidate();
            int deleted = _rows.Count(r => r.State == RowState.Deleted);
            _status.SetStatus(deleted == 0 ? "No rows are marked for deletion." : deleted + " row(s) marked for deletion (not saved yet).", deleted == 0 ? BadgeKind.Neutral : BadgeKind.Warning);
            UpdateButtons();
        }

        private void BtnSetNull_Click(object sender, EventArgs e)
        {
            SetSelectedNull();
        }

        private void SetSelectedNull()
        {
            if (!_editMode || _isBusy)
            {
                return;
            }

            if (dgvData.IsCurrentCellInEditMode)
            {
                dgvData.CancelEdit();
                dgvData.EndEdit();
            }

            var problems = new List<string>();
            foreach (DataGridViewCell cell in dgvData.SelectedCells)
            {
                GridRow row = RowAt(cell.RowIndex);
                TableColumnInfo column = ColumnAt(cell.ColumnIndex);
                if (row == null || column == null || row.State == RowState.Deleted)
                {
                    continue;
                }

                int c = cell.ColumnIndex;
                string reason = _explorer.ReadOnlyReason(_table, column, row.State == RowState.New, row.Truncated[c] && !row.Changed[c]);
                CellValidation check = reason == null ? _explorer.ValidateCell(column, null) : null;
                if (reason != null || !check.IsValid)
                {
                    problems.Add(column.Name + ": " + (reason ?? check.Error));
                    continue;
                }

                row.Texts[c] = null;
                row.Errors[c] = null;
                SetValue(row, c, null);
                UpdateRowState(row);
            }

            dgvData.Invalidate();
            if (problems.Count > 0)
            {
                _status.SetStatus(string.Join("  ", problems.Distinct().Take(3)), BadgeKind.Warning);
            }

            UpdateButtons();
        }

        private void BtnDiscard_Click(object sender, EventArgs e)
        {
            if (!HasPendingEdits() || _dialogs.Confirm("Discard changes", "Discard all changes to " + _table.FullName + " that have not been saved?"))
            {
                DiscardEdits();
                _status.SetStatus("Changes discarded.");
            }
        }

        private bool HasPendingEdits()
        {
            return _table != null && _rows.Any(r => r.State != RowState.Unchanged);
        }

        /// <summary>Asks before pending edits are lost; true when there are none or the user agrees to discard them.</summary>
        private bool ConfirmDiscard(string action)
        {
            if (!HasPendingEdits())
            {
                return true;
            }

            int count = _rows.Count(r => r.State != RowState.Unchanged);
            return _dialogs.Confirm("Unsaved changes", count + " row(s) of " + _table.FullName + " have changes that are not saved.\r\n\r\nDiscard them and " + action + "?");
        }

        /// <summary>Restores the rows as read (removes new rows, clears changes and deletion marks).</summary>
        private void DiscardEdits()
        {
            if (!HasPendingEdits())
            {
                return;
            }

            _rows.RemoveAll(r => r.State == RowState.New);
            foreach (GridRow row in _rows)
            {
                Array.Copy(row.Original, row.Values, row.Values.Length);
                Array.Clear(row.Changed, 0, row.Changed.Length);
                Array.Clear(row.Texts, 0, row.Texts.Length);
                Array.Clear(row.Errors, 0, row.Errors.Length);
                row.State = RowState.Unchanged;
            }

            dgvData.CancelEdit();
            dgvData.RowCount = _rows.Count;
            dgvData.Invalidate();
            UpdateButtons();
        }

        // ------------------------------------------------------------------ data: save

        private async void BtnSave_Click(object sender, EventArgs e)
        {
            ExplorerTableInfo table = _table;
            if (table == null || !_editMode || _isBusy)
            {
                return;
            }

            if (dgvData.IsCurrentCellInEditMode && !dgvData.EndEdit())
            {
                return;
            }

            var errors = new List<string>();
            var request = new TableSaveRequest { Table = table };
            foreach (GridRow row in _rows)
            {
                if (row.State == RowState.Unchanged)
                {
                    continue;
                }

                if (row.State != RowState.Deleted)
                {
                    for (int c = 0; c < row.Errors.Length; c++)
                    {
                        if (row.Errors[c] != null)
                        {
                            errors.Add("Row " + RowLabel(row) + ": " + row.Errors[c]);
                        }
                    }
                }

                if (row.State == RowState.Modified && !row.Changed.Any(x => x))
                {
                    continue;
                }

                request.Rows.Add(new TableRowEdit
                {
                    Kind = row.State == RowState.New ? TableRowEditKind.Insert : row.State == RowState.Deleted ? TableRowEditKind.Delete : TableRowEditKind.Update,
                    RowNumber = row.Number,
                    OriginalValues = row.State == RowState.New ? null : (object[])row.Original.Clone(),
                    OriginalTruncated = row.State == RowState.New ? null : (bool[])row.Truncated.Clone(),
                    Values = row.State == RowState.Deleted ? null : (object[])row.Values.Clone(),
                    Changed = row.State == RowState.Deleted ? null : (bool[])row.Changed.Clone()
                });
            }

            if (errors.Count > 0)
            {
                _dialogs.ShowWarning("Save changes", "Correct the highlighted cells first:\r\n\r\n" + string.Join("\r\n", errors.Take(12)) + (errors.Count > 12 ? "\r\n..." : string.Empty));
                return;
            }

            if (request.Rows.Count == 0)
            {
                _status.SetStatus("There are no changes to save.");
                return;
            }

            try
            {
                TableSavePlan plan;
                using (BeginOperation("Checking the changes to " + table.FullName + "..."))
                {
                    plan = await _explorer.PlanSaveAsync(request, _operation.Token);
                }

                if (IsDisposed || _table != table)
                {
                    return;
                }

                if (!plan.CanSave)
                {
                    _dialogs.ShowWarning("Save changes", "The changes cannot be saved:\r\n\r\n" + string.Join("\r\n", plan.BlockingErrors.Take(15)) + (plan.BlockingErrors.Count > 15 ? "\r\n..." : string.Empty));
                    _status.SetStatus("Not saved: " + plan.BlockingErrors.FirstOrDefault(), BadgeKind.Warning);
                    return;
                }

                string confirmation = null;
                if (plan.NeedsConfirmation)
                {
                    confirmation = TableSaveConfirmDialog.Ask(this, plan);
                    if (confirmation == null)
                    {
                        _status.SetStatus("Not saved: the confirmation was cancelled. Your changes are still pending.");
                        return;
                    }
                }

                TableSaveResult result;
                _isSaving = true;
                try
                {
                    var progress = new Progress<string>(message => _status.SetStatus(message));
                    using (BeginOperation("Saving " + plan.Total + " change(s) to " + table.FullName + "..."))
                    {
                        result = await _explorer.SaveAsync(plan, confirmation, progress, _operation.Token);
                    }
                }
                finally
                {
                    _isSaving = false;
                }

                if (IsDisposed)
                {
                    return;
                }

                ShowSaveResult(table, result);
            }
            catch (OperationCanceledException)
            {
                _status.SetStatus("Saving was cancelled. Nothing was changed.", BadgeKind.Warning);
            }
            catch (Exception ex)
            {
                HandleUnexpected("Saving the changes", ex);
            }
        }

        private void ShowSaveResult(ExplorerTableInfo table, TableSaveResult result)
        {
            switch (result.Status)
            {
                case TableSaveStatus.Succeeded:
                    _status.SetStatus(result.Message + (result.HistoryError != null ? " (The history entry could not be written: " + result.HistoryError + ")" : string.Empty),
                        result.HistoryError == null ? BadgeKind.Success : BadgeKind.Warning);
                    _rows.Clear();
                    dgvData.RowCount = 0;
                    LoadPage(_page == null ? 0 : _page.Offset);
                    break;
                case TableSaveStatus.Conflict:
                    SelectRow(result.FailedRowNumber);
                    _dialogs.ShowWarning("Changed by someone else", result.Message
                        + "\r\n\r\nNothing was saved and your changes are still pending. To see the current values, discard your changes and reload the page.");
                    _status.SetStatus("Not saved: a row was changed by someone else.", BadgeKind.Warning);
                    break;
                case TableSaveStatus.Failed:
                    SelectRow(result.FailedRowNumber);
                    _dialogs.ShowError("Save changes", "The changes to " + table.FullName + " were not saved (all changes were rolled back).", result.Message);
                    _status.SetStatus("Not saved: " + FirstLine(result.Message), BadgeKind.Danger);
                    break;
                default:
                    _status.SetStatus("Not saved: " + result.Message, BadgeKind.Warning);
                    if (result.Status == TableSaveStatus.Refused)
                    {
                        _dialogs.ShowWarning("Save changes", result.Message);
                    }

                    break;
            }

            UpdateButtons();
        }

        private void SelectRow(int? rowNumber)
        {
            if (!rowNumber.HasValue)
            {
                return;
            }

            int index = _rows.FindIndex(r => r.Number == rowNumber.Value);
            if (index >= 0 && dgvData.ColumnCount > 0)
            {
                dgvData.ClearSelection();
                dgvData.CurrentCell = dgvData.Rows[index].Cells[Math.Max(0, dgvData.CurrentCell == null ? 0 : dgvData.CurrentCell.ColumnIndex)];
                dgvData.Rows[index].Selected = true;
            }
        }

        private static string RowLabel(GridRow row)
        {
            return row.State == RowState.New ? "new (" + row.Number.ToString(CultureInfo.CurrentCulture) + ")" : row.Number.ToString("N0", CultureInfo.CurrentCulture);
        }

        private static string FirstLine(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return string.Empty;
            }

            int end = text.IndexOfAny(new[] { '\r', '\n' });
            return end < 0 ? text : text.Substring(0, end);
        }

        // ------------------------------------------------------------------ data: copy and export

        private List<int> SelectedRowIndexes()
        {
            return dgvData.SelectedCells.Cast<DataGridViewCell>().Select(c => c.RowIndex).Where(i => i >= 0 && i < _rows.Count).Distinct().OrderBy(i => i).ToList();
        }

        private void BtnCopy_Click(object sender, EventArgs e)
        {
            CopySelection((ModifierKeys & Keys.Shift) == Keys.Shift || dgvData.SelectedCells.Count > 1);
        }

        private void CopySelection(bool includeHeaders)
        {
            if (_table == null || dgvData.SelectedCells.Count == 0)
            {
                return;
            }

            List<DataGridViewCell> cells = dgvData.SelectedCells.Cast<DataGridViewCell>().ToList();
            List<int> columnIndexes = cells.Select(c => c.ColumnIndex).Distinct().OrderBy(i => dgvData.Columns[i].DisplayIndex).ToList();
            List<int> rowIndexes = SelectedRowIndexes();
            var selected = new HashSet<long>(cells.Select(c => ((long)c.RowIndex << 32) | (uint)c.ColumnIndex));
            List<TableColumnInfo> columns = columnIndexes.Select(i => _table.Table.Columns[i]).ToList();
            int truncated = 0;
            var rows = new List<object[]>();
            foreach (int r in rowIndexes)
            {
                GridRow row = _rows[r];
                var values = new object[columnIndexes.Count];
                for (int i = 0; i < columnIndexes.Count; i++)
                {
                    int c = columnIndexes[i];
                    if (selected.Contains(((long)r << 32) | (uint)c))
                    {
                        values[i] = row.Texts[c] ?? row.Values[c];
                        if (row.Truncated[c] && !row.Changed[c])
                        {
                            truncated++;
                        }
                    }
                }

                rows.Add(values);
            }

            string text = _explorer.CopyText(columns, rows, includeHeaders && cells.Count > 1);
            try
            {
                Clipboard.SetText(string.IsNullOrEmpty(text) ? " " : text);
                _status.SetStatus("Copied " + cells.Count + " cell(s)" + (truncated > 0 ? "; " + truncated + " long value(s) are cut at " + TableDataPage.MaxCellLength.ToString("N0", CultureInfo.CurrentCulture) + " characters." : "."),
                    truncated > 0 ? BadgeKind.Warning : BadgeKind.Neutral);
            }
            catch (System.Runtime.InteropServices.ExternalException ex)
            {
                _status.SetStatus("The clipboard is in use by another program: " + ex.Message, BadgeKind.Warning);
            }
        }

        private async void BtnExportRows_Click(object sender, EventArgs e)
        {
            ExplorerTableInfo table = _table;
            List<int> indexes = SelectedRowIndexes().Where(i => _rows[i].State != RowState.New).ToList();
            if (table == null || _isBusy)
            {
                return;
            }

            if (indexes.Count == 0)
            {
                _dialogs.ShowInfo("Export selected rows", "Select the rows to export (click the row headers, or select cells in the rows).");
                return;
            }

            saveRowsDialog.FileName = (table.Table.Schema + "_" + table.Table.Name).Replace(' ', '_') + "_rows";
            if (saveRowsDialog.ShowDialog(this) != DialogResult.OK)
            {
                return;
            }

            ExportFileFormat format;
            switch (Path.GetExtension(saveRowsDialog.FileName).ToLowerInvariant())
            {
                case ".xlsx": format = ExportFileFormat.Excel; break;
                case ".json": format = ExportFileFormat.Json; break;
                case ".xml": format = ExportFileFormat.Xml; break;
                case ".sql": format = ExportFileFormat.SqlInsert; break;
                default: format = ExportFileFormat.Csv; break;
            }

            var request = new TableRowsExportRequest
            {
                Table = table,
                Columns = table.Table.Columns.Select(c => c.Name).ToList(),
                Rows = indexes.Select(i => (object[])_rows[i].Original.Clone()).ToList(),
                TruncatedCells = indexes.Sum(i => _rows[i].Truncated.Count(t => t)),
                FilePath = saveRowsDialog.FileName,
                Options = new ExportFileOptions { Format = format, OverwriteExisting = true, ProtectFormulas = format == ExportFileFormat.Csv || format == ExportFileFormat.Excel }
            };
            try
            {
                OperationResult<TableRowsExportResult> result;
                using (BeginOperation("Exporting " + indexes.Count + " row(s)..."))
                {
                    result = await _explorer.ExportRowsAsync(request, _operation.Token);
                }

                if (IsDisposed)
                {
                    return;
                }

                if (!result.Succeeded)
                {
                    _dialogs.ShowWarning("Export selected rows", result.Message);
                    _status.SetStatus(result.Message, BadgeKind.Warning);
                    return;
                }

                TableRowsExportResult written = result.Value;
                string text = "Exported " + written.Rows.ToString("N0", CultureInfo.CurrentCulture) + " row(s) to " + written.FilePath
                              + (HasPendingEdits() ? " (values as read; unsaved changes are not included)." : ".");
                if (written.Warnings.Count > 0)
                {
                    text += " " + string.Join(" ", written.Warnings);
                }

                _status.SetStatus(text, written.Warnings.Count > 0 || written.HistoryError != null ? BadgeKind.Warning : BadgeKind.Success);
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception ex)
            {
                HandleUnexpected("Exporting rows", ex);
            }
        }

        private void BtnExportTable_Click(object sender, EventArgs e)
        {
            HandOff(AppModule.DataExport, CurrentTableObject());
        }

        private void BtnImport_Click(object sender, EventArgs e)
        {
            HandOff(AppModule.DataImport, CurrentTableObject());
        }

        private void BtnOpenQuery_Click(object sender, EventArgs e)
        {
            if (_table == null)
            {
                return;
            }

            _navigation.NavigateTo(AppModule.SqlQueryEditor, new OpenQueryRequest { DatabaseName = _table.DatabaseName, Script = _explorer.BuildSelectScript(_table, QueryScriptRows) });
        }

        private ExplorerObject CurrentTableObject()
        {
            return _table == null ? null : new ExplorerObject { Schema = _table.Table.Schema, Name = _table.Table.Name, Kind = ExplorerObjectKind.Table };
        }

        private void HandOff(AppModule module, ExplorerObject table)
        {
            if (table == null || _database == null)
            {
                return;
            }

            _navigation.NavigateTo(module, new OpenTableRequest { DatabaseName = _database.Name, Schema = table.Schema, Table = table.Name });
        }

        // ------------------------------------------------------------------ tree context menu

        private void CmsTree_Opening(object sender, System.ComponentModel.CancelEventArgs e)
        {
            NodeInfo info = Info(tvObjects.SelectedNode);
            if (info == null || info.Kind == NodeKind.Message)
            {
                e.Cancel = true;
                return;
            }

            bool isObject = info.Kind == NodeKind.Object;
            bool isTable = isObject && info.Object.Kind == ExplorerObjectKind.Table;
            bool canData = info.Database != null && info.Database.DataRefusal == null;
            miOpenData.Visible = isObject;
            miOpenQuery.Visible = isObject && (isTable || info.Object.Kind == ExplorerObjectKind.View);
            miExportTable.Visible = miImportTable.Visible = isTable;
            miSeparator.Visible = isObject;
            miCopyName.Visible = info.Kind != NodeKind.Folder;
            miOpenQuery.Enabled = canData && _gate.Allows(AppPermission.RunQueries);
            miExportTable.Enabled = canData && _gate.Allows(AppPermission.ExportData);
            miImportTable.Enabled = canData && _gate.Allows(AppPermission.ImportData);
        }

        private void MiOpenData_Click(object sender, EventArgs e)
        {
            OpenDataTab();
        }

        private void MiOpenQuery_Click(object sender, EventArgs e)
        {
            NodeInfo info = Info(tvObjects.SelectedNode);
            if (info == null || info.Kind != NodeKind.Object)
            {
                return;
            }

            string script = _table != null && string.Equals(_table.FullName, info.Object.FullName, StringComparison.OrdinalIgnoreCase)
                ? _explorer.BuildSelectScript(_table, QueryScriptRows)
                : "SELECT TOP (" + QueryScriptRows + ") *\r\nFROM " + Quote(info.Object.Schema) + "." + Quote(info.Object.Name) + ";\r\n";
            _navigation.NavigateTo(AppModule.SqlQueryEditor, new OpenQueryRequest { DatabaseName = info.Database.Name, Script = script });
        }

        private static string Quote(string name)
        {
            return "[" + (name ?? string.Empty).Replace("]", "]]") + "]";
        }

        private void MiExportTable_Click(object sender, EventArgs e)
        {
            NodeInfo info = Info(tvObjects.SelectedNode);
            if (info != null && info.Kind == NodeKind.Object)
            {
                HandOff(AppModule.DataExport, info.Object);
            }
        }

        private void MiImportTable_Click(object sender, EventArgs e)
        {
            NodeInfo info = Info(tvObjects.SelectedNode);
            if (info != null && info.Kind == NodeKind.Object)
            {
                HandOff(AppModule.DataImport, info.Object);
            }
        }

        private void MiCopyName_Click(object sender, EventArgs e)
        {
            NodeInfo info = Info(tvObjects.SelectedNode);
            if (info == null)
            {
                return;
            }

            string name = info.Kind == NodeKind.Object ? (info.Object.Schema == null ? Quote(info.Object.Name) : Quote(info.Object.Schema) + "." + Quote(info.Object.Name))
                : info.Kind == NodeKind.Database ? Quote(info.Database.Name)
                : info.Kind == NodeKind.Schema ? Quote(info.Schema.Name)
                : _server == null ? null : _server.ServerName;
            if (!string.IsNullOrEmpty(name))
            {
                try
                {
                    Clipboard.SetText(name);
                }
                catch (System.Runtime.InteropServices.ExternalException)
                {
                    _status.SetStatus("The clipboard is in use by another program.", BadgeKind.Warning);
                }
            }
        }

        private void MiRefreshNode_Click(object sender, EventArgs e)
        {
            RefreshNode(tvObjects.SelectedNode);
        }

        // ------------------------------------------------------------------ state, buttons, banner

        private void UpdateButtons()
        {
            bool connected = _server != null && _activeConnection.IsConnected;
            bool table = connected && _table != null && !_isBusy;
            bool canView = table && _table.CanViewData;
            bool loaded = canView && _dataLoaded && _page != null;
            bool pending = HasPendingEdits();
            bool cells = loaded && dgvData.SelectedCells.Count > 0;

            btnRefresh.Enabled = !_isBusy;
            txtFilter.Enabled = connected;
            _gate.Apply(btnSearch, AppPermission.ViewTableData, canView);
            _gate.Apply(txtSearch, AppPermission.ViewTableData, canView);
            _gate.Apply(btnFilters, AppPermission.ViewTableData, canView);
            _gate.Apply(btnReload, AppPermission.ViewTableData, canView);
            _gate.Apply(btnApplyFilters, AppPermission.ViewTableData, canView);
            _gate.Apply(btnClearFilters, AppPermission.ViewTableData, canView);
            _gate.Apply(btnFirst, AppPermission.ViewTableData, loaded && _page.Offset > 0);
            _gate.Apply(btnPrevious, AppPermission.ViewTableData, loaded && _page.Offset > 0);
            _gate.Apply(btnNext, AppPermission.ViewTableData, loaded && _page.HasMoreRows);
            _gate.Apply(btnLast, AppPermission.ViewTableData, loaded && _page.HasMoreRows && _page.TotalRows.HasValue);
            cboPageSize.Enabled = canView;
            _gate.Apply(chkEditMode, AppPermission.EditTableData, loaded && _table.CanEdit);
            _gate.Apply(btnAddRow, AppPermission.EditTableData, loaded && _editMode);
            _gate.Apply(btnDeleteRows, AppPermission.EditTableData, loaded && _editMode && cells);
            _gate.Apply(btnSetNull, AppPermission.EditTableData, loaded && _editMode && cells);
            _gate.Apply(btnSave, AppPermission.EditTableData, loaded && _editMode && pending);
            btnDiscard.Enabled = table && pending;
            btnCopy.Enabled = cells;
            _gate.Apply(btnExportRows, AppPermission.ExportData, cells);
            _gate.Apply(btnExportTable, AppPermission.ExportData, canView);
            _gate.Apply(btnImport, AppPermission.ImportData, canView && _table.EditRefusal == null);
            _gate.Apply(btnOpenQuery, AppPermission.RunQueries, canView);

            int changed = _rows.Count(r => r.State == RowState.Modified);
            int added = _rows.Count(r => r.State == RowState.New);
            int deleted = _rows.Count(r => r.State == RowState.Deleted);
            btnSave.Text = pending ? "&Save (" + (changed + added + deleted).ToString(CultureInfo.CurrentCulture) + ")" : "&Save changes";
            if (pending)
            {
                lblEditInfo.Text = "Not saved: " + changed + " changed, " + added + " new, " + deleted + " deleted.";
                lblEditInfo.ForeColor = AppTheme.Warning;
                toolTip.SetToolTip(lblEditInfo, lblEditInfo.Text);
            }
            else if (_table != null)
            {
                lblEditInfo.Text = !_table.CanEdit ? "Read-only: " + (_table.DataRefusal ?? _table.EditRefusal)
                    : _table.EditNotes.Count == 0 ? string.Empty
                    : _table.EditNotes[0] + (_table.EditNotes.Count > 1 ? " (+" + (_table.EditNotes.Count - 1) + ")" : string.Empty);
                lblEditInfo.ForeColor = AppTheme.TextSecondary;
                toolTip.SetToolTip(lblEditInfo, string.Join(Environment.NewLine, _table.EditNotes));
            }
        }

        private void UpdateBanner()
        {
            if (_server == null)
            {
                return;
            }

            bool production = _database != null && _database.IsProduction;
            badgeTarget.SetStatus(production ? new StatusDisplay("PRODUCTION", BadgeKind.Danger) : new StatusDisplay("Connected", BadgeKind.Success));
            lblBannerTitle.Text = _server.ServerName + (_database == null ? string.Empty : " / " + _database.Name);
            lblBannerDetail.Text = production
                ? "PRODUCTION database: viewing rows needs the DBA role; changing rows also needs the production policy, the typed database name and (by policy) a backup first."
                : _database != null && _database.DataRefusal != null
                    ? _database.DataRefusal
                    : "Structure is read from the catalog. Rows are read one page at a time and changed only in edit mode, after you confirm.";
        }

        private void ShowNotConnected()
        {
            _server = null;
            _loadedFingerprint = null;
            _database = null;
            ResetTreeLoads();
            _contents.Clear();
            tvObjects.Nodes.Clear();
            _selectedNode = null;
            ClearObject();
            badgeTarget.SetStatus(new StatusDisplay("Not connected", BadgeKind.Neutral));
            lblBannerTitle.Text = "No database connection";
            lblBannerDetail.Text = "Connect to the server in Database Connections to browse its databases.";
            lblTreeInfo.Text = string.Empty;
            UpdateButtons();
        }

        private string CurrentFingerprint()
        {
            ActiveConnection connection = _activeConnection.Current;
            return connection == null ? null : connection.Settings.GetConnectionFingerprint();
        }

        private void BtnRefresh_Click(object sender, EventArgs e)
        {
            RefreshServer();
        }

        private void RefreshServer()
        {
            if (!_activeConnection.IsConnected)
            {
                _navigation.NavigateTo(AppModule.DatabaseConnections);
                return;
            }

            if (!ConfirmDiscard("refresh"))
            {
                return;
            }

            DiscardEdits();
            LoadServer(true);
        }

        private void ActiveConnection_Changed(object sender, EventArgs e)
        {
            if (IsDisposed || !IsHandleCreated)
            {
                return;
            }

            try
            {
                BeginInvoke(new Action(() =>
                {
                    if (_isSaving)
                    {
                        return;
                    }

                    if (HasPendingEdits() && CurrentFingerprint() != _loadedFingerprint)
                    {
                        _status.SetStatus("The connection changed: the unsaved changes to " + _table.FullName + " were discarded.", BadgeKind.Warning);
                        DiscardEdits();
                    }

                    if (Visible)
                    {
                        OnNavigatedTo();
                    }
                }));
            }
            catch (InvalidOperationException)
            {
                // Window handle destroyed.
            }
        }

        // ------------------------------------------------------------------ operations

        private IDisposable BeginOperation(string status, bool cancelPrevious = true)
        {
            if (cancelPrevious)
            {
                CancelOperation();
            }

            _operation = new CancellationTokenSource();
            _isBusy = true;
            Cursor = Cursors.AppStarting;
            if (status != null)
            {
                _status.SetStatus(status);
            }

            UpdateButtons();
            return new OperationScope(this, _operation);
        }

        private void EndOperation(CancellationTokenSource operation)
        {
            if (operation != _operation)
            {
                return;
            }

            _isBusy = false;
            if (!IsDisposed)
            {
                Cursor = Cursors.Default;
                UpdateButtons();
            }
        }

        private void CancelOperation()
        {
            CancellationTokenSource operation = _operation;
            if (operation != null && !operation.IsCancellationRequested)
            {
                operation.Cancel();
            }
        }

        /// <summary>Stops reading a page or an object when the user moves on (never a save).</summary>
        private void CancelPage()
        {
            if (!_isSaving)
            {
                CancelOperation();
                _isBusy = false;
            }
        }

        private void ResetTreeLoads()
        {
            _treeLoads.Cancel();
            _treeLoads.Dispose();
            _treeLoads = new CancellationTokenSource();
        }

        private void HandleUnexpected(string action, Exception ex)
        {
            _logger.Error(ex, "{Action} failed unexpectedly", action);
            _status.SetStatus(action + " failed - see the log for details.", BadgeKind.Danger);
            if (!IsDisposed)
            {
                _dialogs.ShowError(action, action + " could not be completed.", ex.Message);
            }
        }

        // ------------------------------------------------------------------ nested types

        private enum NodeKind
        {
            Server,
            Database,
            Folder,
            Schema,
            Object,
            Message
        }

        private sealed class NodeInfo
        {
            public NodeInfo(NodeKind kind)
            {
                Kind = kind;
            }

            public NodeKind Kind { get; }

            public ExplorerDatabaseItem Database { get; set; }

            public ExplorerObject Object { get; set; }

            public ExplorerSchema Schema { get; set; }

            /// <summary>Folder name (without the count).</summary>
            public string Text { get; set; }

            public int Count { get; set; }

            public bool Loaded { get; set; }

            public bool Loading { get; set; }
        }

        private enum RowState
        {
            Unchanged,
            Modified,
            New,
            Deleted
        }

        /// <summary>One grid row: the values as read and the pending changes (typed values, NULL, deletion).</summary>
        private sealed class GridRow
        {
            public GridRow(object[] values, bool[] truncated, long number)
            {
                Original = values;
                Values = (object[])values.Clone();
                Truncated = truncated;
                Changed = new bool[values.Length];
                Texts = new string[values.Length];
                Errors = new string[values.Length];
                Number = (int)Math.Min(int.MaxValue, number);
            }

            public object[] Original { get; }

            public object[] Values { get; }

            public bool[] Truncated { get; }

            public bool[] Changed { get; }

            /// <summary>Text typed into a cell that is not a valid value (shown until corrected).</summary>
            public string[] Texts { get; }

            public string[] Errors { get; }

            public RowState State { get; set; }

            /// <summary>The row number shown in the row header (position in the filtered and sorted rows).</summary>
            public int Number { get; }
        }

        private sealed class GridColumn
        {
            public string Header;
            public int Width;
            public int Fill;
        }

        private sealed class OperationScope : IDisposable
        {
            private DatabaseExplorerForm _owner;
            private readonly CancellationTokenSource _operation;

            public OperationScope(DatabaseExplorerForm owner, CancellationTokenSource operation)
            {
                _owner = owner;
                _operation = operation;
            }

            public void Dispose()
            {
                if (_owner != null)
                {
                    _owner.EndOperation(_operation);
                    _owner = null;
                }
            }
        }
    }
}

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using DatabaseBackupRestoreTool.Business.SqlText;
using DatabaseBackupRestoreTool.Common.Models;
using DatabaseBackupRestoreTool.UI.Theme;

namespace DatabaseBackupRestoreTool.UI.Controls
{
    /// <summary>
    /// The SQL editor of a query tab: a plain-text RichTextBox with T-SQL syntax colouring (the visible lines, a moment
    /// after each change or scroll), line numbers, its own undo and redo, auto-indent, Tab / Shift+Tab indenting,
    /// comment and uncomment, find and replace, and a completion list (Ctrl+Space, and after a dot). Pasted text is
    /// always inserted as plain text. All editing commands go through the Business text engine (SqlEditing,
    /// SqlFormatter, SqlCompletionProvider), so they behave the same as the tested code.
    /// </summary>
    internal sealed class SqlEditorControl : UserControl
    {
        /// <summary>Larger texts are not coloured (they are still edited and run normally).</summary>
        public const int MaxHighlightChars = 2 * 1024 * 1024;

        /// <summary>At most this many characters are coloured at a time (very long lines).</summary>
        private const int MaxColouredChars = 100000;

        private static readonly Color TextColor = Color.FromArgb(15, 23, 42);
        private static readonly Color KeywordColor = Color.FromArgb(29, 78, 216);
        private static readonly Color TypeColor = Color.FromArgb(14, 116, 144);
        private static readonly Color FunctionColor = Color.FromArgb(190, 24, 93);
        private static readonly Color CommentColor = Color.FromArgb(21, 128, 61);
        private static readonly Color StringColor = Color.FromArgb(185, 28, 28);
        private static readonly Color VariableColor = Color.FromArgb(124, 45, 18);
        private static readonly Color NumberColor = Color.FromArgb(87, 83, 78);
        private static readonly Color BatchColor = Color.FromArgb(124, 58, 237);
        private static readonly Color OperatorColor = Color.FromArgb(100, 116, 139);

        private readonly EditorTextBox _box;
        private readonly LineNumberGutter _gutter;
        private readonly ListBox _completionList;
        private readonly Timer _highlightTimer;
        private readonly SqlEditHistory _history = new SqlEditHistory();

        private string _lastText = string.Empty;
        private int _lastCaret;
        private SqlEditKind _pendingKind = SqlEditKind.Other;
        private bool _pendingLineBreak;
        private bool _programmatic;
        private bool _chordK;
        private List<SqlToken> _tokens;
        private string _tokensText;
        private SqlCompletionResult _completion;
        private string _savedText = string.Empty;

        public SqlEditorControl()
        {
            _box = new EditorTextBox
            {
                AcceptsTab = true,
                BorderStyle = BorderStyle.None,
                DetectUrls = false,
                Dock = DockStyle.Fill,
                Font = AppTheme.MonospaceFont,
                ForeColor = TextColor,
                BackColor = AppTheme.Surface,
                HideSelection = false,
                ScrollBars = RichTextBoxScrollBars.ForcedBoth,
                ShortcutsEnabled = true,
                WordWrap = false
            };
            _box.Owner = this;
            _gutter = new LineNumberGutter(_box) { Dock = DockStyle.Left, Width = UiScale.Px(44) };
            _completionList = new ListBox
            {
                Visible = false,
                Font = AppTheme.MonospaceFont,
                IntegralHeight = false,
                BorderStyle = BorderStyle.FixedSingle,
                DrawMode = DrawMode.OwnerDrawFixed,
                ItemHeight = UiScale.Px(20),
                TabStop = false
            };
            _completionList.DrawItem += CompletionList_DrawItem;
            _completionList.DoubleClick += (sender, e) => AcceptCompletion();
            _completionList.MouseUp += (sender, e) => _box.Focus();

            Controls.Add(_completionList);
            Controls.Add(_box);
            Controls.Add(_gutter);
            BackColor = AppTheme.Surface;

            _highlightTimer = new Timer { Interval = 120 };
            _highlightTimer.Tick += (sender, e) => Highlight();

            _box.TextChanged += Box_TextChanged;
            _box.SelectionChanged += Box_SelectionChanged;
            _box.VScroll += (sender, e) => { _gutter.Invalidate(); ScheduleHighlight(); HideCompletion(); };
            _box.HScroll += (sender, e) => HideCompletion();
            _box.Resize += (sender, e) => { _gutter.Invalidate(); ScheduleHighlight(); };
            _box.LostFocus += (sender, e) =>
            {
                if (!_completionList.Focused)
                {
                    HideCompletion();
                }
            };
            _box.ContextMenuStrip = BuildContextMenu();
        }

        /// <summary>Raised when the text changes (typing, a command, undo); not when colouring changes.</summary>
        public event EventHandler EditorTextChanged;

        /// <summary>Raised when the caret or the selection moves.</summary>
        public event EventHandler CaretMoved;

        /// <summary>Raised when the user asks for completion and <see cref="Catalog"/> is null (so the names can be loaded).</summary>
        public event EventHandler CatalogNeeded;

        /// <summary>Names of the tab's database for completion; null until loaded (keywords and variables still complete).</summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public SqlCompletionCatalog Catalog { get; set; }

        /// <summary>The text with "\n" line breaks.</summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string SqlText
        {
            get { return _box.Text; }
        }

        public int SelectionStart => _box.SelectionStart;

        public int SelectionLength => _box.SelectionLength;

        public string SelectedText => _box.SelectedText;

        /// <summary>The text differs from the text last loaded or saved.</summary>
        public bool Modified => !string.Equals(_box.Text, _savedText, StringComparison.Ordinal);

        public bool CanUndo => _history.CanUndo;

        public bool CanRedo => _history.CanRedo;

        /// <summary>1-based line of the caret.</summary>
        public int CaretLine => SqlEditing.LineOf(_box.Text, _box.SelectionStart) + 1;

        /// <summary>1-based column of the caret.</summary>
        public int CaretColumn => _box.SelectionStart - SqlEditing.LineStartOf(_box.Text, _box.SelectionStart) + 1;

        public int LineCount => SqlEditing.LineOf(_box.Text, _box.TextLength) + 1;

        public override bool Focused => _box.Focused || base.Focused;

        public new void Focus()
        {
            _box.Focus();
        }

        // ------------------------------------------------------------------ text

        /// <summary>Replaces the whole text (a new or opened query): clears the undo history and marks it unmodified.</summary>
        public void LoadText(string text)
        {
            text = Normalize(text);
            _programmatic = true;
            try
            {
                _box.Text = text;
                _box.Select(0, 0);
            }
            finally
            {
                _programmatic = false;
            }

            _lastText = _box.Text;
            _lastCaret = 0;
            _savedText = _lastText;
            _history.Clear();
            _tokens = null;
            _gutter.Invalidate();
            Highlight();
            EditorTextChanged?.Invoke(this, EventArgs.Empty);
        }

        /// <summary>Marks the current text as saved.</summary>
        public void MarkSaved()
        {
            _savedText = _box.Text;
            EditorTextChanged?.Invoke(this, EventArgs.Empty);
        }

        /// <summary>
        /// Changes the text to <paramref name="newText"/> as one undo step, replacing only the part that differs (so the
        /// view does not jump), then selects the given range.
        /// </summary>
        public void ApplyText(string newText, int selectionStart, int selectionLength)
        {
            newText = Normalize(newText);
            string current = _box.Text;
            SqlTextChange change = SqlTextChange.Between(current, newText);
            if (!change.IsEmpty)
            {
                _history.Record(current, _box.SelectionStart, SqlEditKind.Other, DateTime.UtcNow);
                _programmatic = true;
                try
                {
                    bool replaced;
                    try
                    {
                        _box.Select(change.Start, change.OldLength);
                        _box.SelectionColor = TextColor;
                        _box.SelectedText = change.NewText;
                        replaced = string.Equals(_box.Text, newText, StringComparison.Ordinal);
                    }
                    catch (Exception ex) when (ex is ArgumentException || ex is IndexOutOfRangeException || ex is InvalidOperationException)
                    {
                        replaced = false;
                    }

                    // The minimal replace keeps the scroll position; if the text control did not end up with exactly the
                    // new text (or failed half-way), set the whole text so the editor never disagrees with its undo history.
                    if (!replaced)
                    {
                        _box.Text = newText;
                    }
                }
                finally
                {
                    _programmatic = false;
                }

                AfterTextChange();
            }

            selectionStart = Math.Max(0, Math.Min(selectionStart, _box.TextLength));
            _box.Select(selectionStart, Math.Max(0, Math.Min(selectionLength, _box.TextLength - selectionStart)));
            _box.ScrollToCaret();
        }

        public void ApplyEdit(SqlEditResult edit)
        {
            if (edit != null)
            {
                ApplyText(edit.Text, edit.SelectionStart, edit.SelectionLength);
            }
        }

        /// <summary>Replaces the selection with <paramref name="text"/> as one undo step.</summary>
        public void ReplaceSelection(string text)
        {
            int start = _box.SelectionStart;
            string current = _box.Text;
            text = Normalize(text);
            ApplyText(current.Substring(0, start) + text + current.Substring(start + _box.SelectionLength), start + text.Length, 0);
        }

        public void SelectRange(int start, int length)
        {
            start = Math.Max(0, Math.Min(start, _box.TextLength));
            _box.Select(start, Math.Max(0, Math.Min(length, _box.TextLength - start)));
            _box.ScrollToCaret();
            _box.Focus();
        }

        /// <summary>Selects a 1-based line (an error line from the messages).</summary>
        public void GoToLine(int line)
        {
            string text = _box.Text;
            int start = 0;
            for (int i = 1; i < line && start >= 0; i++)
            {
                int next = text.IndexOf('\n', start);
                start = next < 0 ? -1 : next + 1;
            }

            if (start < 0)
            {
                return;
            }

            int end = text.IndexOf('\n', start);
            SelectRange(start, (end < 0 ? text.Length : end) - start);
        }

        public void Undo()
        {
            HideCompletion();
            SqlEditSnapshot target = _history.Undo(new SqlEditSnapshot(_box.Text, _box.SelectionStart));
            RestoreSnapshot(target);
        }

        public void Redo()
        {
            HideCompletion();
            SqlEditSnapshot target = _history.Redo(new SqlEditSnapshot(_box.Text, _box.SelectionStart));
            RestoreSnapshot(target);
        }

        private void RestoreSnapshot(SqlEditSnapshot target)
        {
            if (target == null)
            {
                return;
            }

            SqlTextChange change = SqlTextChange.Between(_box.Text, target.Text);
            _programmatic = true;
            try
            {
                _box.Select(change.Start, change.OldLength);
                _box.SelectionColor = TextColor;
                _box.SelectedText = change.NewText;
                _box.Select(target.Caret, 0);
            }
            finally
            {
                _programmatic = false;
            }

            AfterTextChange();
            _box.ScrollToCaret();
        }

        public void Cut()
        {
            if (_box.SelectionLength > 0)
            {
                Copy();
                ReplaceSelection(string.Empty);
            }
        }

        public void Copy()
        {
            if (_box.SelectionLength > 0)
            {
                try
                {
                    Clipboard.SetText(_box.SelectedText.Replace("\n", Environment.NewLine));
                }
                catch (ExternalException)
                {
                    // The clipboard is in use by another program.
                }
            }
        }

        /// <summary>Pastes the clipboard as plain text (never RTF or pictures).</summary>
        public void Paste()
        {
            string text;
            try
            {
                text = Clipboard.ContainsText() ? Clipboard.GetText() : null;
            }
            catch (ExternalException)
            {
                return;
            }

            if (!string.IsNullOrEmpty(text))
            {
                ReplaceSelection(text);
            }
        }

        public void SelectAll()
        {
            _box.SelectAll();
        }

        // ------------------------------------------------------------------ commands

        public void CommentSelection()
        {
            ApplyEdit(SqlEditing.Comment(_box.Text, _box.SelectionStart, _box.SelectionLength));
        }

        public void UncommentSelection()
        {
            ApplyEdit(SqlEditing.Uncomment(_box.Text, _box.SelectionStart, _box.SelectionLength));
        }

        public void IndentSelection(bool outdent)
        {
            ApplyEdit(SqlEditing.Indent(_box.Text, _box.SelectionStart, _box.SelectionLength, outdent));
        }

        /// <summary>Formats the selection (whole lines), or the whole text when nothing is selected.</summary>
        public void FormatSql()
        {
            string text = _box.Text;
            if (_box.SelectionLength > 0)
            {
                SqlTextRange lines = SqlEditing.SelectedLines(text, _box.SelectionStart, _box.SelectionLength);
                string part = text.Substring(lines.Start, lines.Length);
                string formatted = SqlFormatter.Format(part).TrimEnd('\n');
                bool hadBreak = part.EndsWith("\n", StringComparison.Ordinal);
                formatted += hadBreak ? "\n" : string.Empty;
                ApplyText(text.Substring(0, lines.Start) + formatted + text.Substring(lines.End), lines.Start, formatted.Length);
            }
            else
            {
                string formatted = SqlFormatter.Format(text);
                ApplyText(formatted, Math.Min(_box.SelectionStart, formatted.Length), 0);
            }
        }

        /// <summary>Finds the next match and selects it; false when there is none.</summary>
        public bool FindNext(string search, SqlFindOptions options)
        {
            string text = _box.Text;
            int from = options != null && options.Backwards ? _box.SelectionStart : _box.SelectionStart + _box.SelectionLength;
            int found = SqlEditing.Find(text, search, from, options);
            if (found < 0)
            {
                return false;
            }

            SelectRange(found, search.Length);
            return true;
        }

        /// <summary>Replaces the selection when it is a match, then finds the next one; false when no match remains.</summary>
        public bool ReplaceNext(string search, string replacement, SqlFindOptions options)
        {
            string text = _box.Text;
            if (_box.SelectionLength == search.Length && SqlEditing.IsMatchAt(text, search, _box.SelectionStart, options))
            {
                int start = _box.SelectionStart;
                ApplyText(text.Substring(0, start) + replacement + text.Substring(start + search.Length), start + replacement.Length, 0);
            }

            return FindNext(search, options);
        }

        public int ReplaceAll(string search, string replacement, SqlFindOptions options)
        {
            int count;
            string replaced = SqlEditing.ReplaceAll(_box.Text, search, replacement, options, out count);
            if (count > 0)
            {
                ApplyText(replaced, Math.Min(_box.SelectionStart, replaced.Length), 0);
            }

            return count;
        }

        // ------------------------------------------------------------------ keys

        /// <summary>Editor keys; returns true when handled.</summary>
        internal bool HandleKey(Keys keyData)
        {
            Keys key = keyData & Keys.KeyCode;
            bool control = (keyData & Keys.Control) == Keys.Control;
            bool shift = (keyData & Keys.Shift) == Keys.Shift;
            bool alt = (keyData & Keys.Alt) == Keys.Alt;

            if (_completionList.Visible && HandleCompletionKey(key, control || alt))
            {
                return true;
            }

            if (_chordK)
            {
                _chordK = false;
                if (control && key == Keys.C)
                {
                    CommentSelection();
                    return true;
                }

                if (control && key == Keys.U)
                {
                    UncommentSelection();
                    return true;
                }
            }

            if (control && !alt)
            {
                switch (key)
                {
                    case Keys.Z:
                        if (shift)
                        {
                            Redo();
                        }
                        else
                        {
                            Undo();
                        }

                        return true;
                    case Keys.Y:
                        Redo();
                        return true;
                    case Keys.V:
                        Paste();
                        return true;
                    case Keys.X:
                        Cut();
                        return true;
                    case Keys.C:
                        Copy();
                        return true;
                    case Keys.A:
                        SelectAll();
                        return true;
                    case Keys.K:
                        _chordK = !shift;
                        if (shift)
                        {
                            UncommentSelection();
                        }

                        return true;
                    case Keys.Space:
                        ShowCompletion(true);
                        return true;
                    case Keys.Insert:
                        Copy();
                        return true;
                    case Keys.L:
                    case Keys.R:
                    case Keys.E:
                    case Keys.J:
                    case Keys.I:
                    case Keys.D1:
                    case Keys.D2:
                    case Keys.D5:
                        // RichTextBox paragraph formatting shortcuts (alignment, line spacing): not for a code editor.
                        return true;
                }

                if (key == Keys.Back || key == Keys.Delete)
                {
                    _pendingKind = SqlEditKind.Other;
                }

                return false;
            }

            if (shift && key == Keys.Insert)
            {
                Paste();
                return true;
            }

            if (shift && key == Keys.Delete)
            {
                Cut();
                return true;
            }

            switch (key)
            {
                case Keys.Tab:
                    if (shift || _box.SelectedText.Contains("\n"))
                    {
                        IndentSelection(shift);
                    }
                    else
                    {
                        Type(SqlEditing.IndentUnit, SqlEditKind.Space);
                    }

                    return true;
                case Keys.Enter:
                    if (alt)
                    {
                        return false;
                    }

                    _pendingLineBreak = true;
                    Type("\n" + SqlEditing.AutoIndent(_box.Text, _box.SelectionStart), SqlEditKind.Typing);
                    return true;
                case Keys.Back:
                case Keys.Delete:
                    _pendingKind = _box.SelectionLength > 0 ? SqlEditKind.Other : SqlEditKind.Deleting;
                    return false;
            }

            return false;
        }

        /// <summary>Inserts typed text as part of the current typing step.</summary>
        private void Type(string text, SqlEditKind kind)
        {
            _pendingKind = _box.SelectionLength > 0 ? SqlEditKind.Other : kind;
            _box.SelectionColor = TextColor;
            _box.SelectedText = text;
            _box.ScrollToCaret();
        }

        internal void HandleKeyPress(KeyPressEventArgs e)
        {
            if (char.IsControl(e.KeyChar))
            {
                return;
            }

            _pendingKind = _box.SelectionLength > 0 ? SqlEditKind.Other : e.KeyChar == ' ' ? SqlEditKind.Space : SqlEditKind.Typing;
            if (_box.SelectionLength == 0)
            {
                // New text starts in the plain colour (instead of the colour of the keyword before it).
                _box.SelectionColor = TextColor;
            }
        }

        internal void AfterKeyPress(char typed)
        {
            if (_completionList.Visible)
            {
                if (SqlLexer.IsIdentifierPart(typed) || typed == '.' || typed == '[' || typed == '@')
                {
                    ShowCompletion(false);
                }
                else
                {
                    HideCompletion();
                }
            }
            else if (typed == '.')
            {
                ShowCompletion(false);
            }
        }

        // ------------------------------------------------------------------ change tracking

        private void Box_TextChanged(object sender, EventArgs e)
        {
            if (_programmatic)
            {
                return;
            }

            _history.Record(_lastText, _lastCaret, _pendingKind, DateTime.UtcNow, _pendingLineBreak);
            _pendingKind = SqlEditKind.Other;
            _pendingLineBreak = false;
            AfterTextChange();
        }

        private void AfterTextChange()
        {
            _lastText = _box.Text;
            _lastCaret = _box.SelectionStart;
            _tokens = null;
            _gutter.UpdateWidth(LineCount);
            _gutter.Invalidate();
            ScheduleHighlight();
            EditorTextChanged?.Invoke(this, EventArgs.Empty);
        }

        private void Box_SelectionChanged(object sender, EventArgs e)
        {
            if (_programmatic || _box.Suppress)
            {
                return;
            }

            if (_box.SelectionStart != _lastCaret && string.Equals(_box.Text, _lastText, StringComparison.Ordinal))
            {
                // A caret move without an edit ends the typing step.
                _history.Break();
                _lastCaret = _box.SelectionStart;
            }

            _gutter.Invalidate();
            CaretMoved?.Invoke(this, EventArgs.Empty);
        }

        private static string Normalize(string text)
        {
            return (text ?? string.Empty).Replace("\r\n", "\n").Replace('\r', '\n').Replace("\0", string.Empty);
        }

        // ------------------------------------------------------------------ colouring

        private void ScheduleHighlight()
        {
            _highlightTimer.Stop();
            _highlightTimer.Start();
        }

        /// <summary>Colours the visible lines. Tokens come from lexing the whole text, so strings and comments that start above are right.</summary>
        private void Highlight()
        {
            _highlightTimer.Stop();
            if (!IsHandleCreated || IsDisposed || _box.TextLength == 0)
            {
                return;
            }

            string text = _box.Text;
            if (text.Length > MaxHighlightChars)
            {
                return;
            }

            if (_tokens == null || !string.Equals(_tokensText, text, StringComparison.Ordinal))
            {
                _tokens = SqlLexer.Tokenize(text);
                _tokensText = text;
            }

            int first = _box.GetCharIndexFromPosition(new Point(0, 0));
            first = SqlEditing.LineStartOf(text, first);
            int last = _box.GetCharIndexFromPosition(new Point(Math.Max(0, _box.ClientSize.Width - 1), Math.Max(0, _box.ClientSize.Height - 1)));
            int lineEnd = text.IndexOf('\n', Math.Min(last, text.Length));
            last = lineEnd < 0 ? text.Length : lineEnd;

            // Lines are often wider than the view: colour whole lines.
            int start = first, end = Math.Min(Math.Max(first, last), first + MaxColouredChars);
            using (_box.BeginUpdate())
            {
                _box.Select(start, end - start);
                _box.SelectionColor = TextColor;
                int index = FirstTokenAtOrAfter(start);
                for (int i = index; i < _tokens.Count; i++)
                {
                    SqlToken token = _tokens[i];
                    if (token.Start >= end)
                    {
                        break;
                    }

                    Color color = ColorOf(token, text);
                    if (color == TextColor)
                    {
                        continue;
                    }

                    int tokenStart = Math.Max(token.Start, start);
                    int tokenEnd = Math.Min(token.End, end);
                    if (tokenEnd > tokenStart)
                    {
                        _box.Select(tokenStart, tokenEnd - tokenStart);
                        _box.SelectionColor = color;
                    }
                }
            }
        }

        private int FirstTokenAtOrAfter(int offset)
        {
            int low = 0, high = _tokens.Count - 1, result = _tokens.Count;
            while (low <= high)
            {
                int mid = (low + high) / 2;
                if (_tokens[mid].End > offset)
                {
                    result = mid;
                    high = mid - 1;
                }
                else
                {
                    low = mid + 1;
                }
            }

            return result;
        }

        private static Color ColorOf(SqlToken token, string text)
        {
            switch (token.Kind)
            {
                case SqlTokenKind.Keyword:
                    return KeywordColor;
                case SqlTokenKind.Identifier:
                    return SqlKeywords.IsContextual(token.TextOf(text)) ? KeywordColor : TextColor;
                case SqlTokenKind.DataType:
                    return TypeColor;
                case SqlTokenKind.Function:
                    return FunctionColor;
                case SqlTokenKind.LineComment:
                case SqlTokenKind.BlockComment:
                    return CommentColor;
                case SqlTokenKind.String:
                    return StringColor;
                case SqlTokenKind.Variable:
                    return VariableColor;
                case SqlTokenKind.Number:
                    return NumberColor;
                case SqlTokenKind.BatchSeparator:
                    return BatchColor;
                case SqlTokenKind.Operator:
                    return OperatorColor;
                default:
                    return TextColor;
            }
        }

        // ------------------------------------------------------------------ completion

        /// <summary>Shows the completion list for the word at the caret.</summary>
        public void ShowCompletion(bool explicitRequest)
        {
            if (Catalog == null)
            {
                CatalogNeeded?.Invoke(this, EventArgs.Empty);
            }

            SqlCompletionResult result = SqlCompletionProvider.GetCompletions(_box.Text, _box.SelectionStart, Catalog);
            if (result.Items.Count == 0 || (!explicitRequest && result.ReplaceLength == 0 && !EndsWithDot()))
            {
                HideCompletion();
                return;
            }

            _completion = result;
            _completionList.BeginUpdate();
            try
            {
                _completionList.Items.Clear();
                foreach (SqlCompletionItem item in result.Items)
                {
                    _completionList.Items.Add(item);
                }

                _completionList.SelectedIndex = 0;
            }
            finally
            {
                _completionList.EndUpdate();
            }

            Point caret = _box.GetPositionFromCharIndex(result.ReplaceStart);
            int lineHeight = _box.Font.Height + 2;
            int width = UiScale.Px(320);
            int height = Math.Min(UiScale.Px(220), _completionList.ItemHeight * Math.Min(10, result.Items.Count) + 4);
            var location = new Point(_box.Left + caret.X, _box.Top + caret.Y + lineHeight);
            if (location.Y + height > ClientSize.Height)
            {
                location.Y = Math.Max(0, _box.Top + caret.Y - height - 2);
            }

            location.X = Math.Max(_box.Left, Math.Min(location.X, ClientSize.Width - width - 2));
            _completionList.Bounds = new Rectangle(location, new Size(width, height));
            _completionList.Visible = true;
            _completionList.BringToFront();
        }

        private bool EndsWithDot()
        {
            int caret = _box.SelectionStart;
            return caret > 0 && _box.Text[caret - 1] == '.';
        }

        public void HideCompletion()
        {
            if (_completionList.Visible)
            {
                _completionList.Visible = false;
                _completion = null;
            }
        }

        private bool HandleCompletionKey(Keys key, bool modifier)
        {
            switch (key)
            {
                case Keys.Escape:
                    HideCompletion();
                    return true;
                case Keys.Enter:
                case Keys.Tab:
                    if (modifier)
                    {
                        return false;
                    }

                    AcceptCompletion();
                    return true;
                case Keys.Down:
                    MoveCompletion(1);
                    return true;
                case Keys.Up:
                    MoveCompletion(-1);
                    return true;
                case Keys.PageDown:
                    MoveCompletion(8);
                    return true;
                case Keys.PageUp:
                    MoveCompletion(-8);
                    return true;
                case Keys.Left:
                case Keys.Right:
                case Keys.Home:
                case Keys.End:
                    HideCompletion();
                    return false;
                default:
                    return false;
            }
        }

        private void MoveCompletion(int delta)
        {
            int count = _completionList.Items.Count;
            if (count > 0)
            {
                _completionList.SelectedIndex = Math.Max(0, Math.Min(count - 1, _completionList.SelectedIndex + delta));
            }
        }

        private void AcceptCompletion()
        {
            var item = _completionList.SelectedItem as SqlCompletionItem;
            SqlCompletionResult completion = _completion;
            HideCompletion();
            if (item == null || completion == null)
            {
                return;
            }

            string text = _box.Text;
            int start = Math.Min(completion.ReplaceStart, text.Length);
            int length = Math.Min(completion.ReplaceLength, text.Length - start);
            ApplyText(text.Substring(0, start) + item.InsertText + text.Substring(start + length), start + item.InsertText.Length, 0);
            _box.Focus();
        }

        private void CompletionList_DrawItem(object sender, DrawItemEventArgs e)
        {
            if (e.Index < 0)
            {
                return;
            }

            var item = (SqlCompletionItem)_completionList.Items[e.Index];
            bool selected = (e.State & DrawItemState.Selected) == DrawItemState.Selected;
            using (var back = new SolidBrush(selected ? AppTheme.AccentSoft : AppTheme.Surface))
            {
                e.Graphics.FillRectangle(back, e.Bounds);
            }

            string kind = KindLabel(item.Kind);
            var kindBounds = new Rectangle(e.Bounds.X + 4, e.Bounds.Y, UiScale.Px(34), e.Bounds.Height);
            TextRenderer.DrawText(e.Graphics, kind, AppTheme.SmallBoldFont, kindBounds, KindColor(item.Kind), TextFormatFlags.VerticalCenter | TextFormatFlags.Left);
            var textBounds = new Rectangle(kindBounds.Right, e.Bounds.Y, e.Bounds.Width - kindBounds.Width - 8, e.Bounds.Height);
            TextRenderer.DrawText(e.Graphics, item.InsertText, _completionList.Font, textBounds, AppTheme.TextPrimary,
                TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            if (!string.IsNullOrEmpty(item.Detail))
            {
                TextRenderer.DrawText(e.Graphics, item.Detail, AppTheme.SmallFont, textBounds, AppTheme.TextMuted,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.Right | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            }
        }

        private static string KindLabel(SqlCompletionKind kind)
        {
            switch (kind)
            {
                case SqlCompletionKind.Column: return "col";
                case SqlCompletionKind.Variable: return "@";
                case SqlCompletionKind.Table: return "tbl";
                case SqlCompletionKind.View: return "view";
                case SqlCompletionKind.Procedure: return "proc";
                case SqlCompletionKind.Function: return "fn";
                case SqlCompletionKind.Synonym: return "syn";
                case SqlCompletionKind.Schema: return "sch";
                default: return "kw";
            }
        }

        private static Color KindColor(SqlCompletionKind kind)
        {
            switch (kind)
            {
                case SqlCompletionKind.Keyword: return KeywordColor;
                case SqlCompletionKind.Column: return TypeColor;
                case SqlCompletionKind.Variable: return VariableColor;
                case SqlCompletionKind.Procedure:
                case SqlCompletionKind.Function: return FunctionColor;
                default: return AppTheme.Accent;
            }
        }

        // ------------------------------------------------------------------ context menu

        private ContextMenuStrip BuildContextMenu()
        {
            var menu = new ContextMenuStrip();
            ToolStripMenuItem undo = Item("Undo", "Ctrl+Z", Undo);
            ToolStripMenuItem redo = Item("Redo", "Ctrl+Y", Redo);
            ToolStripMenuItem cut = Item("Cut", "Ctrl+X", Cut);
            ToolStripMenuItem copy = Item("Copy", "Ctrl+C", Copy);
            menu.Items.AddRange(new ToolStripItem[]
            {
                undo, redo, new ToolStripSeparator(), cut, copy, Item("Paste", "Ctrl+V", Paste), Item("Select All", "Ctrl+A", SelectAll),
                new ToolStripSeparator(),
                Item("Comment Selection", "Ctrl+K, Ctrl+C", CommentSelection), Item("Uncomment Selection", "Ctrl+K, Ctrl+U", UncommentSelection),
                Item("Increase Indent", "Tab", () => IndentSelection(false)), Item("Decrease Indent", "Shift+Tab", () => IndentSelection(true)),
                new ToolStripSeparator(),
                Item("Format SQL", "Ctrl+Shift+F", FormatSql), Item("Complete Word", "Ctrl+Space", () => ShowCompletion(true))
            });
            menu.Opening += (sender, e) =>
            {
                undo.Enabled = CanUndo;
                redo.Enabled = CanRedo;
                cut.Enabled = copy.Enabled = _box.SelectionLength > 0;
            };
            return menu;
        }

        private static ToolStripMenuItem Item(string text, string keys, Action action)
        {
            var item = new ToolStripMenuItem(text) { ShortcutKeyDisplayString = keys };
            item.Click += (sender, e) => action();
            return item;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _highlightTimer.Dispose();
                _box.ContextMenuStrip?.Dispose();
            }

            base.Dispose(disposing);
        }

        // ------------------------------------------------------------------ inner controls

        /// <summary>The RichTextBox: routes editor keys to the control, switches off its own undo (the colouring would fill it).</summary>
        private sealed class EditorTextBox : RichTextBox
        {
            private const int WmSetRedraw = 0x000B;
            private const int WmUser = 0x0400;
            private const int EmSetEventMask = WmUser + 69;
            private const int EmSetUndoLimit = WmUser + 82;
            private const int EmGetScrollPos = WmUser + 221;
            private const int EmSetScrollPos = WmUser + 222;

            private static readonly bool Native = Environment.OSVersion.Platform == PlatformID.Win32NT;

            public SqlEditorControl Owner { get; set; }

            /// <summary>Selection changes made while colouring.</summary>
            public bool Suppress { get; private set; }

            protected override void OnHandleCreated(EventArgs e)
            {
                base.OnHandleCreated(e);
                Send(EmSetUndoLimit, IntPtr.Zero, IntPtr.Zero);
            }

            protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
            {
                if (Owner != null && Owner.HandleKey(keyData))
                {
                    return true;
                }

                return base.ProcessCmdKey(ref msg, keyData);
            }

            protected override bool IsInputKey(Keys keyData)
            {
                Keys key = keyData & Keys.KeyCode;
                return key == Keys.Tab || key == Keys.Enter || key == Keys.Escape || base.IsInputKey(keyData);
            }

            protected override void OnKeyPress(KeyPressEventArgs e)
            {
                Owner?.HandleKeyPress(e);
                base.OnKeyPress(e);
                if (!e.Handled)
                {
                    char typed = e.KeyChar;
                    if (!char.IsControl(typed))
                    {
                        BeginInvoke(new Action(() => Owner?.AfterKeyPress(typed)));
                    }
                }
            }

            /// <summary>Freezes drawing, events, selection and scroll position while the colouring changes.</summary>
            public IDisposable BeginUpdate()
            {
                return new UpdateScope(this);
            }

            private IntPtr Send(int message, IntPtr wParam, IntPtr lParam)
            {
                if (!Native || !IsHandleCreated)
                {
                    return IntPtr.Zero;
                }

                try
                {
                    return SendMessage(Handle, message, wParam, lParam);
                }
                catch (Exception ex) when (ex is DllNotFoundException || ex is EntryPointNotFoundException)
                {
                    return IntPtr.Zero;
                }
            }

            private Point GetScrollPos()
            {
                var point = new NativePoint();
                if (Native && IsHandleCreated)
                {
                    try
                    {
                        SendMessage(Handle, EmGetScrollPos, IntPtr.Zero, ref point);
                    }
                    catch (Exception ex) when (ex is DllNotFoundException || ex is EntryPointNotFoundException)
                    {
                    }
                }

                return new Point(point.X, point.Y);
            }

            private void SetScrollPos(Point position)
            {
                var point = new NativePoint { X = position.X, Y = position.Y };
                if (Native && IsHandleCreated)
                {
                    try
                    {
                        SendMessage(Handle, EmSetScrollPos, IntPtr.Zero, ref point);
                    }
                    catch (Exception ex) when (ex is DllNotFoundException || ex is EntryPointNotFoundException)
                    {
                    }
                }
            }

            [DllImport("user32.dll")]
            private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

            [DllImport("user32.dll")]
            private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, ref NativePoint lParam);

            [StructLayout(LayoutKind.Sequential)]
            private struct NativePoint
            {
                public int X;
                public int Y;
            }

            private sealed class UpdateScope : IDisposable
            {
                private readonly EditorTextBox _box;
                private readonly int _selectionStart;
                private readonly int _selectionLength;
                private readonly Point _scroll;
                private readonly IntPtr _eventMask;

                public UpdateScope(EditorTextBox box)
                {
                    _box = box;
                    _box.Suppress = true;
                    _selectionStart = box.SelectionStart;
                    _selectionLength = box.SelectionLength;
                    _scroll = box.GetScrollPos();
                    box.Send(WmSetRedraw, IntPtr.Zero, IntPtr.Zero);
                    _eventMask = box.Send(EmSetEventMask, IntPtr.Zero, IntPtr.Zero);
                }

                public void Dispose()
                {
                    _box.Select(_selectionStart, _selectionLength);
                    _box.SetScrollPos(_scroll);
                    _box.Send(EmSetEventMask, IntPtr.Zero, _eventMask);
                    _box.Send(WmSetRedraw, (IntPtr)1, IntPtr.Zero);
                    _box.Suppress = false;
                    _box.Invalidate();
                }
            }
        }

        /// <summary>Draws the line numbers of the visible lines next to the text box.</summary>
        private sealed class LineNumberGutter : Control
        {
            private readonly RichTextBox _box;
            private int _digits = 2;

            public LineNumberGutter(RichTextBox box)
            {
                _box = box;
                SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
                BackColor = AppTheme.SurfaceHover;
                ForeColor = AppTheme.TextMuted;
                Font = AppTheme.MonospaceFont;
                TabStop = false;
            }

            public void UpdateWidth(int lines)
            {
                int digits = Math.Max(2, lines.ToString(CultureInfo.InvariantCulture).Length);
                if (digits != _digits)
                {
                    _digits = digits;
                    Width = TextRenderer.MeasureText(new string('9', digits), Font).Width + UiScale.Px(14);
                }
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                e.Graphics.Clear(BackColor);
                using (var border = new Pen(AppTheme.Border))
                {
                    e.Graphics.DrawLine(border, Width - 1, 0, Width - 1, Height);
                }

                if (!_box.IsHandleCreated)
                {
                    return;
                }

                int firstIndex = _box.GetCharIndexFromPosition(new Point(0, 0));
                int line = _box.GetLineFromCharIndex(firstIndex);
                int lineHeight = _box.Font.Height;
                int caretLine = _box.GetLineFromCharIndex(_box.SelectionStart);
                int total = _box.GetLineFromCharIndex(_box.TextLength) + 1;
                while (line < total)
                {
                    int index = _box.GetFirstCharIndexFromLine(line);
                    if (index < 0)
                    {
                        break;
                    }

                    int y = _box.GetPositionFromCharIndex(index).Y + _box.Top - Top;
                    if (y > Height)
                    {
                        break;
                    }

                    var bounds = new Rectangle(0, y, Width - UiScale.Px(6), lineHeight);
                    TextRenderer.DrawText(e.Graphics, (line + 1).ToString(CultureInfo.InvariantCulture), Font, bounds,
                        line == caretLine ? AppTheme.TextPrimary : ForeColor, TextFormatFlags.Right | TextFormatFlags.Top | TextFormatFlags.NoPadding);
                    line++;
                }
            }
        }
    }
}

using System;
using System.Collections.Generic;

namespace DatabaseBackupRestoreTool.Business.SqlText
{
    /// <summary>How an edit was made; consecutive edits of the same kind are undone together.</summary>
    public enum SqlEditKind
    {
        /// <summary>Paste, cut, a command (comment, format, replace...): always its own undo step.</summary>
        Other,

        /// <summary>Typing letters, digits and punctuation.</summary>
        Typing,

        /// <summary>Typing spaces.</summary>
        Space,

        /// <summary>Backspace and Delete.</summary>
        Deleting
    }

    /// <summary>The text of the editor at one point, and where the caret should be when it comes back.</summary>
    public sealed class SqlEditSnapshot
    {
        public SqlEditSnapshot(string text, int caret)
        {
            Text = text ?? string.Empty;
            Caret = Math.Max(0, Math.Min(caret, Text.Length));
        }

        public string Text { get; }

        public int Caret { get; }
    }

    /// <summary>
    /// Undo and redo for the SQL editor, independent of the text box (whose own undo also records the colouring and
    /// is switched off). Keeps whole-text snapshots: consecutive typing of the same kind within a short time forms one
    /// step; a line break, a pause, a different kind of edit or a command starts a new step. Bounded by
    /// <see cref="MaxSteps"/> and <see cref="MaxTotalChars"/> (the oldest steps are dropped).
    /// </summary>
    public sealed class SqlEditHistory
    {
        public const int MaxSteps = 200;
        public const long MaxTotalChars = 50L * 1024 * 1024;
        public static readonly TimeSpan GroupWindow = TimeSpan.FromSeconds(1.5);

        private readonly LinkedList<SqlEditSnapshot> _undo = new LinkedList<SqlEditSnapshot>();
        private readonly Stack<SqlEditSnapshot> _redo = new Stack<SqlEditSnapshot>();
        private SqlEditKind _lastKind = SqlEditKind.Other;
        private DateTime _lastEditUtc = DateTime.MinValue;
        private long _undoChars;

        public bool CanUndo => _undo.Count > 0;

        public bool CanRedo => _redo.Count > 0;

        public int UndoCount => _undo.Count;

        /// <summary>
        /// Called before an edit is applied, with the text and caret before it. Returns true when a new undo step was
        /// started (false: the edit joins the current step).
        /// </summary>
        public bool Record(string textBefore, int caretBefore, SqlEditKind kind, DateTime utcNow, bool lineBreak = false)
        {
            _redo.Clear();
            bool join = kind != SqlEditKind.Other && kind == _lastKind && !lineBreak && _undo.Count > 0 && utcNow - _lastEditUtc <= GroupWindow;
            _lastKind = lineBreak ? SqlEditKind.Other : kind;
            _lastEditUtc = utcNow;
            if (join)
            {
                return false;
            }

            Push(new SqlEditSnapshot(textBefore, caretBefore));
            return true;
        }

        /// <summary>Ends the current step: the next edit starts a new one (after a caret move, for example).</summary>
        public void Break()
        {
            _lastKind = SqlEditKind.Other;
        }

        /// <summary>The snapshot to go back to, or null; <paramref name="current"/> becomes redoable.</summary>
        public SqlEditSnapshot Undo(SqlEditSnapshot current)
        {
            if (_undo.Count == 0)
            {
                return null;
            }

            SqlEditSnapshot previous = _undo.Last.Value;
            _undo.RemoveLast();
            _undoChars -= previous.Text.Length;
            _redo.Push(current);
            _lastKind = SqlEditKind.Other;
            return new SqlEditSnapshot(previous.Text, CaretAfterChange(current.Text, previous.Text));
        }

        /// <summary>The snapshot to go forward to, or null; <paramref name="current"/> becomes undoable.</summary>
        public SqlEditSnapshot Redo(SqlEditSnapshot current)
        {
            if (_redo.Count == 0)
            {
                return null;
            }

            SqlEditSnapshot next = _redo.Pop();
            Push(current);
            _lastKind = SqlEditKind.Other;
            return new SqlEditSnapshot(next.Text, CaretAfterChange(current.Text, next.Text));
        }

        public void Clear()
        {
            _undo.Clear();
            _redo.Clear();
            _undoChars = 0;
            _lastKind = SqlEditKind.Other;
        }

        private void Push(SqlEditSnapshot snapshot)
        {
            _undo.AddLast(snapshot);
            _undoChars += snapshot.Text.Length;
            while (_undo.Count > 1 && (_undo.Count > MaxSteps || _undoChars > MaxTotalChars))
            {
                _undoChars -= _undo.First.Value.Text.Length;
                _undo.RemoveFirst();
            }
        }

        /// <summary>The caret after going from <paramref name="from"/> to <paramref name="to"/>: the end of the changed part.</summary>
        internal static int CaretAfterChange(string from, string to)
        {
            SqlTextChange change = SqlTextChange.Between(from, to);
            return change.Start + change.NewText.Length;
        }
    }

    /// <summary>The smallest single replacement that turns one text into another (common prefix and suffix kept).</summary>
    public struct SqlTextChange
    {
        public SqlTextChange(int start, int oldLength, string newText)
        {
            Start = start;
            OldLength = oldLength;
            NewText = newText ?? string.Empty;
        }

        public int Start { get; }

        /// <summary>Characters of the old text replaced, from <see cref="Start"/>.</summary>
        public int OldLength { get; }

        public string NewText { get; }

        public bool IsEmpty => OldLength == 0 && NewText.Length == 0;

        public static SqlTextChange Between(string oldText, string newText)
        {
            oldText = oldText ?? string.Empty;
            newText = newText ?? string.Empty;
            int max = Math.Min(oldText.Length, newText.Length);
            int prefix = 0;
            while (prefix < max && oldText[prefix] == newText[prefix])
            {
                prefix++;
            }

            int suffix = 0;
            while (suffix < max - prefix && oldText[oldText.Length - 1 - suffix] == newText[newText.Length - 1 - suffix])
            {
                suffix++;
            }

            return new SqlTextChange(prefix, oldText.Length - prefix - suffix, newText.Substring(prefix, newText.Length - prefix - suffix));
        }

        public string ApplyTo(string text)
        {
            return text.Substring(0, Start) + NewText + text.Substring(Start + OldLength);
        }
    }
}

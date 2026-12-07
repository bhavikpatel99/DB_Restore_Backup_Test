using System;
using DatabaseBackupRestoreTool.Business.SqlText;
using NUnit.Framework;

namespace DatabaseBackupRestoreTool.Tests.Business
{
    [TestFixture]
    public class SqlEditHistoryTests
    {
        private static readonly DateTime T0 = new DateTime(2026, 12, 7, 10, 0, 0, DateTimeKind.Utc);

        [Test]
        public void Typing_within_the_group_window_is_one_step()
        {
            var history = new SqlEditHistory();
            Assert.That(history.Record("", 0, SqlEditKind.Typing, T0), Is.True);
            Assert.That(history.Record("S", 1, SqlEditKind.Typing, T0.AddMilliseconds(200)), Is.False);
            Assert.That(history.Record("SE", 2, SqlEditKind.Typing, T0.AddMilliseconds(400)), Is.False);

            SqlEditSnapshot back = history.Undo(new SqlEditSnapshot("SEL", 3));

            Assert.That(back.Text, Is.EqualTo(""));
            Assert.That(history.CanUndo, Is.False);
            Assert.That(history.CanRedo, Is.True);
        }

        [Test]
        public void A_pause_a_line_break_or_another_kind_starts_a_new_step()
        {
            var history = new SqlEditHistory();
            history.Record("", 0, SqlEditKind.Typing, T0);
            Assert.That(history.Record("a", 1, SqlEditKind.Typing, T0.AddSeconds(5)), Is.True);
            Assert.That(history.Record("ab", 2, SqlEditKind.Space, T0.AddSeconds(5.1)), Is.True);
            Assert.That(history.Record("ab ", 3, SqlEditKind.Typing, T0.AddSeconds(5.2), lineBreak: true), Is.True);
            Assert.That(history.Record("ab \n", 4, SqlEditKind.Typing, T0.AddSeconds(5.3)), Is.True);
            Assert.That(history.Record("ab \nc", 5, SqlEditKind.Other, T0.AddSeconds(5.4)), Is.True);
            Assert.That(history.Record("x", 1, SqlEditKind.Other, T0.AddSeconds(5.5)), Is.True);
            Assert.That(history.UndoCount, Is.EqualTo(7));
        }

        [Test]
        public void Undo_and_redo_restore_text_and_put_the_caret_after_the_change()
        {
            var history = new SqlEditHistory();
            history.Record("SELECT 1 FROM t", 0, SqlEditKind.Other, T0);

            SqlEditSnapshot back = history.Undo(new SqlEditSnapshot("SELECT 1, 2 FROM t", 11));
            Assert.That(back.Text, Is.EqualTo("SELECT 1 FROM t"));
            Assert.That(back.Caret, Is.EqualTo(8));

            SqlEditSnapshot forward = history.Redo(back);
            Assert.That(forward.Text, Is.EqualTo("SELECT 1, 2 FROM t"));
            Assert.That(forward.Caret, Is.EqualTo(11));
            Assert.That(history.CanUndo, Is.True);
            Assert.That(history.CanRedo, Is.False);
        }

        [Test]
        public void A_new_edit_clears_redo_and_the_history_is_bounded()
        {
            var history = new SqlEditHistory();
            history.Record("a", 1, SqlEditKind.Other, T0);
            history.Undo(new SqlEditSnapshot("ab", 2));
            history.Record("a", 1, SqlEditKind.Other, T0);
            Assert.That(history.CanRedo, Is.False);

            for (int i = 0; i < SqlEditHistory.MaxSteps + 50; i++)
            {
                history.Record("text " + i, 0, SqlEditKind.Other, T0);
            }

            Assert.That(history.UndoCount, Is.EqualTo(SqlEditHistory.MaxSteps));
        }

        [TestCase("SELECT 1", "SELECT 1", 8, 0, "")]
        [TestCase("SELECT 1", "SELECT 12", 8, 0, "2")]
        [TestCase("SELECT a FROM t", "SELECT b FROM t", 7, 1, "b")]
        [TestCase("aaa", "aa", 2, 1, "")]
        [TestCase("", "x", 0, 0, "x")]
        public void Text_change_is_the_smallest_replacement(string before, string after, int start, int oldLength, string newText)
        {
            SqlTextChange change = SqlTextChange.Between(before, after);

            Assert.That(change.Start, Is.EqualTo(start));
            Assert.That(change.OldLength, Is.EqualTo(oldLength));
            Assert.That(change.NewText, Is.EqualTo(newText));
            Assert.That(change.ApplyTo(before), Is.EqualTo(after));
        }
    }
}

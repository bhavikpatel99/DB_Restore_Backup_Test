using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace DatabaseBackupRestoreTool.Business.Services
{
    /// <summary>Line-based diff (longest common subsequence) producing unified-diff text.</summary>
    public static class TextDiff
    {
        /// <summary>Upper bound for oldLines × newLines (keeps memory around 16 MB).</summary>
        public const long MaxCells = 4000000;

        public sealed class Result
        {
            public bool TooLarge { get; set; }
            public int Added { get; set; }
            public int Removed { get; set; }
            public string Unified { get; set; }
        }

        public static string[] SplitLines(string text)
        {
            return (text ?? string.Empty).Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
        }

        public static Result Unified(string[] oldLines, string[] newLines, string oldLabel, string newLabel, int context = 3)
        {
            int n = oldLines.Length;
            int m = newLines.Length;
            if ((long)n * m > MaxCells)
            {
                return new Result { TooLarge = true };
            }

            // lcs[i, j] = length of the LCS of oldLines[i..] and newLines[j..]
            var lcs = new int[n + 1, m + 1];
            for (int i = n - 1; i >= 0; i--)
            {
                for (int j = m - 1; j >= 0; j--)
                {
                    lcs[i, j] = string.Equals(oldLines[i], newLines[j], StringComparison.Ordinal)
                        ? lcs[i + 1, j + 1] + 1
                        : Math.Max(lcs[i + 1, j], lcs[i, j + 1]);
                }
            }

            var ops = new List<KeyValuePair<char, string>>();
            int a = 0;
            int b = 0;
            while (a < n && b < m)
            {
                if (string.Equals(oldLines[a], newLines[b], StringComparison.Ordinal))
                {
                    ops.Add(new KeyValuePair<char, string>(' ', oldLines[a]));
                    a++;
                    b++;
                }
                else if (lcs[a + 1, b] >= lcs[a, b + 1])
                {
                    ops.Add(new KeyValuePair<char, string>('-', oldLines[a++]));
                }
                else
                {
                    ops.Add(new KeyValuePair<char, string>('+', newLines[b++]));
                }
            }

            while (a < n)
            {
                ops.Add(new KeyValuePair<char, string>('-', oldLines[a++]));
            }

            while (b < m)
            {
                ops.Add(new KeyValuePair<char, string>('+', newLines[b++]));
            }

            int added;
            int removed;
            string unified = Format(ops, oldLabel, newLabel, context, out added, out removed);
            return new Result { Unified = unified, Added = added, Removed = removed };
        }

        private static string Format(List<KeyValuePair<char, string>> ops, string oldLabel, string newLabel, int context, out int added, out int removed)
        {
            added = 0;
            removed = 0;
            var text = new StringBuilder();
            text.Append("--- ").AppendLine(oldLabel);
            text.Append("+++ ").AppendLine(newLabel);

            int index = 0;
            int oldLine = 1;
            int newLine = 1;
            while (index < ops.Count)
            {
                // Find the next change.
                int change = index;
                while (change < ops.Count && ops[change].Key == ' ')
                {
                    change++;
                }

                if (change >= ops.Count)
                {
                    break;
                }

                int start = Math.Max(index, change - context);
                for (int k = index; k < start; k++)
                {
                    oldLine++;
                    newLine++;
                }

                // Extend the hunk while changes are within 2 * context lines of each other.
                int end = change;
                int lastChange = change;
                while (end < ops.Count)
                {
                    if (ops[end].Key != ' ')
                    {
                        lastChange = end;
                    }
                    else if (end - lastChange > 2 * context)
                    {
                        break;
                    }

                    end++;
                }

                end = Math.Min(ops.Count, lastChange + context + 1);
                int oldCount = 0;
                int newCount = 0;
                for (int k = start; k < end; k++)
                {
                    if (ops[k].Key != '+') oldCount++;
                    if (ops[k].Key != '-') newCount++;
                }

                text.AppendFormat(CultureInfo.InvariantCulture, "@@ -{0},{1} +{2},{3} @@", oldLine, oldCount, newLine, newCount).AppendLine();
                for (int k = start; k < end; k++)
                {
                    text.Append(ops[k].Key).AppendLine(ops[k].Value);
                    if (ops[k].Key == '+') added++;
                    if (ops[k].Key == '-') removed++;
                }

                oldLine += oldCount;
                newLine += newCount;
                index = end;
            }

            return text.ToString();
        }
    }
}

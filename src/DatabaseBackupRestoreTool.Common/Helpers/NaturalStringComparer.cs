using System;
using System.Collections.Generic;
using System.Globalization;

namespace DatabaseBackupRestoreTool.Common.Helpers
{
    /// <summary>
    /// Case-insensitive "natural" ordering: runs of digits compare by numeric value, so "2_Seed.sql" sorts before
    /// "10_Seed.sql". Ties are broken ordinally, which keeps the order fully deterministic.
    /// </summary>
    public sealed class NaturalStringComparer : IComparer<string>
    {
        public static NaturalStringComparer Instance { get; } = new NaturalStringComparer();

        public int Compare(string x, string y)
        {
            if (ReferenceEquals(x, y))
            {
                return 0;
            }

            if (x == null)
            {
                return -1;
            }

            if (y == null)
            {
                return 1;
            }

            int i = 0;
            int j = 0;
            while (i < x.Length && j < y.Length)
            {
                if (char.IsDigit(x[i]) && char.IsDigit(y[j]))
                {
                    int startX = i;
                    int startY = j;
                    while (i < x.Length && char.IsDigit(x[i])) i++;
                    while (j < y.Length && char.IsDigit(y[j])) j++;
                    string numberX = x.Substring(startX, i - startX).TrimStart('0');
                    string numberY = y.Substring(startY, j - startY).TrimStart('0');
                    if (numberX.Length != numberY.Length)
                    {
                        return numberX.Length.CompareTo(numberY.Length);
                    }

                    int digits = string.CompareOrdinal(numberX, numberY);
                    if (digits != 0)
                    {
                        return digits;
                    }

                    continue;
                }

                int chars = char.ToUpperInvariant(x[i]).CompareTo(char.ToUpperInvariant(y[j]));
                if (chars != 0)
                {
                    return chars;
                }

                i++;
                j++;
            }

            int length = (x.Length - i).CompareTo(y.Length - j);
            return length != 0 ? length : string.CompareOrdinal(x, y);
        }
    }
}

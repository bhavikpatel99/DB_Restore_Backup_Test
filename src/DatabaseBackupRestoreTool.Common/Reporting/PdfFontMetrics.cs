using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace DatabaseBackupRestoreTool.Common.Reporting
{
    /// <summary>The three standard PDF fonts used by the PDF report, with WinAnsiEncoding (Windows-1252).</summary>
    internal enum PdfFont
    {
        Regular,
        Bold,
        Mono
    }

    /// <summary>
    /// Character widths (1/1000 em) of the standard Helvetica and Helvetica-Bold fonts for the Windows-1252 bytes 32-255
    /// (Adobe font metrics); Courier is 600 for every character. Text is encoded to Windows-1252 by
    /// <see cref="Encode"/>; characters outside it become '?'.
    /// </summary>
    internal static class PdfFontMetrics
    {
        private static readonly short[] Helvetica =
        {
            278, 278, 355, 556, 556, 889, 667, 191, 333, 333, 389, 584, 278, 333, 278, 278,
            556, 556, 556, 556, 556, 556, 556, 556, 556, 556, 278, 278, 584, 584, 584, 556,
            1015, 667, 667, 722, 722, 667, 611, 778, 722, 278, 500, 667, 556, 833, 722, 778,
            667, 778, 722, 667, 611, 722, 667, 944, 667, 667, 611, 278, 278, 278, 469, 556,
            333, 556, 556, 500, 556, 556, 278, 556, 556, 222, 222, 500, 222, 833, 556, 556,
            556, 556, 333, 500, 278, 556, 500, 722, 500, 500, 500, 334, 260, 334, 584, 761,
            556, 0, 222, 556, 333, 1000, 556, 556, 333, 1000, 667, 333, 1000, 0, 611, 0,
            0, 222, 222, 333, 333, 350, 556, 1000, 333, 1000, 500, 333, 944, 0, 500, 667,
            278, 333, 556, 556, 556, 556, 260, 556, 333, 737, 370, 556, 584, 333, 737, 333,
            400, 584, 333, 333, 333, 556, 537, 278, 333, 333, 365, 556, 834, 834, 834, 611,
            667, 667, 667, 667, 667, 667, 1000, 722, 667, 667, 667, 667, 278, 278, 278, 278,
            722, 722, 778, 778, 778, 778, 778, 584, 778, 722, 722, 722, 722, 667, 667, 611,
            556, 556, 556, 556, 556, 556, 889, 500, 556, 556, 556, 556, 278, 278, 278, 278,
            556, 556, 556, 556, 556, 556, 556, 584, 611, 556, 556, 556, 556, 500, 556, 500
        };

        private static readonly short[] HelveticaBold =
        {
            278, 333, 474, 556, 556, 889, 722, 238, 333, 333, 389, 584, 278, 333, 278, 278,
            556, 556, 556, 556, 556, 556, 556, 556, 556, 556, 333, 333, 584, 584, 584, 611,
            975, 722, 722, 722, 722, 667, 611, 778, 722, 278, 556, 722, 611, 833, 722, 778,
            667, 778, 722, 667, 611, 722, 667, 944, 667, 667, 611, 333, 278, 333, 584, 556,
            333, 556, 611, 556, 611, 556, 333, 611, 611, 278, 278, 556, 278, 889, 611, 611,
            611, 611, 389, 556, 333, 611, 556, 778, 556, 556, 500, 389, 280, 389, 584, 761,
            556, 0, 278, 556, 500, 1000, 556, 556, 333, 1000, 667, 333, 1000, 0, 611, 0,
            0, 278, 278, 500, 500, 350, 556, 1000, 333, 1000, 556, 333, 944, 0, 500, 667,
            278, 333, 556, 556, 556, 556, 280, 556, 333, 737, 370, 556, 584, 333, 737, 333,
            400, 584, 333, 333, 333, 611, 556, 278, 333, 333, 365, 556, 834, 834, 834, 611,
            722, 722, 722, 722, 722, 722, 1000, 722, 667, 667, 667, 667, 278, 278, 278, 278,
            722, 722, 778, 778, 778, 778, 778, 584, 778, 722, 722, 722, 722, 667, 667, 611,
            556, 556, 556, 556, 556, 556, 889, 556, 556, 556, 556, 556, 278, 278, 278, 278,
            611, 611, 611, 611, 611, 611, 611, 584, 611, 611, 611, 611, 611, 556, 611, 556
        };

        /// <summary>Unicode characters of the Windows-1252 bytes 0x80-0x9F (0 = undefined).</summary>
        private static readonly char[] HighBlock =
        {
            '€', '\0', '‚', 'ƒ', '„', '…', '†', '‡', 'ˆ', '‰', 'Š', '‹', 'Œ', '\0', 'Ž', '\0',
            '\0', '‘', '’', '“', '”', '•', '–', '—', '˜', '™', 'š', '›', 'œ', '\0', 'ž', 'Ÿ'
        };

        private static readonly Dictionary<char, byte> HighMap = BuildHighMap();

        private static Dictionary<char, byte> BuildHighMap()
        {
            var map = new Dictionary<char, byte>();
            for (int i = 0; i < HighBlock.Length; i++)
            {
                if (HighBlock[i] != '\0')
                {
                    map[HighBlock[i]] = (byte)(0x80 + i);
                }
            }

            return map;
        }

        /// <summary>Windows-1252 bytes of the text; tabs become a space, other control and unmapped characters '?'.</summary>
        public static byte[] Encode(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return new byte[0];
            }

            var bytes = new List<byte>(text.Length);
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                byte mapped;
                if (c == '\t')
                {
                    bytes.Add(0x20);
                }
                else if ((c >= 0x20 && c < 0x7F) || (c >= 0xA0 && c <= 0xFF))
                {
                    bytes.Add((byte)c);
                }
                else if (HighMap.TryGetValue(c, out mapped))
                {
                    bytes.Add(mapped);
                }
                else
                {
                    if (char.IsHighSurrogate(c) && i + 1 < text.Length && char.IsLowSurrogate(text[i + 1]))
                    {
                        i++;
                    }

                    bytes.Add((byte)'?');
                }
            }

            return bytes.ToArray();
        }

        /// <summary>The text as it will appear (characters that cannot be shown replaced by '?'); line breaks are kept as '\n'.</summary>
        public static string Normalize(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return string.Empty;
            }

            string unified = text.Replace("\r\n", "\n").Replace('\r', '\n');
            return unified.IndexOf('\n') < 0 ? NormalizeLine(unified) : string.Join("\n", unified.Split('\n').Select(NormalizeLine));
        }

        private static string NormalizeLine(string text)
        {
            byte[] bytes = Encode(text);
            var builder = new StringBuilder(bytes.Length);
            foreach (byte b in bytes)
            {
                builder.Append(b >= 0x80 && b <= 0x9F ? HighBlock[b - 0x80] : (char)b);
            }

            return builder.ToString();
        }

        /// <summary>Width in points of already normalized text.</summary>
        public static float Width(string text, PdfFont font, float size)
        {
            if (string.IsNullOrEmpty(text))
            {
                return 0f;
            }

            if (font == PdfFont.Mono)
            {
                return text.Length * 600f * size / 1000f;
            }

            short[] widths = font == PdfFont.Bold ? HelveticaBold : Helvetica;
            int total = 0;
            foreach (byte b in Encode(text))
            {
                total += b >= 32 ? widths[b - 32] : 0;
            }

            return total * size / 1000f;
        }
    }
}

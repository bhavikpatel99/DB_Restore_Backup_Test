using System.Text;

namespace DatabaseBackupRestoreTool.Common.Helpers
{
    /// <summary>Decoded text plus the detected encoding.</summary>
    public sealed class DecodedText
    {
        public DecodedText(string text, string encodingName, bool hasByteOrderMark)
        {
            Text = text;
            EncodingName = encodingName;
            HasByteOrderMark = hasByteOrderMark;
        }

        public string Text { get; }
        public string EncodingName { get; }
        public bool HasByteOrderMark { get; }
    }

    /// <summary>
    /// Decodes SQL script bytes: UTF-8 / UTF-16 LE / UTF-16 BE / UTF-32 with BOM; otherwise strict UTF-8,
    /// falling back to Windows-1252 (the common encoding of scripts saved by older SSMS versions).
    /// </summary>
    public static class TextFileDecoder
    {
        public static DecodedText Decode(byte[] bytes)
        {
            Guard.NotNull(bytes, nameof(bytes));
            if (bytes.Length >= 4 && bytes[0] == 0xFF && bytes[1] == 0xFE && bytes[2] == 0 && bytes[3] == 0)
            {
                return new DecodedText(new UTF32Encoding(false, true).GetString(bytes, 4, bytes.Length - 4), "UTF-32 LE (BOM)", true);
            }

            if (bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF)
            {
                return new DecodedText(new UTF8Encoding(false).GetString(bytes, 3, bytes.Length - 3), "UTF-8 (BOM)", true);
            }

            if (bytes.Length >= 2 && bytes[0] == 0xFF && bytes[1] == 0xFE)
            {
                return new DecodedText(Encoding.Unicode.GetString(bytes, 2, bytes.Length - 2), "UTF-16 LE (BOM)", true);
            }

            if (bytes.Length >= 2 && bytes[0] == 0xFE && bytes[1] == 0xFF)
            {
                return new DecodedText(Encoding.BigEndianUnicode.GetString(bytes, 2, bytes.Length - 2), "UTF-16 BE (BOM)", true);
            }

            try
            {
                return new DecodedText(new UTF8Encoding(false, true).GetString(bytes), "UTF-8", false);
            }
            catch (DecoderFallbackException)
            {
                return new DecodedText(Encoding.GetEncoding(1252).GetString(bytes), "Windows-1252", false);
            }
        }
    }
}

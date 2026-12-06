using System.Text.RegularExpressions;

namespace DatabaseBackupRestoreTool.Common.Helpers
{
    /// <summary>
    /// Removes row data from SQL Server error text before it is stored, audited, logged or reported.
    /// Some errors quote the offending values (duplicate keys 2627/2601, truncation 2628, conversion 245/8114);
    /// the row range and the hint tell the user where to look instead.
    /// </summary>
    public static class DataValueRedactor
    {
        public const string Hidden = "(value hidden)";

        private static readonly Regex DuplicateKey = new Regex(@"The duplicate key value is \(.*\)", RegexOptions.Singleline | RegexOptions.CultureInvariant);

        private static readonly Regex Truncated = new Regex(@"Truncated value: '.*'", RegexOptions.Singleline | RegexOptions.CultureInvariant);

        private static readonly Regex ConvertingValue = new Regex(@"\bvalue '(?:[^']|'')*'", RegexOptions.CultureInvariant);

        public static string Redact(string message)
        {
            if (string.IsNullOrEmpty(message))
            {
                return message;
            }

            string text = DuplicateKey.Replace(message, "The duplicate key value is " + Hidden);
            text = Truncated.Replace(text, "Truncated value: " + Hidden);
            return ConvertingValue.Replace(text, "value " + Hidden);
        }
    }
}

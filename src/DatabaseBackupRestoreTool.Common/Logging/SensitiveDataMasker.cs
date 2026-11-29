using System.Text.RegularExpressions;
using DatabaseBackupRestoreTool.Common.Constants;

namespace DatabaseBackupRestoreTool.Common.Logging
{
    /// <summary>
    /// Regex-based secret masking applied to every log message, log argument, exception text and
    /// audit detail. It is a safety net: code must still never pass secrets to the logger on purpose.
    /// Covered patterns:
    /// <list type="bullet">
    /// <item>Connection-string keys: Password=, Pwd=, User Password=</item>
    /// <item>JSON properties: "password", "token", "access_token", "secret", "apiKey", ...</item>
    /// <item>key=value / key: value pairs for token, access_token, api_key, secret, client_secret</item>
    /// <item>HTTP Authorization headers (Bearer / token / Basic)</item>
    /// <item>GitHub tokens (ghp_, gho_, ghu_, ghs_, ghr_, github_pat_)</item>
    /// <item>Credentials embedded in URLs (https://user:secret@host)</item>
    /// </list>
    /// </summary>
    public sealed class SensitiveDataMasker : ISensitiveDataMasker
    {
        private const RegexOptions Options = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Compiled;
        private const string Replacement = AppConstants.MaskedValue;

        private static readonly Regex JsonSecretProperty = new Regex(
            "(\"(?:password|pwd|passwd|token|access_token|refresh_token|secret|client_secret|api_?key|authorization)\"\\s*:\\s*)\"(?:[^\"\\\\]|\\\\.)*\"",
            Options);

        private static readonly Regex ConnectionStringPassword = new Regex(
            "\\b((?:user\\s+)?password|pwd)(\\s*=\\s*)(\"[^\"]*\"|'[^']*'|[^;]*)",
            Options);

        private static readonly Regex KeyValueSecret = new Regex(
            "\\b(access[_-]?token|refresh[_-]?token|token|api[_-]?key|client[_-]?secret|secret)(\\s*[:=]\\s*)(\"[^\"]*\"|'[^']*'|[^\\s;,&\"']+)",
            Options);

        private static readonly Regex AuthorizationHeader = new Regex(
            "\\b(authorization\\s*:\\s*(?:bearer|token|basic)\\s+)[^\\s\"']+",
            Options);

        private static readonly Regex GitHubToken = new Regex(
            "\\b(?:gh[pousr]_[A-Za-z0-9]{20,}|github_pat_[A-Za-z0-9_]{20,})\\b",
            Options);

        private static readonly Regex UrlCredentials = new Regex(
            "\\b([a-z][a-z0-9+.-]*://)[^/\\s:@]+:[^/\\s@]+@",
            Options);

        public static SensitiveDataMasker Instance { get; } = new SensitiveDataMasker();

        public string Mask(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return text;
            }

            string result = JsonSecretProperty.Replace(text, "$1\"" + Replacement + "\"");
            result = ConnectionStringPassword.Replace(result, "$1$2" + Replacement);
            result = AuthorizationHeader.Replace(result, "$1" + Replacement);
            result = GitHubToken.Replace(result, Replacement);
            result = UrlCredentials.Replace(result, "$1" + Replacement + "@");
            result = KeyValueSecret.Replace(result, "$1$2" + Replacement);
            return result;
        }
    }
}

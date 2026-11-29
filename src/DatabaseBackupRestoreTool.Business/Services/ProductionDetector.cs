using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using DatabaseBackupRestoreTool.Business.Interfaces;
using DatabaseBackupRestoreTool.Business.Models;
using DatabaseBackupRestoreTool.Common.Configuration;
using DatabaseBackupRestoreTool.Common.Helpers;
using DatabaseBackupRestoreTool.Common.Models;

namespace DatabaseBackupRestoreTool.Business.Services
{
    /// <summary>
    /// A connection is production when its environment is Production, or when a configured pattern
    /// (ProductionNamePatterns, e.g. "prod,prd,live,production") matches a word of the server, instance,
    /// database or profile name. Words are split on punctuation, digits and camel case. A word matches
    /// when it equals the pattern, has at most <see cref="MaxPrefixLength"/> letters before it ("SQLPROD"),
    /// or is followed by a technical suffix such as DB or SQL ("PRODDB"). So "SQLPROD01", "PRODDB",
    /// "RecruitmentDB_Prod" and "ProductionDb" match, while "Products", "ProductCatalog", "Livery" and
    /// "Delivered" do not.
    /// </summary>
    public sealed class ProductionDetector : IProductionDetector
    {
        /// <summary>Letters allowed before a pattern inside one word (e.g. "SQL" in "SQLPROD").</summary>
        public const int MaxPrefixLength = 3;

        private static readonly string[] TechnicalSuffixes = { "DB", "SQL", "SRV", "SVR" };

        private readonly IReadOnlyList<string> _patterns;

        public ProductionDetector(AppSettings settings)
        {
            Guard.NotNull(settings, nameof(settings));
            _patterns = (settings.ProductionNamePatterns ?? new string[0])
                .Where(p => !string.IsNullOrWhiteSpace(p))
                .Select(p => p.Trim().ToUpperInvariant())
                .ToArray();
        }

        public ProductionAssessment Assess(ConnectionSettings settings, ServerConnectionInfo serverInfo = null)
        {
            Guard.NotNull(settings, nameof(settings));
            var assessment = new ProductionAssessment { DeclaredProduction = settings.Environment == DatabaseEnvironment.Production };

            var candidates = new[]
            {
                settings.ServerName,
                settings.InstanceName,
                settings.DatabaseName,
                settings.ProfileName,
                serverInfo == null ? null : serverInfo.ServerName,
                serverInfo == null ? null : serverInfo.DatabaseName
            };

            foreach (string candidate in candidates.Where(c => !string.IsNullOrWhiteSpace(c)))
            {
                string pattern = FindPattern(candidate);
                if (pattern != null)
                {
                    assessment.MatchedPattern = pattern.ToLowerInvariant();
                    assessment.MatchedValue = candidate.Trim();
                    break;
                }
            }

            return assessment;
        }

        private string FindPattern(string value)
        {
            foreach (string word in SplitWords(value))
            {
                foreach (string pattern in _patterns)
                {
                    if (word == pattern
                        || (word.EndsWith(pattern, StringComparison.Ordinal) && word.Length - pattern.Length <= MaxPrefixLength)
                        || (word.StartsWith(pattern, StringComparison.Ordinal) && TechnicalSuffixes.Contains(word.Substring(pattern.Length))))
                    {
                        return pattern;
                    }
                }
            }

            return null;
        }

        /// <summary>Splits on non-letters and on lower-to-upper case changes; returns upper-case words.</summary>
        internal static IEnumerable<string> SplitWords(string value)
        {
            var word = new StringBuilder();
            char previous = '\0';
            foreach (char c in value)
            {
                bool boundary = !char.IsLetter(c) || (char.IsUpper(c) && char.IsLower(previous));
                if (boundary && word.Length > 0)
                {
                    yield return word.ToString().ToUpperInvariant();
                    word.Clear();
                }

                if (char.IsLetter(c))
                {
                    word.Append(c);
                }

                previous = c;
            }

            if (word.Length > 0)
            {
                yield return word.ToString().ToUpperInvariant();
            }
        }
    }
}

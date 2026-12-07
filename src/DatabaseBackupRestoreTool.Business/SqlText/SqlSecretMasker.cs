using System;
using System.Collections.Generic;
using System.Text;
using DatabaseBackupRestoreTool.Common.Constants;
using DatabaseBackupRestoreTool.Common.Logging;

namespace DatabaseBackupRestoreTool.Business.SqlText
{
    /// <summary>
    /// Masks secrets in SQL text before it is kept in the local query history: the literal after PASSWORD, OLD_PASSWORD,
    /// SECRET (and other words that name a password, token or key) and "=", the value of a variable or parameter whose
    /// name contains pass, pwd, secret or token, every literal of a call to a system procedure that takes a password
    /// (sp_addlogin, sp_password, sp_addlinkedsrvlogin, sp_addremotelogin, sp_addapprole, sp_setapprole,
    /// sp_approlepassword), and a hashed 0x password. Then the general <see cref="SensitiveDataMasker"/> rules run
    /// (passwords in connection strings, tokens). The masked text is for reading; a masked password is not recoverable.
    /// </summary>
    public static class SqlSecretMasker
    {
        private static readonly HashSet<string> PasswordProcedures = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "sp_addlogin", "sp_password", "sp_addlinkedsrvlogin", "sp_addremotelogin", "sp_addapprole", "sp_setapprole",
            "sp_approlepassword", "sp_change_users_login", "sp_control_dbmasterkey_password"
        };

        private static readonly string[] SecretWords = { "PASSWORD", "PASSWD", "PWD", "SECRET", "TOKEN", "APIKEY", "API_KEY", "PASS" };

        public static string Mask(string sql)
        {
            if (string.IsNullOrEmpty(sql))
            {
                return sql;
            }

            List<SqlToken> all = SqlLexer.Tokenize(sql);
            List<SqlToken> tokens = SqlLexer.Significant(all);
            var masked = new HashSet<int>();
            bool inPasswordProcedure = false;
            for (int i = 0; i < tokens.Count; i++)
            {
                SqlToken token = tokens[i];
                string value = token.TextOf(sql);
                if (token.Kind == SqlTokenKind.Identifier || token.Kind == SqlTokenKind.QuotedIdentifier)
                {
                    if (PasswordProcedures.Contains(value.Trim('[', ']', '"')))
                    {
                        inPasswordProcedure = true;
                        continue;
                    }
                }

                if (inPasswordProcedure && ((token.Kind == SqlTokenKind.Keyword && !string.Equals(value, "NULL", StringComparison.OrdinalIgnoreCase))
                    || value == ";" || token.Kind == SqlTokenKind.BatchSeparator))
                {
                    inPasswordProcedure = false;
                }

                if (!IsSecretValue(token, value))
                {
                    continue;
                }

                if (inPasswordProcedure || (i >= 2 && tokens[i - 1].TextOf(sql) == "=" && NamesSecret(tokens, sql, i - 2)))
                {
                    masked.Add(token.Start);
                }
            }

            var builder = new StringBuilder(sql.Length);
            foreach (SqlToken token in all)
            {
                string value = token.TextOf(sql);
                if (!masked.Contains(token.Start))
                {
                    builder.Append(value);
                }
                else if (token.Kind == SqlTokenKind.String)
                {
                    builder.Append(value[0] == '\'' ? string.Empty : value.Substring(0, 1)).Append('\'').Append(AppConstants.MaskedValue).Append('\'');
                }
                else
                {
                    builder.Append(AppConstants.MaskedValue);
                }
            }

            return SensitiveDataMasker.Instance.Mask(builder.ToString());
        }

        private static bool IsSecretValue(SqlToken token, string value)
        {
            return token.Kind == SqlTokenKind.String
                || (token.Kind == SqlTokenKind.Number && value.StartsWith("0x", StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>
        /// Looks back from <paramref name="index"/> (the token before "=") for the name the value is assigned to:
        /// PASSWORD = ..., @pwd = ..., DECLARE @pwd nvarchar(50) = ...
        /// </summary>
        private static bool NamesSecret(List<SqlToken> tokens, string sql, int index)
        {
            for (int j = index; j >= 0 && j > index - 8; j--)
            {
                SqlToken token = tokens[j];
                switch (token.Kind)
                {
                    case SqlTokenKind.DataType:
                    case SqlTokenKind.Number:
                        continue;
                    case SqlTokenKind.Punctuation:
                        string value = token.TextOf(sql);
                        if (value == "(" || value == ")")
                        {
                            continue;
                        }

                        return false;
                    case SqlTokenKind.Variable:
                    case SqlTokenKind.Identifier:
                    case SqlTokenKind.QuotedIdentifier:
                    case SqlTokenKind.Keyword:
                        // The first name found (the variable, parameter or option the value is assigned to) decides.
                        return ContainsSecretWord(token.TextOf(sql));
                    default:
                        return false;
                }
            }

            return false;
        }

        private static bool ContainsSecretWord(string name)
        {
            string upper = name.ToUpperInvariant();
            foreach (string word in SecretWords)
            {
                if (upper.IndexOf(word, StringComparison.Ordinal) >= 0)
                {
                    return true;
                }
            }

            return false;
        }
    }
}

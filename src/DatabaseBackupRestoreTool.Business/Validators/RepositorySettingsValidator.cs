using System;
using System.Linq;
using DatabaseBackupRestoreTool.Common.Constants;
using DatabaseBackupRestoreTool.Common.Helpers;
using DatabaseBackupRestoreTool.Common.Models;

namespace DatabaseBackupRestoreTool.Business.Validators
{
    public static class RepositoryFields
    {
        public const string ProfileName = "ProfileName";
        public const string ApiBaseUrl = "ApiBaseUrl";
        public const string Owner = "Owner";
        public const string Repository = "Repository";
        public const string Token = "Token";
        public const string Branch = "Branch";
        public const string ScriptFolder = "ScriptFolder";
    }

    /// <summary>What the caller is about to do; each operation needs different fields.</summary>
    public enum RepositoryOperation
    {
        /// <summary>Test connection: a token or a repository is needed.</summary>
        Test,

        /// <summary>List repositories: a token, or an owner for public repositories.</summary>
        ListRepositories,

        /// <summary>List branches: owner and repository.</summary>
        ListBranches,

        /// <summary>Load the branch contents: owner, repository and branch.</summary>
        LoadContents,

        /// <summary>Use and save: everything including profile name and script folder.</summary>
        Save
    }

    public sealed class RepositorySettingsValidator
    {
        public ValidationResult Validate(RepositorySettings settings, RepositoryOperation operation, string typedToken, bool hasSavedToken)
        {
            var result = new ValidationResult();
            if (settings == null)
            {
                return result.AddError("Repository settings are missing.");
            }

            ValidateApiBaseUrl(result, settings.ApiBaseUrl);
            bool hasToken = !string.IsNullOrWhiteSpace(typedToken) || hasSavedToken;
            if (!string.IsNullOrWhiteSpace(typedToken))
            {
                string token = typedToken.Trim();
                if (token.Length > 255 || token.Any(c => c <= ' ' || c > '~'))
                {
                    result.AddError(RepositoryFields.Token, "The access token contains invalid characters (it must be a single line of printable characters).");
                }
            }

            string owner = (settings.RepositoryOwner ?? string.Empty).Trim();
            string name = (settings.RepositoryName ?? string.Empty).Trim();
            bool needsRepository = operation == RepositoryOperation.ListBranches || operation == RepositoryOperation.LoadContents || operation == RepositoryOperation.Save;

            if (owner.Length > 0 && !GitNameRules.IsValidOwner(owner))
            {
                result.AddError(RepositoryFields.Owner, "The owner can contain letters, digits and single hyphens (max 39 characters).");
            }
            else if (owner.Length == 0 && (needsRepository || name.Length > 0 || (operation == RepositoryOperation.ListRepositories && !hasToken)))
            {
                result.AddError(RepositoryFields.Owner, hasToken || needsRepository ? "Enter the repository owner (user or organisation)." : "Enter the owner, or an access token to list your repositories.");
            }

            if (name.Length > 0 && !GitNameRules.IsValidRepositoryName(name))
            {
                result.AddError(RepositoryFields.Repository, "The repository name can contain letters, digits, '.', '_' and '-' (max 100 characters).");
            }
            else if (name.Length == 0 && (needsRepository || (owner.Length > 0 && operation == RepositoryOperation.Test && !hasToken)))
            {
                result.AddError(RepositoryFields.Repository, "Enter the repository name.");
            }

            if (operation == RepositoryOperation.Test && !hasToken && owner.Length == 0 && name.Length == 0)
            {
                result.AddError(RepositoryFields.Repository, "Enter a repository (URL or owner/name) or an access token to test.");
            }

            if (operation == RepositoryOperation.LoadContents || operation == RepositoryOperation.Save)
            {
                if (string.IsNullOrWhiteSpace(settings.BranchName))
                {
                    result.AddError(RepositoryFields.Branch, "Select a branch.");
                }
                else if (!GitNameRules.IsValidBranchName(settings.BranchName.Trim()))
                {
                    result.AddError(RepositoryFields.Branch, "The branch name is not valid.");
                }
            }

            if (operation == RepositoryOperation.Save)
            {
                ValidateProfileName(result, settings.ProfileName);
                if (settings.ScriptFolderPath == null)
                {
                    result.AddError(RepositoryFields.ScriptFolder, "Select the folder that contains the SQL scripts.");
                }
                else if (settings.ScriptFolderPath.Length > 0 && !GitNameRules.IsSafeRelativePath(settings.ScriptFolderPath))
                {
                    result.AddError(RepositoryFields.ScriptFolder, "The script folder must be a relative path inside the repository (no '..', '\\' or ':').");
                }
            }

            if (!hasToken && operation != RepositoryOperation.Save)
            {
                result.AddWarning(RepositoryFields.Token, "No access token: only public repositories can be read, with a low GitHub rate limit (60 requests per hour).");
            }

            return result;
        }

        private static void ValidateApiBaseUrl(ValidationResult result, string apiBaseUrl)
        {
            Uri uri;
            if (string.IsNullOrWhiteSpace(apiBaseUrl) || !Uri.TryCreate(apiBaseUrl.Trim(), UriKind.Absolute, out uri))
            {
                result.AddError(RepositoryFields.ApiBaseUrl, "Enter the API URL (https://api.github.com for github.com).");
                return;
            }

            if (uri.Scheme != Uri.UriSchemeHttps)
            {
                result.AddError(RepositoryFields.ApiBaseUrl, "The API URL must use https:// so the token is never sent unencrypted.");
            }
            else if (!string.IsNullOrEmpty(uri.UserInfo) || !string.IsNullOrEmpty(uri.Query) || !string.IsNullOrEmpty(uri.Fragment))
            {
                result.AddError(RepositoryFields.ApiBaseUrl, "The API URL must not contain credentials, a query string or a fragment.");
            }
            else if (uri.Host.Equals(GitHubDefaults.WebHost, StringComparison.OrdinalIgnoreCase) || uri.Host.Equals("www.github.com", StringComparison.OrdinalIgnoreCase))
            {
                result.AddError(RepositoryFields.ApiBaseUrl, "That is the GitHub web address. The API URL for github.com is https://api.github.com.");
            }
        }

        private static void ValidateProfileName(ValidationResult result, string name)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                result.AddError(RepositoryFields.ProfileName, "Enter a profile name to save the repository selection.");
            }
            else if (name.Trim().Length > AppConstants.MaxProfileNameLength || name.Any(char.IsControl))
            {
                result.AddError(RepositoryFields.ProfileName, "The profile name can be at most 100 printable characters.");
            }
        }
    }
}

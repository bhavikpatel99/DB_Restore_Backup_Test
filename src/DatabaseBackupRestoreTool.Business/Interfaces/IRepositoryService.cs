using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using DatabaseBackupRestoreTool.Business.Models;
using DatabaseBackupRestoreTool.Business.Validators;
using DatabaseBackupRestoreTool.Common.Helpers;
using DatabaseBackupRestoreTool.Common.Models;

namespace DatabaseBackupRestoreTool.Business.Interfaces
{
    /// <summary>Repository module (workflow steps 4-6): repository, branch and script folder selection.</summary>
    public interface IRepositoryService
    {
        bool CanSaveProfiles { get; }

        ValidationResult Validate(RepositoryRequest request, RepositoryOperation operation);

        /// <summary>Parses a pasted URL or "owner/name"; null when the input is not recognised.</summary>
        ParsedRepositoryLocation ParseLocation(string input);

        /// <summary>Checks the token (identity, scopes, rate limit) and, when given, the repository and its branches.</summary>
        Task<GitConnectionTestResult> TestConnectionAsync(RepositoryRequest request, CancellationToken cancellationToken);

        Task<OperationResult<IReadOnlyList<GitRepositoryInfo>>> ListRepositoriesAsync(RepositoryRequest request, CancellationToken cancellationToken);

        Task<OperationResult<IReadOnlyList<GitBranchInfo>>> ListBranchesAsync(RepositoryRequest request, CancellationToken cancellationToken);

        /// <summary>Head commit and complete file tree of the selected branch.</summary>
        Task<OperationResult<RepositorySnapshot>> LoadContentsAsync(RepositoryRequest request, CancellationToken cancellationToken);

        /// <summary>Makes the selection active and saves it as a profile.</summary>
        Task<UseRepositoryResult> UseRepositoryAsync(RepositoryRequest request, RepositorySnapshot snapshot, CancellationToken cancellationToken);

        /// <summary>Loads a saved profile, refreshes its branch and makes it active.</summary>
        Task<UseRepositoryResult> ActivateProfileAsync(int repositoryProfileId, CancellationToken cancellationToken);

        /// <summary>Reloads the active repository's branch head and tree.</summary>
        Task<UseRepositoryResult> RefreshActiveAsync(CancellationToken cancellationToken);

        Task<OperationResult<IReadOnlyList<RepositoryProfile>>> GetProfilesAsync(CancellationToken cancellationToken);

        Task<OperationResult> DeleteProfileAsync(int repositoryProfileId, CancellationToken cancellationToken);

        /// <summary>Clears the active repository selection.</summary>
        void ClearSelection();
    }
}

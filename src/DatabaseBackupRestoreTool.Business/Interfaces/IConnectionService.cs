using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using DatabaseBackupRestoreTool.Business.Models;
using DatabaseBackupRestoreTool.Business.Validators;
using DatabaseBackupRestoreTool.Common.Helpers;
using DatabaseBackupRestoreTool.Common.Models;

namespace DatabaseBackupRestoreTool.Business.Interfaces
{
    /// <summary>Database connection module: test, establish, save, switch and delete connection profiles.</summary>
    public interface IConnectionService
    {
        /// <summary>True when profiles can be stored (application database configured).</summary>
        bool CanSaveProfiles { get; }

        /// <summary>Validates the request without any network access.</summary>
        ValidationResult Validate(ConnectionRequest request, bool forSave);

        ProductionAssessment AssessProduction(ConnectionSettings settings);

        /// <summary>The connection string that would be used, with the password masked.</summary>
        string DescribeConnectionString(ConnectionSettings settings);

        /// <summary>Tests the connection without saving anything. Never throws for connection failures.</summary>
        Task<ConnectionTestResult> TestConnectionAsync(ConnectionRequest request, CancellationToken cancellationToken);

        /// <summary>Tests, establishes and saves the connection as a profile.</summary>
        Task<MakeConnectionResult> MakeConnectionAsync(ConnectionRequest request, CancellationToken cancellationToken);

        /// <summary>Switches to a saved profile (connects with its stored settings and password).</summary>
        Task<MakeConnectionResult> ConnectProfileAsync(int connectionProfileId, CancellationToken cancellationToken);

        Task<OperationResult<IReadOnlyList<ConnectionProfile>>> GetProfilesAsync(CancellationToken cancellationToken);

        /// <summary>Loads a profile for editing (the protected password is not returned).</summary>
        Task<OperationResult<ConnectionProfile>> GetProfileAsync(int connectionProfileId, CancellationToken cancellationToken);

        Task<OperationResult> DeleteProfileAsync(int connectionProfileId, CancellationToken cancellationToken);

        /// <summary>Databases the login can access on the server in <paramref name="request"/>.</summary>
        Task<OperationResult<IReadOnlyList<string>>> ListDatabasesAsync(ConnectionRequest request, CancellationToken cancellationToken);

        /// <summary>Closes the active connection.</summary>
        void Disconnect();
    }
}

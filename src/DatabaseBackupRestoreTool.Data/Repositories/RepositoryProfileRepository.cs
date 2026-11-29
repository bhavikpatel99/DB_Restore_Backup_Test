using System;
using System.Collections.Generic;
using System.Data;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Data.SqlClient;
using DatabaseBackupRestoreTool.Common.Helpers;
using DatabaseBackupRestoreTool.Common.Models;
using DatabaseBackupRestoreTool.Data.SqlServer;

namespace DatabaseBackupRestoreTool.Data.Repositories
{
    /// <summary>dbo.RepositoryProfile access through the usp_RepositoryProfile_* procedures.</summary>
    public sealed class RepositoryProfileRepository : IRepositoryProfileRepository
    {
        private readonly IAppDatabaseConnectionFactory _connectionFactory;

        public RepositoryProfileRepository(IAppDatabaseConnectionFactory connectionFactory)
        {
            _connectionFactory = Guard.NotNull(connectionFactory, nameof(connectionFactory));
        }

        public async Task<IReadOnlyList<RepositoryProfile>> ListAsync(string ownerUserName, CancellationToken cancellationToken)
        {
            Guard.NotNullOrWhiteSpace(ownerUserName, nameof(ownerUserName));
            using (SqlConnection connection = await _connectionFactory.OpenConnectionAsync(cancellationToken).ConfigureAwait(false))
            using (SqlCommand command = connection.CreateStoredProcedureCommand("dbo.usp_RepositoryProfile_List"))
            {
                command.AddInput("@OwnerUserName", SqlDbType.NVarChar, ownerUserName, 256);
                return await ReadAsync(command, cancellationToken).ConfigureAwait(false);
            }
        }

        public async Task<RepositoryProfile> GetAsync(int repositoryProfileId, string ownerUserName, CancellationToken cancellationToken)
        {
            Guard.NotNullOrWhiteSpace(ownerUserName, nameof(ownerUserName));
            using (SqlConnection connection = await _connectionFactory.OpenConnectionAsync(cancellationToken).ConfigureAwait(false))
            using (SqlCommand command = connection.CreateStoredProcedureCommand("dbo.usp_RepositoryProfile_Get"))
            {
                command.AddInput("@RepositoryProfileId", SqlDbType.Int, repositoryProfileId);
                command.AddInput("@OwnerUserName", SqlDbType.NVarChar, ownerUserName, 256);
                command.AddInput("@IncludeToken", SqlDbType.Bit, true);
                IReadOnlyList<RepositoryProfile> profiles = await ReadAsync(command, cancellationToken).ConfigureAwait(false);
                return profiles.Count == 0 ? null : profiles[0];
            }
        }

        public async Task<RepositoryProfile> SaveAsync(RepositoryProfile profile, PasswordUpdate tokenUpdate, string changedBy, CancellationToken cancellationToken)
        {
            Guard.NotNull(profile, nameof(profile));
            Guard.NotNull(profile.Settings, nameof(profile.Settings));
            Guard.NotNullOrWhiteSpace(profile.OwnerUserName, nameof(profile.OwnerUserName));
            Guard.NotNullOrWhiteSpace(changedBy, nameof(changedBy));
            RepositorySettings s = profile.Settings;
            try
            {
                using (SqlConnection connection = await _connectionFactory.OpenConnectionAsync(cancellationToken).ConfigureAwait(false))
                using (SqlCommand command = connection.CreateStoredProcedureCommand("dbo.usp_RepositoryProfile_Save"))
                {
                    command.AddInput("@RepositoryProfileId", SqlDbType.Int, profile.RepositoryProfileId > 0 ? (object)profile.RepositoryProfileId : null);
                    command.AddInput("@OwnerUserName", SqlDbType.NVarChar, profile.OwnerUserName, 256);
                    command.AddInput("@ProfileName", SqlDbType.NVarChar, s.ProfileName, 100);
                    command.AddInput("@Provider", SqlDbType.NVarChar, s.Provider.ToString(), 20);
                    command.AddInput("@ApiBaseUrl", SqlDbType.NVarChar, s.ApiBaseUrl, 400);
                    command.AddInput("@RepositoryOwner", SqlDbType.NVarChar, s.RepositoryOwner, 100);
                    command.AddInput("@RepositoryName", SqlDbType.NVarChar, s.RepositoryName, 100);
                    command.AddInput("@BranchName", SqlDbType.NVarChar, s.BranchName, 255);
                    command.AddInput("@ScriptFolderPath", SqlDbType.NVarChar, s.ScriptFolderPath ?? string.Empty, 1024);
                    command.AddInput("@TokenAction", SqlDbType.NVarChar, tokenUpdate.ToString(), 10);
                    command.AddInput("@ProtectedToken", SqlDbType.NVarChar, tokenUpdate == PasswordUpdate.Replace ? profile.ProtectedToken : null, -1);
                    command.AddInput("@LastCommitSha", SqlDbType.VarChar, profile.LastCommitSha, 64);
                    command.AddInput("@RowVersion", SqlDbType.Binary, profile.RowVersion, 8);
                    command.AddInput("@ChangedBy", SqlDbType.NVarChar, changedBy, 256);

                    IReadOnlyList<RepositoryProfile> saved = await ReadAsync(command, cancellationToken).ConfigureAwait(false);
                    if (saved.Count == 0)
                    {
                        throw new InvalidOperationException("usp_RepositoryProfile_Save did not return the saved profile.");
                    }

                    return saved[0];
                }
            }
            catch (SqlException ex) when (ex.Number == 50301)
            {
                throw new RepositoryConflictException(ConflictKind.DuplicateName,
                    "A repository profile named '" + s.ProfileName + "' already exists. Choose another name.", ex);
            }
            catch (SqlException ex) when (ex.Number == 50302)
            {
                throw new RepositoryConflictException(ConflictKind.ConcurrencyConflict,
                    "The repository profile was changed in another window or session. Reload it and try again.", ex);
            }
            catch (SqlException ex) when (ex.Number == 50303)
            {
                throw new RepositoryConflictException(ConflictKind.NotFound, "The repository profile no longer exists.", ex);
            }
        }

        public async Task<bool> DeleteAsync(int repositoryProfileId, string ownerUserName, CancellationToken cancellationToken)
        {
            Guard.NotNullOrWhiteSpace(ownerUserName, nameof(ownerUserName));
            using (SqlConnection connection = await _connectionFactory.OpenConnectionAsync(cancellationToken).ConfigureAwait(false))
            using (SqlCommand command = connection.CreateStoredProcedureCommand("dbo.usp_RepositoryProfile_Delete"))
            {
                command.AddInput("@RepositoryProfileId", SqlDbType.Int, repositoryProfileId);
                command.AddInput("@OwnerUserName", SqlDbType.NVarChar, ownerUserName, 256);
                SqlParameter deleted = command.AddOutput("@Deleted", SqlDbType.Bit);
                await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
                return deleted.Value != DBNull.Value && (bool)deleted.Value;
            }
        }

        public async Task<byte[]> MarkRefreshedAsync(int repositoryProfileId, string ownerUserName, string commitSha, CancellationToken cancellationToken)
        {
            Guard.NotNullOrWhiteSpace(ownerUserName, nameof(ownerUserName));
            using (SqlConnection connection = await _connectionFactory.OpenConnectionAsync(cancellationToken).ConfigureAwait(false))
            using (SqlCommand command = connection.CreateStoredProcedureCommand("dbo.usp_RepositoryProfile_MarkRefreshed"))
            {
                command.AddInput("@RepositoryProfileId", SqlDbType.Int, repositoryProfileId);
                command.AddInput("@OwnerUserName", SqlDbType.NVarChar, ownerUserName, 256);
                command.AddInput("@LastCommitSha", SqlDbType.VarChar, commitSha, 64);
                object result = await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
                return result as byte[];
            }
        }

        private static async Task<IReadOnlyList<RepositoryProfile>> ReadAsync(SqlCommand command, CancellationToken cancellationToken)
        {
            var profiles = new List<RepositoryProfile>();
            using (SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false))
            {
                while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                {
                    GitProviderType provider;
                    profiles.Add(new RepositoryProfile
                    {
                        RepositoryProfileId = reader.GetInt32(reader.GetOrdinal("RepositoryProfileId")),
                        OwnerUserName = reader.GetNullableString("OwnerUserName"),
                        ProtectedToken = reader.GetNullableString("ProtectedToken"),
                        HasSavedToken = reader.GetBoolean(reader.GetOrdinal("HasSavedToken")),
                        LastCommitSha = reader.GetNullableString("LastCommitSha"),
                        LastRefreshedUtc = reader.GetNullableDateTime("LastRefreshedUtc"),
                        CreatedUtc = reader.GetDateTime(reader.GetOrdinal("CreatedUtc")),
                        UpdatedUtc = reader.GetDateTime(reader.GetOrdinal("UpdatedUtc")),
                        RowVersion = (byte[])reader.GetValue(reader.GetOrdinal("RowVersion")),
                        Settings = new RepositorySettings
                        {
                            ProfileName = reader.GetNullableString("ProfileName"),
                            Provider = Enum.TryParse(reader.GetNullableString("Provider"), true, out provider) ? provider : GitProviderType.GitHub,
                            ApiBaseUrl = reader.GetNullableString("ApiBaseUrl"),
                            RepositoryOwner = reader.GetNullableString("RepositoryOwner"),
                            RepositoryName = reader.GetNullableString("RepositoryName"),
                            BranchName = reader.GetNullableString("BranchName"),
                            ScriptFolderPath = reader.GetNullableString("ScriptFolderPath") ?? string.Empty
                        }
                    });
                }
            }

            return profiles;
        }
    }
}

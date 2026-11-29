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
    /// <summary>dbo.ConnectionProfile access through the usp_ConnectionProfile_* procedures.</summary>
    public sealed class ConnectionProfileRepository : IConnectionProfileRepository
    {
        private const int DuplicateNameError = 50201;
        private const int ConcurrencyError = 50202;
        private const int NotFoundError = 50203;

        private readonly IAppDatabaseConnectionFactory _connectionFactory;

        public ConnectionProfileRepository(IAppDatabaseConnectionFactory connectionFactory)
        {
            _connectionFactory = Guard.NotNull(connectionFactory, nameof(connectionFactory));
        }

        public async Task<IReadOnlyList<ConnectionProfile>> ListAsync(string ownerUserName, CancellationToken cancellationToken)
        {
            Guard.NotNullOrWhiteSpace(ownerUserName, nameof(ownerUserName));
            using (SqlConnection connection = await _connectionFactory.OpenConnectionAsync(cancellationToken).ConfigureAwait(false))
            using (SqlCommand command = connection.CreateStoredProcedureCommand("dbo.usp_ConnectionProfile_List"))
            {
                command.AddInput("@OwnerUserName", SqlDbType.NVarChar, ownerUserName, 256);
                return await ReadProfilesAsync(command, cancellationToken).ConfigureAwait(false);
            }
        }

        public async Task<ConnectionProfile> GetAsync(int connectionProfileId, string ownerUserName, CancellationToken cancellationToken)
        {
            Guard.NotNullOrWhiteSpace(ownerUserName, nameof(ownerUserName));
            using (SqlConnection connection = await _connectionFactory.OpenConnectionAsync(cancellationToken).ConfigureAwait(false))
            using (SqlCommand command = connection.CreateStoredProcedureCommand("dbo.usp_ConnectionProfile_Get"))
            {
                command.AddInput("@ConnectionProfileId", SqlDbType.Int, connectionProfileId);
                command.AddInput("@OwnerUserName", SqlDbType.NVarChar, ownerUserName, 256);
                IReadOnlyList<ConnectionProfile> profiles = await ReadProfilesAsync(command, cancellationToken).ConfigureAwait(false);
                return profiles.Count == 0 ? null : profiles[0];
            }
        }

        public async Task<ConnectionProfile> SaveAsync(ConnectionProfile profile, PasswordUpdate passwordUpdate, string changedBy, CancellationToken cancellationToken)
        {
            Guard.NotNull(profile, nameof(profile));
            Guard.NotNull(profile.Settings, nameof(profile.Settings));
            Guard.NotNullOrWhiteSpace(profile.OwnerUserName, nameof(profile.OwnerUserName));
            Guard.NotNullOrWhiteSpace(changedBy, nameof(changedBy));
            ConnectionSettings s = profile.Settings;

            try
            {
                using (SqlConnection connection = await _connectionFactory.OpenConnectionAsync(cancellationToken).ConfigureAwait(false))
                using (SqlCommand command = connection.CreateStoredProcedureCommand("dbo.usp_ConnectionProfile_Save"))
                {
                    command.AddInput("@ConnectionProfileId", SqlDbType.Int, profile.ConnectionProfileId > 0 ? (object)profile.ConnectionProfileId : null);
                    command.AddInput("@OwnerUserName", SqlDbType.NVarChar, profile.OwnerUserName, 256);
                    command.AddInput("@ProfileName", SqlDbType.NVarChar, s.ProfileName, 100);
                    command.AddInput("@ServerName", SqlDbType.NVarChar, s.ServerName, 256);
                    command.AddInput("@InstanceName", SqlDbType.NVarChar, s.InstanceName, 128);
                    command.AddInput("@Port", SqlDbType.Int, s.Port);
                    command.AddInput("@DatabaseName", SqlDbType.NVarChar, s.DatabaseName, 128);
                    command.AddInput("@AuthenticationType", SqlDbType.NVarChar, s.AuthenticationType.ToString(), 20);
                    command.AddInput("@UserName", SqlDbType.NVarChar, s.UserName, 128);
                    command.AddInput("@PasswordAction", SqlDbType.NVarChar, passwordUpdate.ToString(), 10);
                    command.AddInput("@ProtectedPassword", SqlDbType.NVarChar, passwordUpdate == PasswordUpdate.Replace ? profile.ProtectedPassword : null, -1);
                    command.AddInput("@EncryptMode", SqlDbType.NVarChar, s.EncryptMode.ToString(), 20);
                    command.AddInput("@TrustServerCertificate", SqlDbType.Bit, s.TrustServerCertificate);
                    command.AddInput("@ConnectTimeoutSeconds", SqlDbType.Int, s.ConnectTimeoutSeconds);
                    command.AddInput("@ApplicationIntent", SqlDbType.NVarChar, s.ApplicationIntent.ToString(), 20);
                    command.AddInput("@MultiSubnetFailover", SqlDbType.Bit, s.MultiSubnetFailover);
                    command.AddInput("@Environment", SqlDbType.NVarChar, s.Environment.ToString(), 20);
                    command.AddInput("@RowVersion", SqlDbType.Binary, profile.RowVersion, 8);
                    command.AddInput("@ChangedBy", SqlDbType.NVarChar, changedBy, 256);

                    IReadOnlyList<ConnectionProfile> saved = await ReadProfilesAsync(command, cancellationToken).ConfigureAwait(false);
                    if (saved.Count == 0)
                    {
                        throw new InvalidOperationException("usp_ConnectionProfile_Save did not return the saved profile.");
                    }

                    return saved[0];
                }
            }
            catch (SqlException ex) when (ex.Number == DuplicateNameError)
            {
                throw new RepositoryConflictException(ConflictKind.DuplicateName,
                    "A connection profile named '" + s.ProfileName + "' already exists. Choose another name.", ex);
            }
            catch (SqlException ex) when (ex.Number == ConcurrencyError)
            {
                throw new RepositoryConflictException(ConflictKind.ConcurrencyConflict,
                    "The profile was changed in another window or session. Reload it and try again.", ex);
            }
            catch (SqlException ex) when (ex.Number == NotFoundError)
            {
                throw new RepositoryConflictException(ConflictKind.NotFound, "The profile no longer exists.", ex);
            }
        }

        public async Task<bool> DeleteAsync(int connectionProfileId, string ownerUserName, CancellationToken cancellationToken)
        {
            Guard.NotNullOrWhiteSpace(ownerUserName, nameof(ownerUserName));
            using (SqlConnection connection = await _connectionFactory.OpenConnectionAsync(cancellationToken).ConfigureAwait(false))
            using (SqlCommand command = connection.CreateStoredProcedureCommand("dbo.usp_ConnectionProfile_Delete"))
            {
                command.AddInput("@ConnectionProfileId", SqlDbType.Int, connectionProfileId);
                command.AddInput("@OwnerUserName", SqlDbType.NVarChar, ownerUserName, 256);
                SqlParameter deleted = command.AddOutput("@Deleted", SqlDbType.Bit);
                await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
                return deleted.Value != DBNull.Value && (bool)deleted.Value;
            }
        }

        public async Task MarkUsedAsync(int connectionProfileId, string ownerUserName, bool connectionSucceeded, CancellationToken cancellationToken)
        {
            Guard.NotNullOrWhiteSpace(ownerUserName, nameof(ownerUserName));
            using (SqlConnection connection = await _connectionFactory.OpenConnectionAsync(cancellationToken).ConfigureAwait(false))
            using (SqlCommand command = connection.CreateStoredProcedureCommand("dbo.usp_ConnectionProfile_MarkUsed"))
            {
                command.AddInput("@ConnectionProfileId", SqlDbType.Int, connectionProfileId);
                command.AddInput("@OwnerUserName", SqlDbType.NVarChar, ownerUserName, 256);
                command.AddInput("@Succeeded", SqlDbType.Bit, connectionSucceeded);
                await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            }
        }

        private static async Task<IReadOnlyList<ConnectionProfile>> ReadProfilesAsync(SqlCommand command, CancellationToken cancellationToken)
        {
            var profiles = new List<ConnectionProfile>();
            using (SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false))
            {
                while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                {
                    profiles.Add(Map(reader));
                }
            }

            return profiles;
        }

        private static ConnectionProfile Map(SqlDataReader reader)
        {
            return new ConnectionProfile
            {
                ConnectionProfileId = reader.GetInt32(reader.GetOrdinal("ConnectionProfileId")),
                OwnerUserName = reader.GetNullableString("OwnerUserName"),
                ProtectedPassword = reader.GetNullableString("ProtectedPassword"),
                HasSavedPassword = reader.GetBoolean(reader.GetOrdinal("HasSavedPassword")),
                CreatedUtc = reader.GetDateTime(reader.GetOrdinal("CreatedUtc")),
                UpdatedUtc = reader.GetDateTime(reader.GetOrdinal("UpdatedUtc")),
                LastUsedUtc = reader.GetNullableDateTime("LastUsedUtc"),
                LastTestSucceededUtc = reader.GetNullableDateTime("LastTestSucceededUtc"),
                RowVersion = (byte[])reader.GetValue(reader.GetOrdinal("RowVersion")),
                Settings = new ConnectionSettings
                {
                    ProfileName = reader.GetNullableString("ProfileName"),
                    ServerName = reader.GetNullableString("ServerName"),
                    InstanceName = reader.GetNullableString("InstanceName"),
                    Port = reader.GetNullableInt32("Port"),
                    DatabaseName = reader.GetNullableString("DatabaseName"),
                    AuthenticationType = ParseEnum(reader.GetNullableString("AuthenticationType"), SqlAuthenticationType.Windows),
                    UserName = reader.GetNullableString("UserName"),
                    EncryptMode = ParseEnum(reader.GetNullableString("EncryptMode"), ConnectionEncryptMode.Mandatory),
                    TrustServerCertificate = reader.GetBoolean(reader.GetOrdinal("TrustServerCertificate")),
                    ConnectTimeoutSeconds = reader.GetInt32(reader.GetOrdinal("ConnectTimeoutSeconds")),
                    ApplicationIntent = ParseEnum(reader.GetNullableString("ApplicationIntent"), ConnectionApplicationIntent.ReadWrite),
                    MultiSubnetFailover = reader.GetBoolean(reader.GetOrdinal("MultiSubnetFailover")),
                    Environment = ParseEnum(reader.GetNullableString("Environment"), DatabaseEnvironment.Development)
                }
            };
        }

        private static T ParseEnum<T>(string value, T fallback) where T : struct
        {
            T parsed;
            return value != null && Enum.TryParse(value, true, out parsed) ? parsed : fallback;
        }
    }
}

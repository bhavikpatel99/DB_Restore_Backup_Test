using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Data.SqlClient;
using Microsoft.Data.SqlClient.Server;
using DatabaseBackupRestoreTool.Common.Helpers;
using DatabaseBackupRestoreTool.Common.Models;
using DatabaseBackupRestoreTool.Common.Security;
using DatabaseBackupRestoreTool.Data.SqlServer;

namespace DatabaseBackupRestoreTool.Data.Repositories
{
    public sealed class SecurityRepository : ISecurityRepository
    {
        private static readonly SqlMetaData[] PrincipalRowMetaData = { new SqlMetaData("PrincipalName", SqlDbType.NVarChar, 256) };

        private readonly IAppDatabaseConnectionFactory _connectionFactory;

        public SecurityRepository(IAppDatabaseConnectionFactory connectionFactory)
        {
            _connectionFactory = Guard.NotNull(connectionFactory, nameof(connectionFactory));
        }

        public async Task<RoleResolution> ResolveRoleAsync(string userName, IEnumerable<string> groupNames, CancellationToken cancellationToken)
        {
            List<SqlDataRecord> groups = (groupNames ?? Enumerable.Empty<string>())
                .Where(g => !string.IsNullOrWhiteSpace(g))
                .Select(g => g.Trim())
                .Where(g => g.Length <= 256)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Select(g =>
                {
                    var row = new SqlDataRecord(PrincipalRowMetaData);
                    row.SetString(0, g);
                    return row;
                })
                .ToList();

            var resolution = new RoleResolution();
            using (SqlConnection connection = await _connectionFactory.OpenConnectionAsync(cancellationToken).ConfigureAwait(false))
            using (SqlCommand command = connection.CreateStoredProcedureCommand("dbo.usp_Security_ResolveRole"))
            {
                command.AddInput("@ClientUserName", SqlDbType.NVarChar, Truncate(userName, 256), 256);
                SqlParameter table = command.Parameters.Add("@ClientGroups", SqlDbType.Structured);
                table.TypeName = "dbo.PrincipalNameList";
                table.Value = groups.Count == 0 ? null : groups; // an empty table-valued parameter must be sent as null

                using (SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false))
                {
                    var matches = new List<RoleAssignment>();
                    while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                    {
                        RoleAssignment match = ReadAssignmentCore(reader);
                        if (match != null)
                        {
                            matches.Add(match);
                        }
                    }

                    resolution.Matches = matches;
                    if (await reader.NextResultAsync(cancellationToken).ConfigureAwait(false) && await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                    {
                        resolution.EffectiveUserName = reader.GetNullableString("EffectiveUserName");
                        resolution.IsVerifiedIdentity = Convert.ToBoolean(reader.GetValue(reader.GetOrdinal("IsVerifiedIdentity")));
                        resolution.AdministratorCount = Convert.ToInt32(reader.GetValue(reader.GetOrdinal("AdministratorCount")));
                        resolution.AssignmentCount = Convert.ToInt32(reader.GetValue(reader.GetOrdinal("AssignmentCount")));
                        AppRole defaultRole;
                        resolution.DefaultRole = AppRoleNames.TryParse(reader.GetNullableString("DefaultRole"), out defaultRole) ? defaultRole : AppRole.Viewer;
                    }
                }
            }

            return resolution;
        }

        public async Task<IReadOnlyList<RoleAssignment>> ListAssignmentsAsync(CancellationToken cancellationToken)
        {
            var results = new List<RoleAssignment>();
            using (SqlConnection connection = await _connectionFactory.OpenConnectionAsync(cancellationToken).ConfigureAwait(false))
            using (SqlCommand command = connection.CreateStoredProcedureCommand("dbo.usp_AppUserRole_List"))
            using (SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false))
            {
                while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                {
                    RoleAssignment assignment = ReadAssignmentCore(reader);
                    if (assignment == null)
                    {
                        continue;
                    }

                    assignment.Notes = reader.GetNullableString("Notes");
                    assignment.GrantedBy = reader.GetNullableString("GrantedBy");
                    assignment.GrantedUtc = reader.GetDateTime(reader.GetOrdinal("GrantedUtc"));
                    assignment.GrantedByLogin = reader.GetNullableString("GrantedByLogin");
                    results.Add(assignment);
                }
            }

            return results;
        }

        public async Task<int> SaveAssignmentAsync(RoleAssignment assignment, string changedBy, string machineName, CancellationToken cancellationToken)
        {
            Guard.NotNull(assignment, nameof(assignment));
            using (SqlConnection connection = await _connectionFactory.OpenConnectionAsync(cancellationToken).ConfigureAwait(false))
            using (SqlCommand command = connection.CreateStoredProcedureCommand("dbo.usp_AppUserRole_Save"))
            {
                command.AddInput("@PrincipalName", SqlDbType.NVarChar, assignment.PrincipalName, 256);
                command.AddInput("@PrincipalType", SqlDbType.NVarChar, assignment.PrincipalType.ToString(), 10);
                command.AddInput("@RoleName", SqlDbType.NVarChar, AppRoleNames.ToName(assignment.Role), 30);
                command.AddInput("@Notes", SqlDbType.NVarChar, Truncate(assignment.Notes, 300), 300);
                command.AddInput("@ChangedBy", SqlDbType.NVarChar, Truncate(changedBy, 256), 256);
                command.AddInput("@MachineName", SqlDbType.NVarChar, Truncate(machineName, 128), 128);
                SqlParameter id = command.AddOutput("@AppUserRoleId", SqlDbType.Int);
                await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
                return id.Value == DBNull.Value ? 0 : Convert.ToInt32(id.Value);
            }
        }

        public async Task DeleteAssignmentAsync(int appUserRoleId, string changedBy, string machineName, CancellationToken cancellationToken)
        {
            using (SqlConnection connection = await _connectionFactory.OpenConnectionAsync(cancellationToken).ConfigureAwait(false))
            using (SqlCommand command = connection.CreateStoredProcedureCommand("dbo.usp_AppUserRole_Delete"))
            {
                command.AddInput("@AppUserRoleId", SqlDbType.Int, appUserRoleId);
                command.AddInput("@ChangedBy", SqlDbType.NVarChar, Truncate(changedBy, 256), 256);
                command.AddInput("@MachineName", SqlDbType.NVarChar, Truncate(machineName, 128), 128);
                await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            }
        }

        public async Task<IReadOnlyList<AppSettingRecord>> GetSettingsAsync(CancellationToken cancellationToken)
        {
            var results = new List<AppSettingRecord>();
            using (SqlConnection connection = await _connectionFactory.OpenConnectionAsync(cancellationToken).ConfigureAwait(false))
            using (SqlCommand command = connection.CreateStoredProcedureCommand("dbo.usp_AppSetting_Get"))
            {
                command.AddInput("@SettingKey", SqlDbType.NVarChar, null, 100);
                using (SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false))
                {
                    while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                    {
                        results.Add(new AppSettingRecord
                        {
                            Key = reader.GetNullableString("SettingKey"),
                            Value = reader.GetNullableString("SettingValue"),
                            Description = reader.GetNullableString("Description"),
                            UpdatedUtc = reader.GetDateTime(reader.GetOrdinal("UpdatedUtc")),
                            UpdatedBy = reader.GetNullableString("UpdatedBy")
                        });
                    }
                }
            }

            return results;
        }

        public async Task SaveSettingAsync(string key, string value, string updatedBy, string machineName, CancellationToken cancellationToken)
        {
            using (SqlConnection connection = await _connectionFactory.OpenConnectionAsync(cancellationToken).ConfigureAwait(false))
            using (SqlCommand command = connection.CreateStoredProcedureCommand("dbo.usp_AppSetting_Upsert"))
            {
                command.AddInput("@SettingKey", SqlDbType.NVarChar, key, 100);
                command.AddInput("@SettingValue", SqlDbType.NVarChar, value, -1);
                command.AddInput("@Description", SqlDbType.NVarChar, null, 500);
                command.AddInput("@UpdatedBy", SqlDbType.NVarChar, Truncate(updatedBy, 256), 256);
                command.AddInput("@MachineName", SqlDbType.NVarChar, Truncate(machineName, 128), 128);
                await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            }
        }

        public async Task<IReadOnlyList<AuditEntry>> SearchAuditAsync(AuditQuery query, CancellationToken cancellationToken)
        {
            query = query ?? new AuditQuery();
            var results = new List<AuditEntry>();
            using (SqlConnection connection = await _connectionFactory.OpenConnectionAsync(cancellationToken).ConfigureAwait(false))
            using (SqlCommand command = connection.CreateStoredProcedureCommand("dbo.usp_AuditLog_Search"))
            {
                command.AddInput("@Category", SqlDbType.NVarChar, Blank(query.Category), 50);
                command.AddInput("@Outcome", SqlDbType.NVarChar, Blank(query.Outcome), 20);
                command.AddInput("@FromUtc", SqlDbType.DateTime2, query.FromUtc);
                command.AddInput("@ToUtc", SqlDbType.DateTime2, query.ToUtc);
                command.AddInput("@Text", SqlDbType.NVarChar, Truncate(Blank(query.Text), 200), 200);
                command.AddInput("@Top", SqlDbType.Int, Math.Max(1, Math.Min(query.Top, 5000)));
                using (SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false))
                {
                    while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                    {
                        int correlation = reader.GetOrdinal("CorrelationId");
                        results.Add(new AuditEntry
                        {
                            AuditLogId = reader.GetInt64(reader.GetOrdinal("AuditLogId")),
                            EventTimeUtc = reader.GetDateTime(reader.GetOrdinal("EventTimeUtc")),
                            UserName = reader.GetNullableString("UserName"),
                            MachineName = reader.GetNullableString("MachineName"),
                            Category = reader.GetNullableString("Category"),
                            Action = reader.GetNullableString("Action"),
                            Details = reader.GetNullableString("Details"),
                            Outcome = reader.GetNullableString("Outcome"),
                            CorrelationId = reader.IsDBNull(correlation) ? Guid.Empty : reader.GetGuid(correlation)
                        });
                    }
                }
            }

            return results;
        }

        public async Task<int> PurgeAuditAsync(int olderThanDays, string purgedBy, string machineName, CancellationToken cancellationToken)
        {
            using (SqlConnection connection = await _connectionFactory.OpenConnectionAsync(cancellationToken).ConfigureAwait(false))
            using (SqlCommand command = connection.CreateStoredProcedureCommand("dbo.usp_AuditLog_Purge", 600))
            {
                command.AddInput("@OlderThanDays", SqlDbType.Int, olderThanDays);
                SqlParameter deleted = command.AddOutput("@DeletedRows", SqlDbType.Int);
                command.AddInput("@PurgedBy", SqlDbType.NVarChar, Truncate(purgedBy, 256), 256);
                command.AddInput("@MachineName", SqlDbType.NVarChar, Truncate(machineName, 128), 128);
                await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
                return deleted.Value == DBNull.Value ? 0 : Convert.ToInt32(deleted.Value);
            }
        }

        /// <summary>Reads the columns common to the resolve and list procedures; null when the role name is unknown.</summary>
        private static RoleAssignment ReadAssignmentCore(SqlDataReader reader)
        {
            AppRole role;
            if (!AppRoleNames.TryParse(reader.GetNullableString("RoleName"), out role))
            {
                return null;
            }

            PrincipalType type;
            return new RoleAssignment
            {
                AppUserRoleId = Convert.ToInt32(reader.GetValue(reader.GetOrdinal("AppUserRoleId"))),
                PrincipalName = reader.GetNullableString("PrincipalName"),
                PrincipalType = Enum.TryParse(reader.GetNullableString("PrincipalType"), true, out type) ? type : PrincipalType.User,
                Role = role
            };
        }

        private static string Blank(string value)
        {
            return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }

        private static string Truncate(string value, int maxLength)
        {
            return value == null || value.Length <= maxLength ? value : value.Substring(0, maxLength);
        }
    }
}

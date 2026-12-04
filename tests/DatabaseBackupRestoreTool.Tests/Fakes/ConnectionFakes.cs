using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using DatabaseBackupRestoreTool.Business.Interfaces;
using DatabaseBackupRestoreTool.Common.Models;
using DatabaseBackupRestoreTool.Common.Security;
using DatabaseBackupRestoreTool.Data.Repositories;
using DatabaseBackupRestoreTool.Data.SqlServer;
using Microsoft.Data.SqlClient;

namespace DatabaseBackupRestoreTool.Tests.Fakes
{
    /// <summary>Reversible stand-in for DPAPI with the same prefix format.</summary>
    internal sealed class FakeSecretProtector : ISecretProtector
    {
        public string Protect(string plainText)
        {
            return "dpapi:v1:" + Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(new string(plainText.Reverse().ToArray())));
        }

        public string Unprotect(string protectedValue)
        {
            if (!IsProtected(protectedValue))
            {
                throw new CryptographicException("not protected");
            }

            return new string(System.Text.Encoding.UTF8.GetString(Convert.FromBase64String(protectedValue.Substring(9))).Reverse().ToArray());
        }

        public bool IsProtected(string value)
        {
            return value != null && value.StartsWith("dpapi:v1:", StringComparison.Ordinal);
        }
    }

    internal sealed class FakeProbe : ISqlServerProbe
    {
        public List<string> ConnectionStrings { get; } = new List<string>();

        public Func<string, ConnectionTestResult> Behaviour { get; set; } = cs => Success();

        public static ConnectionTestResult Success(string database = "RecruitmentDB")
        {
            return new ConnectionTestResult
            {
                Succeeded = true,
                Duration = TimeSpan.FromMilliseconds(42),
                ServerInfo = new ServerConnectionInfo
                {
                    ServerName = "SQL01",
                    DatabaseName = database,
                    ProductVersion = "16.0.4135.4",
                    ProductLevel = "RTM",
                    LoginName = "tester",
                    CanBackupDatabase = true
                }
            };
        }

        public static ConnectionTestResult Failure(int number, string message)
        {
            return new ConnectionTestResult { Succeeded = false, ErrorNumber = number, ErrorMessage = message, Duration = TimeSpan.FromMilliseconds(10) };
        }

        public Task<ConnectionTestResult> TestConnectionAsync(string connectionString, CancellationToken cancellationToken)
        {
            ConnectionStrings.Add(connectionString);
            return Task.FromResult(Behaviour(connectionString));
        }

        public Task<IReadOnlyList<string>> ListDatabasesAsync(string serverConnectionString, CancellationToken cancellationToken)
        {
            ConnectionStrings.Add(serverConnectionString);
            return Task.FromResult<IReadOnlyList<string>>(new[] { "RecruitmentDB", "master" });
        }

        public string LastPassword()
        {
            return new SqlConnectionStringBuilder(ConnectionStrings.Last()).Password;
        }
    }

    internal sealed class FakeProfileRepository : IConnectionProfileRepository
    {
        private int _nextId = 1;

        public Dictionary<int, ConnectionProfile> Profiles { get; } = new Dictionary<int, ConnectionProfile>();

        public List<PasswordUpdate> PasswordUpdates { get; } = new List<PasswordUpdate>();

        public List<Tuple<int, bool>> MarkedUsed { get; } = new List<Tuple<int, bool>>();

        public Exception SaveException { get; set; }

        public Task<IReadOnlyList<ConnectionProfile>> ListAsync(string ownerUserName, CancellationToken cancellationToken)
        {
            return Task.FromResult<IReadOnlyList<ConnectionProfile>>(Profiles.Values.Where(p => p.OwnerUserName == ownerUserName).Select(Copy).ToList());
        }

        public Task<ConnectionProfile> GetAsync(int connectionProfileId, string ownerUserName, CancellationToken cancellationToken)
        {
            ConnectionProfile profile;
            return Task.FromResult(Profiles.TryGetValue(connectionProfileId, out profile) && profile.OwnerUserName == ownerUserName ? Copy(profile) : null);
        }

        public Task<ConnectionProfile> SaveAsync(ConnectionProfile profile, PasswordUpdate passwordUpdate, string changedBy, CancellationToken cancellationToken)
        {
            if (SaveException != null)
            {
                throw SaveException;
            }

            PasswordUpdates.Add(passwordUpdate);
            ConnectionProfile stored = Copy(profile);
            ConnectionProfile existing;
            if (profile.ConnectionProfileId > 0 && Profiles.TryGetValue(profile.ConnectionProfileId, out existing))
            {
                stored.ProtectedPassword = passwordUpdate == PasswordUpdate.Keep ? existing.ProtectedPassword
                    : passwordUpdate == PasswordUpdate.Clear ? null : profile.ProtectedPassword;
            }
            else
            {
                stored.ConnectionProfileId = _nextId++;
                stored.ProtectedPassword = passwordUpdate == PasswordUpdate.Replace ? profile.ProtectedPassword : null;
            }

            stored.HasSavedPassword = stored.ProtectedPassword != null;
            stored.RowVersion = BitConverter.GetBytes(DateTime.UtcNow.Ticks);
            Profiles[stored.ConnectionProfileId] = stored;
            return Task.FromResult(Copy(stored));
        }

        public Task<bool> DeleteAsync(int connectionProfileId, string ownerUserName, CancellationToken cancellationToken)
        {
            return Task.FromResult(Profiles.Remove(connectionProfileId));
        }

        public Task MarkUsedAsync(int connectionProfileId, string ownerUserName, bool connectionSucceeded, CancellationToken cancellationToken)
        {
            MarkedUsed.Add(Tuple.Create(connectionProfileId, connectionSucceeded));
            return Task.FromResult(0);
        }

        private static ConnectionProfile Copy(ConnectionProfile p)
        {
            return new ConnectionProfile
            {
                ConnectionProfileId = p.ConnectionProfileId,
                OwnerUserName = p.OwnerUserName,
                Settings = p.Settings.Clone(),
                ProtectedPassword = p.ProtectedPassword,
                HasSavedPassword = p.HasSavedPassword || p.ProtectedPassword != null,
                RowVersion = p.RowVersion
            };
        }
    }

    internal sealed class FakeAppDatabase : IAppDatabaseConnectionFactory
    {
        public bool IsConfigured { get; set; } = true;

        public string DescribeTarget() { return "fake"; }

        public string DatabaseName { get; set; } = "fake";

        public void GetTarget(out string server, out string database) { server = "fake"; database = DatabaseName; }

        public Task<SqlConnection> OpenConnectionAsync(CancellationToken cancellationToken)
        {
            throw new InvalidOperationException("Not used in unit tests.");
        }
    }

    internal sealed class FakeAudit : IAuditService
    {
        public List<string> Entries { get; } = new List<string>();

        public Task RecordAsync(string category, string action, string outcome, string details = null, CancellationToken cancellationToken = default(CancellationToken))
        {
            lock (Entries)
            {
                Entries.Add(category + "/" + action + "/" + outcome + ": " + details);
            }

            return Task.FromResult(0);
        }
    }

    internal sealed class FakeCurrentUser : ICurrentUserService
    {
        public string UserName => @"CONTOSO\tester";
        public string DisplayName => "tester";
        public string MachineName => "PC1";
        public bool IsElevatedAdministrator => false;
        public System.Collections.Generic.IReadOnlyList<string> GroupNames { get; set; } = new[] { @"CONTOSO\Domain Users" };
    }
}

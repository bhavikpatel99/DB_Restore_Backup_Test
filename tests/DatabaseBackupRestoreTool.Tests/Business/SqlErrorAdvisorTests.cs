using DatabaseBackupRestoreTool.Business.Services;
using DatabaseBackupRestoreTool.Common.Models;
using NUnit.Framework;

namespace DatabaseBackupRestoreTool.Tests.Business
{
    [TestFixture]
    public class SqlErrorAdvisorTests
    {
        private static readonly ConnectionSettings Sql = new ConnectionSettings { DatabaseName = "AppDb", AuthenticationType = SqlAuthenticationType.SqlServer };
        private static readonly ConnectionSettings Windows = new ConnectionSettings { DatabaseName = "AppDb", AuthenticationType = SqlAuthenticationType.Windows };

        [TestCase(18456, "Login failed", "login name and password")]
        [TestCase(4060, "Cannot open database", "cannot open database 'AppDb'")]
        [TestCase(18487, "expired", "expired")]
        [TestCase(53, "network-related", "could not be reached")]
        [TestCase(-2, "Execution Timeout Expired", "timed out")]
        [TestCase(0, "The certificate chain was issued by an authority that is not trusted.", "Trust server certificate")]
        [TestCase(-1, "Error Locating Server/Instance Specified", "SQL Server Browser")]
        [TestCase(10054, "An existing connection was forcibly closed (pre-login handshake)", "encryption mismatch")]
        [TestCase(-2146893019, "A connection was successfully established with the server, but then an error occurred during the pre-login handshake.", "Trust server certificate")]
        [TestCase(0, "Snix_PreLoginBeforeSuccessfulWrite (provider: SSL Provider, error: 31 - Encryption(ssl/tls) handshake failed)", "Trust server certificate")]
        [TestCase(-2146893022, "The target principal name is incorrect.", "different name")]
        [TestCase(0, "A network-related or instance-specific error occurred while establishing a connection to SQL Server.", "could not be reached")]
        [TestCase(0, "TypeInitializationException: The type initializer for 'Microsoft.Data.SqlClient.SNILoadHandle' threw an exception. | DllNotFoundException: Microsoft.Data.SqlClient.SNI.x64.dll", "client components could not be loaded")]
        public void Gives_specific_advice(int number, string message, string expected)
        {
            Assert.That(SqlErrorAdvisor.GetConnectionHint(number, message, Sql), Does.Contain(expected));
        }

        [Test]
        public void Login_failure_advice_depends_on_authentication_type()
        {
            Assert.That(SqlErrorAdvisor.GetConnectionHint(18456, "Login failed", Windows), Does.Contain("Windows account"));
        }
    }
}

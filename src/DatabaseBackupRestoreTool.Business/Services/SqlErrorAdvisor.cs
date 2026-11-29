using System;
using DatabaseBackupRestoreTool.Common.Models;

namespace DatabaseBackupRestoreTool.Business.Services
{
    /// <summary>Turns SQL Server / network connection errors into plain-language advice.</summary>
    public static class SqlErrorAdvisor
    {
        /// <summary>SEC_E_UNTRUSTED_ROOT (0x80090325): the certificate chain is not trusted.</summary>
        public const int UntrustedRootError = -2146893019;

        /// <summary>CERT_E_UNTRUSTEDROOT (0x800B0109).</summary>
        public const int CertUntrustedRootError = -2146762487;

        /// <summary>SEC_E_WRONG_PRINCIPAL (0x80090322): the certificate name does not match the server name.</summary>
        public const int WrongPrincipalError = -2146893022;

        public static string GetConnectionHint(int errorNumber, string message, ConnectionSettings settings)
        {
            string text = message ?? string.Empty;
            string database = settings == null ? "the database" : "'" + settings.DatabaseName + "'";
            bool windowsAuth = settings != null && settings.AuthenticationType == SqlAuthenticationType.Windows;

            if (Contains(text, "SNI") && (Contains(text, "DllNotFound") || Contains(text, "type initializer") || Contains(text, "Unable to load")))
            {
                return "The SQL Server client components could not be loaded. Make sure the Microsoft.Data.SqlClient.SNI.x64.dll / .x86.dll files "
                     + "are next to the application and the Microsoft Visual C++ Redistributable is installed, then restart the application.";
            }

            if (errorNumber == WrongPrincipalError || Contains(text, "name does not match") || Contains(text, "RemoteCertificateNameMismatch"))
            {
                return "The server's TLS certificate was issued for a different name. Connect using the exact host name in the certificate "
                     + "(usually the fully qualified domain name), or ask the DBA to install a certificate that matches the name you use.";
            }

            if (errorNumber == UntrustedRootError || errorNumber == CertUntrustedRootError
                || Contains(text, "certificate") || Contains(text, "not trusted") || Contains(text, "SSL Provider") || Contains(text, "ssl/tls"))
            {
                return "The server's TLS certificate is not trusted by this computer. Install a certificate issued by a trusted authority on the server "
                     + "(recommended), or - for development servers only - tick 'Trust server certificate'.";
            }

            if (Contains(text, "Error Locating Server/Instance") || errorNumber == 26)
            {
                return "The named instance could not be found. Check the instance name and that the SQL Server Browser service is running "
                     + "(UDP port 1434 open), or enter the instance's TCP port instead of its name.";
            }

            if (Contains(text, "pre-login handshake") || errorNumber == 10054)
            {
                return "The connection was closed during the pre-login handshake. This is usually an encryption mismatch: 'Strict' needs SQL Server 2022 "
                     + "or later, and older servers may not support TLS 1.2. Try 'Mandatory' encryption or ask the DBA to update TLS settings.";
            }

            switch (errorNumber)
            {
                case 18456:
                    return windowsAuth
                        ? "Login failed for your Windows account. Ask the DBA to create a login for it (or for a group you belong to), or use SQL Server authentication."
                        : "Login failed. Check the login name and password. The SQL Server error log contains the exact reason (look for the state number).";
                case 18452:
                    return "Windows authentication was rejected because the login comes from an untrusted domain. Use SQL Server authentication, "
                         + "or connect from a computer in a trusted domain.";
                case 18470:
                    return "The login is disabled on the server. Ask the DBA to enable it.";
                case 18487:
                case 18488:
                    return "The password has expired or must be changed. Change it (for example in SSMS) and try again.";
                case 4060:
                    return "The login works, but it cannot open database " + database + ". Check the database name (use 'List databases') "
                         + "and that the login has a user in that database.";
                case 916:
                    return "The login cannot access database " + database + " (no user mapping). Ask the DBA to grant access.";
                case 978:
                case 976:
                    return "The database is a secondary replica that does not accept this connection. Set Application intent to ReadOnly, "
                         + "or connect to the primary replica / availability group listener.";
                case -2:
                case 258:
                    return "The connection timed out. Check that the server name is correct and reachable, or increase the connect timeout.";
                case 2:
                case 53:
                case 40:
                case -1:
                case 11001:
                case 10060:
                case 10061:
                case 1225:
                    return "The server could not be reached. Check the server name, that SQL Server is running and accepts remote TCP/IP connections, "
                         + "and that no firewall blocks the port (default 1433).";
                case 233:
                    return "The server closed the connection. It may have reached its connection limit, or the login is not allowed to connect.";
            }

            if (Contains(text, "network-related") || Contains(text, "was not found or was not accessible"))
            {
                return "The server could not be reached. Check the server name, that SQL Server is running and accepts remote TCP/IP connections, "
                     + "and that no firewall blocks the port (default 1433).";
            }

            if (Contains(text, "timeout"))
            {
                return "The connection timed out. Check that the server is reachable, or increase the connect timeout.";
            }

            return errorNumber == 0
                ? "Check the connection settings. Technical details are shown below and written to the log."
                : "SQL Server returned error " + errorNumber + ". See the details below.";
        }

        private static bool Contains(string text, string fragment)
        {
            return text.IndexOf(fragment, StringComparison.OrdinalIgnoreCase) >= 0;
        }
    }
}

using System;
using System.Reflection;

namespace DatabaseBackupRestoreTool.Common.Configuration
{
    /// <summary>Facts about the current application run (registered as a singleton).</summary>
    public sealed class AppRuntimeInfo
    {
        public AppRuntimeInfo(Guid appSessionId, DateTime startedUtc, string version)
        {
            AppSessionId = appSessionId;
            StartedUtc = startedUtc;
            Version = version;
        }

        /// <summary>Unique ID of this application run, used to correlate log and audit entries.</summary>
        public Guid AppSessionId { get; }

        public DateTime StartedUtc { get; }

        /// <summary>Informational version of the entry assembly, e.g. "1.0.0-phase1".</summary>
        public string Version { get; }

        public static AppRuntimeInfo CreateForCurrentProcess(Assembly entryAssembly)
        {
            string version = null;
            if (entryAssembly != null)
            {
                var info = entryAssembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>();
                version = info != null ? info.InformationalVersion : entryAssembly.GetName().Version.ToString();
            }

            return new AppRuntimeInfo(Guid.NewGuid(), DateTime.UtcNow, version ?? "1.0.0");
        }
    }
}

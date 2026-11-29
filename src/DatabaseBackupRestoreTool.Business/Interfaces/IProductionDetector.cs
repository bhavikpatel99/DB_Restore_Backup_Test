using DatabaseBackupRestoreTool.Business.Models;
using DatabaseBackupRestoreTool.Common.Models;

namespace DatabaseBackupRestoreTool.Business.Interfaces
{
    /// <summary>Decides whether a connection targets production (declared environment or name patterns).</summary>
    public interface IProductionDetector
    {
        ProductionAssessment Assess(ConnectionSettings settings, ServerConnectionInfo serverInfo = null);
    }
}

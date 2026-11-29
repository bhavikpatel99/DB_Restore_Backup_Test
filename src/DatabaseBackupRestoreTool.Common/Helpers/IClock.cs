using System;

namespace DatabaseBackupRestoreTool.Common.Helpers
{
    /// <summary>Abstraction over the system clock so time-dependent logic is unit-testable.</summary>
    public interface IClock
    {
        DateTime UtcNow { get; }

        DateTime Now { get; }
    }

    public sealed class SystemClock : IClock
    {
        public DateTime UtcNow => DateTime.UtcNow;

        public DateTime Now => DateTime.Now;
    }
}

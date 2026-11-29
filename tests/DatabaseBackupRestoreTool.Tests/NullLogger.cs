using System;
using DatabaseBackupRestoreTool.Common.Logging;

namespace DatabaseBackupRestoreTool.Tests
{
    /// <summary>Logger that discards everything (for tests).</summary>
    internal sealed class NullLogger : IAppLogger
    {
        public IAppLogger ForContext<T>() { return this; }
        public IAppLogger ForContext(string sourceContext) { return this; }
        public void Debug(string messageTemplate, params object[] propertyValues) { }
        public void Information(string messageTemplate, params object[] propertyValues) { }
        public void Warning(string messageTemplate, params object[] propertyValues) { }
        public void Warning(Exception exception, string messageTemplate, params object[] propertyValues) { }
        public void Error(string messageTemplate, params object[] propertyValues) { }
        public void Error(Exception exception, string messageTemplate, params object[] propertyValues) { }
        public void Fatal(Exception exception, string messageTemplate, params object[] propertyValues) { }
    }
}

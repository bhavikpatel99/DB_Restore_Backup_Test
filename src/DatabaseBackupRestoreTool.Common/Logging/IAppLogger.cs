using System;

namespace DatabaseBackupRestoreTool.Common.Logging
{
    /// <summary>
    /// Application logging abstraction (structured, Serilog message-template syntax, e.g.
    /// <c>logger.Information("Executed {Script} in {ElapsedMs} ms", name, ms)</c>).
    /// Every message, string argument and exception is passed through <see cref="ISensitiveDataMasker"/>.
    /// Never pass passwords, tokens or full connection strings as arguments.
    /// </summary>
    public interface IAppLogger
    {
        /// <summary>Returns a logger whose entries are tagged with the given type as source.</summary>
        IAppLogger ForContext<T>();

        IAppLogger ForContext(string sourceContext);

        void Debug(string messageTemplate, params object[] propertyValues);

        void Information(string messageTemplate, params object[] propertyValues);

        void Warning(string messageTemplate, params object[] propertyValues);

        void Warning(Exception exception, string messageTemplate, params object[] propertyValues);

        void Error(string messageTemplate, params object[] propertyValues);

        void Error(Exception exception, string messageTemplate, params object[] propertyValues);

        void Fatal(Exception exception, string messageTemplate, params object[] propertyValues);
    }
}

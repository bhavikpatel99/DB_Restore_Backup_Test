using System;
using DatabaseBackupRestoreTool.Common.Helpers;

namespace DatabaseBackupRestoreTool.Common.Logging
{
    /// <summary><see cref="IAppLogger"/> implementation backed by Serilog, with secret masking.</summary>
    public sealed class SerilogAppLogger : IAppLogger
    {
        private readonly Serilog.ILogger _logger;
        private readonly ISensitiveDataMasker _masker;

        public SerilogAppLogger(Serilog.ILogger logger, ISensitiveDataMasker masker)
        {
            _logger = Guard.NotNull(logger, nameof(logger));
            _masker = Guard.NotNull(masker, nameof(masker));
        }

        public IAppLogger ForContext<T>()
        {
            return new SerilogAppLogger(_logger.ForContext<T>(), _masker);
        }

        public IAppLogger ForContext(string sourceContext)
        {
            return new SerilogAppLogger(_logger.ForContext(Serilog.Core.Constants.SourceContextPropertyName, sourceContext), _masker);
        }

        public void Debug(string messageTemplate, params object[] propertyValues)
        {
            _logger.Debug(MaskTemplate(messageTemplate), MaskValues(propertyValues));
        }

        public void Information(string messageTemplate, params object[] propertyValues)
        {
            _logger.Information(MaskTemplate(messageTemplate), MaskValues(propertyValues));
        }

        public void Warning(string messageTemplate, params object[] propertyValues)
        {
            _logger.Warning(MaskTemplate(messageTemplate), MaskValues(propertyValues));
        }

        public void Warning(Exception exception, string messageTemplate, params object[] propertyValues)
        {
            _logger.Warning(Sanitize(exception), MaskTemplate(messageTemplate), MaskValues(propertyValues));
        }

        public void Error(string messageTemplate, params object[] propertyValues)
        {
            _logger.Error(MaskTemplate(messageTemplate), MaskValues(propertyValues));
        }

        public void Error(Exception exception, string messageTemplate, params object[] propertyValues)
        {
            _logger.Error(Sanitize(exception), MaskTemplate(messageTemplate), MaskValues(propertyValues));
        }

        public void Fatal(Exception exception, string messageTemplate, params object[] propertyValues)
        {
            _logger.Fatal(Sanitize(exception), MaskTemplate(messageTemplate), MaskValues(propertyValues));
        }

        private string MaskTemplate(string template)
        {
            return _masker.Mask(template ?? string.Empty);
        }

        private object[] MaskValues(object[] values)
        {
            if (values == null || values.Length == 0)
            {
                return values;
            }

            var masked = new object[values.Length];
            for (int i = 0; i < values.Length; i++)
            {
                var text = values[i] as string;
                masked[i] = text != null ? _masker.Mask(text) : values[i];
            }

            return masked;
        }

        private Exception Sanitize(Exception exception)
        {
            return exception == null || exception is SanitizedException
                ? exception
                : new SanitizedException(exception, _masker);
        }
    }
}

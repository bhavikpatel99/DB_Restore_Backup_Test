using System;

namespace DatabaseBackupRestoreTool.Common.Logging
{
    /// <summary>
    /// Wraps an exception so that its text (message, type, stack trace, inner exceptions) is written to the
    /// log only after secret masking. Serilog renders exceptions via <see cref="ToString"/>.
    /// </summary>
    [Serializable]
    public sealed class SanitizedException : Exception
    {
        private readonly string _maskedText;

        public SanitizedException(Exception original, ISensitiveDataMasker masker)
            : base(masker.Mask(original == null ? string.Empty : original.Message))
        {
            OriginalTypeName = original == null ? "Unknown" : original.GetType().FullName;
            _maskedText = masker.Mask(original == null ? string.Empty : original.ToString());
        }

        public string OriginalTypeName { get; }

        public override string ToString()
        {
            return _maskedText;
        }
    }
}

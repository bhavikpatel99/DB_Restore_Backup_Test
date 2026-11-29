namespace DatabaseBackupRestoreTool.Common.Helpers
{
    /// <summary>
    /// Outcome of an operation that can fail for expected reasons (bad input, server unavailable),
    /// so callers do not need exceptions for normal control flow.
    /// </summary>
    public class OperationResult
    {
        protected OperationResult(bool succeeded, string message, string errorDetails)
        {
            Succeeded = succeeded;
            Message = message;
            ErrorDetails = errorDetails;
        }

        public bool Succeeded { get; }

        /// <summary>User-facing summary message.</summary>
        public string Message { get; }

        /// <summary>Technical detail for failures (already masked of secrets).</summary>
        public string ErrorDetails { get; }

        public static OperationResult Success(string message = null)
        {
            return new OperationResult(true, message, null);
        }

        public static OperationResult Failure(string message, string errorDetails = null)
        {
            return new OperationResult(false, message, errorDetails);
        }
    }

    /// <summary>Operation outcome carrying a value on success.</summary>
    public sealed class OperationResult<T> : OperationResult
    {
        private OperationResult(bool succeeded, T value, string message, string errorDetails)
            : base(succeeded, message, errorDetails)
        {
            Value = value;
        }

        public T Value { get; }

        public static OperationResult<T> Success(T value, string message = null)
        {
            return new OperationResult<T>(true, value, message, null);
        }

        public static new OperationResult<T> Failure(string message, string errorDetails = null)
        {
            return new OperationResult<T>(false, default(T), message, errorDetails);
        }
    }
}

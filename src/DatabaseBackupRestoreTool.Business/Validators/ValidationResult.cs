using System.Collections.Generic;
using System.Linq;

namespace DatabaseBackupRestoreTool.Business.Validators
{
    /// <summary>Errors block an operation; warnings are shown but do not block.</summary>
    public sealed class ValidationResult
    {
        private readonly List<string> _errors = new List<string>();
        private readonly List<string> _warnings = new List<string>();

        public IReadOnlyList<string> Errors => _errors;

        public IReadOnlyList<string> Warnings => _warnings;

        public bool IsValid => !_errors.Any();

        public ValidationResult AddError(string message)
        {
            _errors.Add(message);
            return this;
        }

        public ValidationResult AddWarning(string message)
        {
            _warnings.Add(message);
            return this;
        }
    }

    public interface IValidator<in T>
    {
        ValidationResult Validate(T instance);
    }
}

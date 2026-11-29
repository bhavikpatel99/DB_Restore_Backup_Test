using System.Collections.Generic;
using System.Linq;

namespace DatabaseBackupRestoreTool.Business.Validators
{
    /// <summary>Errors block an operation; warnings are shown but do not block.</summary>
    public sealed class ValidationResult
    {
        private readonly List<string> _errors = new List<string>();
        private readonly List<string> _warnings = new List<string>();
        private readonly Dictionary<string, string> _fieldErrors = new Dictionary<string, string>();
        private readonly Dictionary<string, string> _fieldWarnings = new Dictionary<string, string>();

        public IReadOnlyList<string> Errors => _errors;

        public IReadOnlyList<string> Warnings => _warnings;

        /// <summary>First error per field (field keys are defined by each validator).</summary>
        public IReadOnlyDictionary<string, string> FieldErrors => _fieldErrors;

        /// <summary>First warning per field.</summary>
        public IReadOnlyDictionary<string, string> FieldWarnings => _fieldWarnings;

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

        /// <summary>Adds an error attached to an input field (shown next to the field by the UI).</summary>
        public ValidationResult AddError(string field, string message)
        {
            _errors.Add(message);
            if (field != null && !_fieldErrors.ContainsKey(field))
            {
                _fieldErrors[field] = message;
            }

            return this;
        }

        public ValidationResult AddWarning(string field, string message)
        {
            _warnings.Add(message);
            if (field != null && !_fieldWarnings.ContainsKey(field))
            {
                _fieldWarnings[field] = message;
            }

            return this;
        }
    }

    public interface IValidator<in T>
    {
        ValidationResult Validate(T instance);
    }
}

using System;

namespace DatabaseBackupRestoreTool.Data.Repositories
{
    /// <summary>Kind of conflict reported by a stored procedure.</summary>
    public enum ConflictKind
    {
        DuplicateName,
        ConcurrencyConflict,
        NotFound
    }

    /// <summary>
    /// An expected, user-correctable data conflict (duplicate name, record changed by someone else,
    /// record no longer exists), translated from a THROW in a stored procedure.
    /// </summary>
    [Serializable]
    public sealed class RepositoryConflictException : Exception
    {
        public RepositoryConflictException(ConflictKind kind, string message, Exception innerException)
            : base(message, innerException)
        {
            Kind = kind;
        }

        public ConflictKind Kind { get; }
    }
}

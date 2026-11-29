using System;

namespace DatabaseBackupRestoreTool.Common.Helpers
{
    /// <summary>Argument validation helpers.</summary>
    public static class Guard
    {
        public static T NotNull<T>(T value, string parameterName) where T : class
        {
            if (value == null)
            {
                throw new ArgumentNullException(parameterName);
            }

            return value;
        }

        public static string NotNullOrWhiteSpace(string value, string parameterName)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new ArgumentException("Value cannot be null, empty or whitespace.", parameterName);
            }

            return value;
        }

        public static int InRange(int value, int min, int max, string parameterName)
        {
            if (value < min || value > max)
            {
                throw new ArgumentOutOfRangeException(parameterName, value, string.Format("Value must be between {0} and {1}.", min, max));
            }

            return value;
        }
    }
}

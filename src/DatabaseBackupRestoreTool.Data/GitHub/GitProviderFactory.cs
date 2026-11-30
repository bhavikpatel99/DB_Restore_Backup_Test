using System;
using System.Collections.Generic;
using System.Linq;
using DatabaseBackupRestoreTool.Common.Models;

namespace DatabaseBackupRestoreTool.Data.GitHub
{
    public sealed class GitProviderFactory : IGitProviderFactory
    {
        private readonly IReadOnlyDictionary<GitProviderType, IGitRepositoryProvider> _providers;

        public GitProviderFactory(IEnumerable<IGitRepositoryProvider> providers)
        {
            _providers = providers.ToDictionary(p => p.Provider);
        }

        public IGitRepositoryProvider Get(GitProviderType provider)
        {
            IGitRepositoryProvider implementation;
            if (!_providers.TryGetValue(provider, out implementation))
            {
                throw new NotSupportedException("Git provider '" + provider + "' is not supported.");
            }

            return implementation;
        }
    }
}

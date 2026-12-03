using GDF.ConfigRepository;

namespace GDF.ConfigImport.Tests
{
    /// <summary>Seeds repositories in tests through the editor-only writer.</summary>
    internal static class RepositoryWrites
    {
        internal static bool Put<TKey, TConfig>(this ConfigRepository<TKey, TConfig> repository, TKey key, TConfig config)
            where TConfig : Config<TKey>
        {
            return ((IConfigWriter<TKey, TConfig>)repository).TrySet(key, config);
        }
    }
}

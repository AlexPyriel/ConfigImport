using System.Collections.Generic;
using GDF.ConfigRepository;

namespace GDF.ConfigImport.Tests
{
    /// <summary>Repository whose import check (<see cref="HookItemCheck"/>) records what it saw.</summary>
    public sealed class HookItemRepository : ConfigRepository<TestItemId, TestItemConfig>
    {
        public string ErrorToReport;
        public int ValidateCalls;
        public int ApplyCalls;
        public int EntriesSeen;
        public readonly List<string> RemovedSeen = new();
        public readonly List<string> ReplaceWithSeen = new();
        public string ReplaceWithAddress;
        public bool SwordInCatalog;
        public string Compensation;
    }
}

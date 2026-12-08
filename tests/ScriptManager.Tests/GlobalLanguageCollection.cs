using Xunit;

namespace ScriptManager.Tests;

/// <summary>
/// Tests that switch the process-wide <c>Loc</c> language. They run alone, not in parallel with any
/// other test, so no test sees the language change underneath it.
/// </summary>
[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class GlobalLanguageCollection
{
    public const string Name = "Global language";
}

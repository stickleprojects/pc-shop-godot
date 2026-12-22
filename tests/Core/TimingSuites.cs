using Xunit;

namespace PcShop.Core.Tests;

/// <summary>The suites that time the code against a limit: xUnit runs this collection on its own, so that no other suite takes the cores while they are timed.</summary>
[CollectionDefinition(Name, DisableParallelization = true)]
public class TimingSuites
{
    /// <summary>The collection's name.</summary>
    public const string Name = "Timing";
}

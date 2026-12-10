namespace Robot.Core.Tests;

[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class TimingSensitiveTestsCollection
{
    public const string Name = "Robot timing-sensitive tests";
}

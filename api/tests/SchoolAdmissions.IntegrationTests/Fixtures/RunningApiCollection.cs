namespace SchoolAdmissions.IntegrationTests.Fixtures;

[CollectionDefinition(Name)]
public sealed class RunningApiCollection : ICollectionFixture<RunningApiFixture>
{
    public const string Name = "Running API";
}

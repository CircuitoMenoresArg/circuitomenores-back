namespace CircuitoMenores.Tests.Infrastructure;

[CollectionDefinition(Name)]
public sealed class ApiTestCollection : ICollectionFixture<CustomWebApplicationFactory>
{
    public const string Name = "ApiTestCollection";
}

namespace VictoryCenter.IntegrationTests.Utils.DbFixture;

[CollectionDefinition("SharedIntegrationTests", DisableParallelization = true)]
public class SharedIntegrationTestCollection : ICollectionFixture<IntegrationTestDbFixture>
{
}

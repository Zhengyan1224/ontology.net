using NSubstitute;
using OntologyPlatform.Models;
using OntologyPlatform.Repositories;
using OntologyPlatform.Services.Import;
using Xunit;

namespace OntologyPlatform.Tests;

public class ImportServiceTests
{
    [Fact]
    public async Task ImportEntityTypesAsync_CreatesNew_SkipsExisting()
    {
        var neo4j = Substitute.For<Services.Neo4jService>();
        var repo = Substitute.For<EntityTypeRepository>(neo4j);
        repo.GetByNameAsync("Customer").Returns((EntityType?)null);
        repo.GetByNameAsync("Order").Returns(new EntityType { Name = "Order" });

        var svc = new ImportService(repo, Substitute.For<RelationshipRepository>(Substitute.For<Services.Neo4jService>()),
            Substitute.For<RuleRepository>(Substitute.For<Services.Neo4jService>()),
            Substitute.For<InstanceRepository>(Substitute.For<Services.Neo4jService>()));

        var items = new List<EntityType>
        {
            new() { Name = "Customer", Description = "A customer" },
            new() { Name = "Order", Description = "An order" }
        };

        var result = await svc.ImportEntityTypesAsync(items);
        Assert.Equal(1, result.Created);
        Assert.Equal(1, result.Skipped);
        await repo.Received(1).CreateAsync(Arg.Is<EntityType>(e => e.Name == "Customer"));
    }

    [Fact]
    public async Task ImportRelationshipsAsync_CreatesNew_SkipsExisting()
    {
        var neo4j = Substitute.For<Services.Neo4jService>();
        var repo = Substitute.For<RelationshipRepository>(neo4j);
        repo.GetByNameAsync("owns").Returns((Relationship?)null);
        repo.GetByNameAsync("belongs-to").Returns(new Relationship { Name = "belongs-to" });

        var svc = new ImportService(Substitute.For<EntityTypeRepository>(Substitute.For<Services.Neo4jService>()), repo,
            Substitute.For<RuleRepository>(Substitute.For<Services.Neo4jService>()),
            Substitute.For<InstanceRepository>(Substitute.For<Services.Neo4jService>()));

        var items = new List<Relationship>
        {
            new() { Name = "owns", SourceEntityType = "Customer", TargetEntityType = "Order" },
            new() { Name = "belongs-to", SourceEntityType = "Item", TargetEntityType = "Order" }
        };

        var result = await svc.ImportRelationshipsAsync(items);
        Assert.Equal(1, result.Created);
        Assert.Equal(1, result.Skipped);
    }
}

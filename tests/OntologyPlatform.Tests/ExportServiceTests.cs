using System.Text.Json;
using NSubstitute;
using OntologyPlatform.Models;
using OntologyPlatform.Repositories;
using OntologyPlatform.Services.Export;
using Xunit;

namespace OntologyPlatform.Tests;

public class ExportServiceTests
{
    [Fact]
    public async Task ExportEntityTypesAsync_ReturnsAllEntityTypes()
    {
        var repo = Substitute.For<EntityTypeRepository>(Substitute.For<Services.Neo4jService>());
        var expected = new List<EntityType> { new() { Name = "Customer", Description = "A customer" } };
        repo.GetAllAsync().Returns(expected);

        var svc = new ExportService(repo, Substitute.For<RelationshipRepository>(Substitute.For<Services.Neo4jService>()),
            Substitute.For<RuleRepository>(Substitute.For<Services.Neo4jService>()),
            Substitute.For<InstanceRepository>(Substitute.For<Services.Neo4jService>()));

        var result = await svc.ExportEntityTypesAsync();
        Assert.Single(result);
        Assert.Equal("Customer", result[0].Name);
    }

    [Fact]
    public async Task ExportRelationshipsAsync_ReturnsAllRelationships()
    {
        var repo = Substitute.For<RelationshipRepository>(Substitute.For<Services.Neo4jService>());
        var expected = new List<Relationship> { new() { Name = "owns", SourceEntityType = "Customer", TargetEntityType = "Order" } };
        repo.GetAllAsync().Returns(expected);

        var svc = new ExportService(Substitute.For<EntityTypeRepository>(Substitute.For<Services.Neo4jService>()), repo,
            Substitute.For<RuleRepository>(Substitute.For<Services.Neo4jService>()),
            Substitute.For<InstanceRepository>(Substitute.For<Services.Neo4jService>()));

        var result = await svc.ExportRelationshipsAsync();
        Assert.Single(result);
        Assert.Equal("owns", result[0].Name);
    }

    [Fact]
    public async Task ExportRulesAsync_ReturnsAllRules()
    {
        var repo = Substitute.For<RuleRepository>(Substitute.For<Services.Neo4jService>());
        var expected = new List<BusinessRule> { new() { Name = "high-value-order", ConditionNl = "amount > 10000", ActionNl = "require approval" } };
        repo.GetAllAsync().Returns(expected);

        var svc = new ExportService(Substitute.For<EntityTypeRepository>(Substitute.For<Services.Neo4jService>()),
            Substitute.For<RelationshipRepository>(Substitute.For<Services.Neo4jService>()), repo,
            Substitute.For<InstanceRepository>(Substitute.For<Services.Neo4jService>()));

        var result = await svc.ExportRulesAsync();
        Assert.Single(result);
        Assert.Equal("high-value-order", result[0].Name);
    }
}

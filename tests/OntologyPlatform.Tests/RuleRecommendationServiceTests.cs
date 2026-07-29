using NSubstitute;
using OntologyPlatform.Repositories;
using OntologyPlatform.Services.LLM;
using OntologyPlatform.Services.Recommendation;
using Xunit;

namespace OntologyPlatform.Tests;

public class RuleRecommendationServiceTests
{
    private static (RuleRecommendationService svc, ILlmService llm) CreateService()
    {
        var llm = Substitute.For<ILlmService>();
        var neo4j = Substitute.For<Services.Neo4jService>();
        var entityTypeRepo = Substitute.For<EntityTypeRepository>(neo4j);
        entityTypeRepo.GetAllAsync().Returns([]);
        var relationshipRepo = Substitute.For<RelationshipRepository>(neo4j);
        relationshipRepo.GetAllAsync().Returns([]);
        var ruleRepo = Substitute.For<RuleRepository>(neo4j);
        ruleRepo.GetAllAsync().Returns([]);
        var svc = new RuleRecommendationService(llm, entityTypeRepo, relationshipRepo, ruleRepo);
        return (svc, llm);
    }

    [Fact]
    public async Task RecommendAsync_ReturnsParsedRules()
    {
        var (svc, llm) = CreateService();
        llm.ChatAsync(Arg.Any<string>(), Arg.Any<string>()).Returns("""
            [
                { "name": "approve-high-order", "description": "Approve high value orders", "condition": "order amount > 10000", "action": "require manager approval", "priority": 5, "explanation": "High value orders need oversight" }
            ]
            """);

        var result = await svc.RecommendAsync("payment");

        Assert.Single(result);
        Assert.Equal("approve-high-order", result[0].Name);
        Assert.Equal(5, result[0].Priority);
    }

    [Fact]
    public async Task RecommendAsync_HandlesMarkdownCodeBlock()
    {
        var (svc, llm) = CreateService();
        llm.ChatAsync(Arg.Any<string>(), Arg.Any<string>()).Returns("""
            ```json
            [{ "name": "test-rule", "description": "Test", "condition": "x > 1", "action": "do something", "priority": 3, "explanation": "test" }]
            ```
            """);

        var result = await svc.RecommendAsync();
        Assert.Single(result);
        Assert.Equal("test-rule", result[0].Name);
    }

    [Fact]
    public async Task RecommendAsync_ReturnsEmptyOnInvalidJson()
    {
        var (svc, llm) = CreateService();
        llm.ChatAsync(Arg.Any<string>(), Arg.Any<string>()).Returns("invalid json");

        var result = await svc.RecommendAsync();
        Assert.Empty(result);
    }
}

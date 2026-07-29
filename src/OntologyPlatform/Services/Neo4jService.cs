using Neo4j.Driver;

namespace OntologyPlatform.Services;

public class Neo4jService : IAsyncDisposable
{
    private readonly IDriver? _driver;
    private readonly Neo4jConfig _config;

    public Neo4jService(Neo4jConfig config)
    {
        _config = config;
        if (!string.IsNullOrEmpty(config.Uri))
        {
            _driver = GraphDatabase.Driver(
                config.Uri,
                AuthTokens.Basic(config.Username, config.Password));
        }
    }

    protected Neo4jService()
    {
        _config = new Neo4jConfig();
    }

    public IAsyncSession CreateSession()
    {
        if (_driver == null)
            throw new InvalidOperationException("Neo4j driver is not configured (URI is empty). Set Ontology:Neo4j:Uri in configuration.");
        return _driver.AsyncSession(o => o.WithDatabase("neo4j"));
    }

    public async Task ExecuteAsync(string cypher, object? parameters = null)
    {
        await using var session = CreateSession();
        await session.ExecuteWriteAsync(async tx =>
        {
            await tx.RunAsync(cypher, parameters);
        });
    }

    public async Task<T?> ExecuteScalarAsync<T>(string cypher, object? parameters = null)
    {
        await using var session = CreateSession();
        return await session.ExecuteReadAsync(async tx =>
        {
            var result = await tx.RunAsync(cypher, parameters);
            var record = await result.SingleAsync();
            return record[0].As<T>();
        });
    }

    public virtual async Task<List<IRecord>> ReadAsync(string cypher, object? parameters = null)
    {
        await using var session = CreateSession();
        return await session.ExecuteReadAsync(async tx =>
        {
            var result = await tx.RunAsync(cypher, parameters);
            return await result.ToListAsync();
        });
    }

    public async Task WriteAsync(string cypher, object? parameters = null)
    {
        await using var session = CreateSession();
        await session.ExecuteWriteAsync(async tx =>
        {
            await tx.RunAsync(cypher, parameters);
        });
    }

    public async ValueTask DisposeAsync()
    {
        await _driver.DisposeAsync();
    }
}

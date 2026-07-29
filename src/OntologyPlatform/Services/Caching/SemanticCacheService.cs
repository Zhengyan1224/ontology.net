using System.Collections.Concurrent;
using OntologyPlatform.Models;
using OntologyPlatform.Services.LLM;

namespace OntologyPlatform.Services.Caching;

public class SemanticCacheService
{
    private readonly ILlmService _llm;
    private readonly SemanticCacheConfig _config;
    private readonly ILogger<SemanticCacheService> _logger;
    private readonly ConcurrentDictionary<string, CacheEntry> _cache = new();

    public SemanticCacheService(ILlmService llm, SemanticCacheConfig config, ILogger<SemanticCacheService> logger)
    {
        _llm = llm;
        _config = config;
        _logger = logger;
    }

    public async Task<CacheEntry?> TryGetAsync(string question)
    {
        var embedding = await _llm.GetEmbeddingAsync(question);
        var threshold = _config.Threshold;

        var bestEntry = _cache.Values
            .Where(e => !e.IsExpired)
            .OrderByDescending(e => CosineSimilarity(e.Embedding, embedding))
            .FirstOrDefault();

        if (bestEntry != null && CosineSimilarity(bestEntry.Embedding, embedding) >= threshold)
        {
            _logger.LogInformation("Semantic cache HIT for question (similarity {Sim:F3})", CosineSimilarity(bestEntry.Embedding, embedding));
            return bestEntry;
        }

        return null;
    }

    public async Task SetAsync(string question, string responseJson)
    {
        var embedding = await _llm.GetEmbeddingAsync(question);
        var entry = new CacheEntry
        {
            QuestionHash = question,
            ResponseJson = responseJson,
            Embedding = embedding,
            TtlHours = _config.DefaultTtlHours
        };
        _cache[entry.Id] = entry;
        _logger.LogInformation("Cached reasoning result for question (hash: {Hash})", entry.Id[..8]);
    }

    public void RemoveExpired()
    {
        var expired = _cache.Values.Where(e => e.IsExpired).ToList();
        foreach (var entry in expired)
        {
            _cache.TryRemove(entry.Id, out _);
        }
        if (expired.Count > 0)
            _logger.LogInformation("Removed {Count} expired cache entries", expired.Count);
    }

    private static double CosineSimilarity(List<float> a, List<float> b)
    {
        if (a.Count != b.Count || a.Count == 0) return 0;
        double dot = 0, magA = 0, magB = 0;
        for (int i = 0; i < a.Count; i++)
        {
            dot += a[i] * b[i];
            magA += a[i] * a[i];
            magB += b[i] * b[i];
        }
        var denom = Math.Sqrt(magA) * Math.Sqrt(magB);
        return denom == 0 ? 0 : dot / denom;
    }
}

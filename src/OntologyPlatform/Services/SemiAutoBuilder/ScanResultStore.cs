using System.Collections.Concurrent;
using OntologyPlatform.Models;

namespace OntologyPlatform.Services.SemiAutoBuilder;

public class ScanResultStore
{
    private readonly ConcurrentDictionary<string, ScanData> _results = new();
    private readonly ConcurrentDictionary<string, SuggestData> _suggestions = new();

    public void Store(string dataSourceId, ScanData data) => _results[dataSourceId] = data;
    public ScanData? Get(string dataSourceId) => _results.TryGetValue(dataSourceId, out var d) ? d : null;
    public void Remove(string dataSourceId)
    {
        _results.TryRemove(dataSourceId, out _);
        _suggestions.TryRemove(dataSourceId, out _);
    }

    public void StoreSuggest(string dataSourceId, SuggestData data) => _suggestions[dataSourceId] = data;
    public SuggestData? GetSuggest(string dataSourceId) => _suggestions.TryGetValue(dataSourceId, out var d) ? d : null;
}

public class ScanData
{
    public List<TableSchema> Tables { get; set; } = [];
    public List<ViewSchema> Views { get; set; } = [];
    public List<ProcedureSchema> Procedures { get; set; } = [];
    public List<TableSchema> CustomQueries { get; set; } = [];
}

public class SuggestData
{
    public List<EntitySuggestion> Entities { get; set; } = [];
    public List<RelationshipSuggestion> Relationships { get; set; } = [];
}

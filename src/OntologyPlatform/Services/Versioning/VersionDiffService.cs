using System.Text.Json;
using OntologyPlatform.Models;
using OntologyPlatform.Models.McpTools;

namespace OntologyPlatform.Services.Versioning;

public class VersionDiffService
{
    private readonly VersionService _versionService;

    public VersionDiffService(VersionService versionService)
    {
        _versionService = versionService;
    }

    public async Task<ToolVersionDiff> ComputeDiffAsync(string fromTag, string toTag)
    {
        if (fromTag == toTag)
        {
            return new ToolVersionDiff
            {
                From = fromTag,
                To = toTag,
                Summary = new ToolVersionDiffSummary(),
                Changes = []
            };
        }

        var versions = await _versionService.GetAllVersionsAsync();

        var fromVersion = versions.FirstOrDefault(v => v.VersionTag == fromTag);
        var toVersion = versions.FirstOrDefault(v => v.VersionTag == toTag);

        if (fromVersion == null)
            throw new KeyNotFoundException($"Version tag not found: {fromTag}");
        if (toVersion == null)
            throw new KeyNotFoundException($"Version tag not found: {toTag}");

        var fromSnapshot = DeserializeSnapshot(fromVersion.SnapshotJson);
        var toSnapshot = DeserializeSnapshot(toVersion.SnapshotJson);

        var changes = new List<ToolChangeRecord>();

        changes.AddRange(ComputeEntityDiffs(fromSnapshot.Entities, toSnapshot.Entities));
        changes.AddRange(ComputeRelationshipDiffs(fromSnapshot.Relationships, toSnapshot.Relationships));
        changes.AddRange(ComputeRuleDiffs(fromSnapshot.Rules, toSnapshot.Rules));

        changes = changes.OrderBy(c => c.ObjectType).ThenBy(c => c.ObjectName).ThenBy(c => c.Kind).ToList();

        return new ToolVersionDiff
        {
            From = fromTag,
            To = toTag,
            Summary = new ToolVersionDiffSummary
            {
                Added = changes.Count(c => c.Kind == "ADD"),
                Modified = changes.Count(c => c.Kind == "MODIFY"),
                Deprecated = changes.Count(c => c.Kind == "DEPRECATE")
            },
            Changes = changes
        };
    }

    private static List<ToolChangeRecord> ComputeEntityDiffs(List<EntityType> from, List<EntityType> to)
    {
        var changes = new List<ToolChangeRecord>();
        var fromNames = from.Select(e => e.Name).ToHashSet();
        var toNames = to.Select(e => e.Name).ToHashSet();

        foreach (var name in toNames.Except(fromNames))
            changes.Add(new ToolChangeRecord { Kind = "ADD", ObjectType = "entity", ObjectName = name });

        foreach (var name in fromNames.Except(toNames))
            changes.Add(new ToolChangeRecord { Kind = "DEPRECATE", ObjectType = "entity", ObjectName = name });

        foreach (var name in fromNames.Intersect(toNames))
        {
            var f = from.First(e => e.Name == name);
            var t = to.First(e => e.Name == name);
            if (f.Description != t.Description || f.Status != t.Status)
            {
                changes.Add(new ToolChangeRecord
                {
                    Kind = "MODIFY",
                    ObjectType = "entity",
                    ObjectName = name,
                    FromState = f.Status,
                    ToState = t.Status
                });
            }
        }
        return changes;
    }

    private static List<ToolChangeRecord> ComputeRelationshipDiffs(List<Relationship> from, List<Relationship> to)
    {
        var changes = new List<ToolChangeRecord>();
        var fromNames = from.Select(r => r.Name).ToHashSet();
        var toNames = to.Select(r => r.Name).ToHashSet();

        foreach (var name in toNames.Except(fromNames))
            changes.Add(new ToolChangeRecord { Kind = "ADD", ObjectType = "relationship", ObjectName = name });
        foreach (var name in fromNames.Except(toNames))
            changes.Add(new ToolChangeRecord { Kind = "DEPRECATE", ObjectType = "relationship", ObjectName = name });

        return changes;
    }

    private static List<ToolChangeRecord> ComputeRuleDiffs(List<BusinessRule> from, List<BusinessRule> to)
    {
        var changes = new List<ToolChangeRecord>();
        var fromNames = from.Select(r => r.Name).ToHashSet();
        var toNames = to.Select(r => r.Name).ToHashSet();

        foreach (var name in toNames.Except(fromNames))
            changes.Add(new ToolChangeRecord { Kind = "ADD", ObjectType = "rule", ObjectName = name });
        foreach (var name in fromNames.Except(toNames))
            changes.Add(new ToolChangeRecord { Kind = "DEPRECATE", ObjectType = "rule", ObjectName = name });
        foreach (var name in fromNames.Intersect(toNames))
        {
            var f = from.First(r => r.Name == name);
            var t = to.First(r => r.Name == name);
            if (f.State != t.State || f.Priority != t.Priority)
            {
                changes.Add(new ToolChangeRecord
                {
                    Kind = "MODIFY",
                    ObjectType = "rule",
                    ObjectName = name,
                    FromState = f.State,
                    ToState = t.State
                });
            }
        }
        return changes;
    }

    private static (List<EntityType> Entities, List<Relationship> Relationships, List<BusinessRule> Rules) DeserializeSnapshot(string json)
    {
        var doc = JsonSerializer.Deserialize<SnapshotWrapper>(json);
        return (doc?.Entities ?? [], doc?.Relationships ?? [], doc?.Rules ?? []);
    }

    private class SnapshotWrapper
    {
        public List<EntityType> Entities { get; set; } = [];
        public List<Relationship> Relationships { get; set; } = [];
        public List<BusinessRule> Rules { get; set; } = [];
    }
}

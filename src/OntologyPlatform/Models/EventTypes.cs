namespace OntologyPlatform.Models;

public static class EventTypes
{
    public const string DecisionCompleted = "decision.completed";
    public const string DriftDetected = "drift.detected";
    public const string SemanticConflictDetected = "semantic.conflict.detected";
    public const string RuleConflictDetected = "rule.conflict.detected";

    public static readonly HashSet<string> All = new(StringComparer.OrdinalIgnoreCase)
    {
        DecisionCompleted, DriftDetected, SemanticConflictDetected, RuleConflictDetected
    };
}

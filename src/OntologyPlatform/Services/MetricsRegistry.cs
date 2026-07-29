using Prometheus;

namespace OntologyPlatform.Services;

public static class MetricsRegistry
{
    public static readonly Counter ReasoningCallsTotal = Metrics
        .CreateCounter("reasoning_calls_total", "Total number of reasoning calls");

    public static readonly Counter CacheHitsTotal = Metrics
        .CreateCounter("cache_hits_total", "Total number of semantic cache hits");

    public static readonly Counter CacheMissesTotal = Metrics
        .CreateCounter("cache_misses_total", "Total number of semantic cache misses");

    public static readonly Histogram ReasoningDuration = Metrics
        .CreateHistogram("reasoning_duration_seconds", "Duration of reasoning calls in seconds",
            new HistogramConfiguration
            {
                Buckets = [0.1, 0.5, 1, 2.5, 5, 10, 30, 60]
            });
}

using System.Collections.Concurrent;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.Extensions.Options;
using OntologyPlatform.Models;

namespace OntologyPlatform.Services.Callback;

public class CallbackTargetService
{
    private readonly ConcurrentDictionary<string, CallbackTarget> _targets = new();
    private readonly CallbacksConfig _config;

    public CallbackTargetService(CallbacksConfig config)
    {
        _config = config;
        foreach (var t in config.Targets)
        {
            if (!string.IsNullOrEmpty(t.Url))
                _targets[t.Id] = t;
        }
    }

    public string? DefaultCallbackUrl => _config.DefaultCallbackUrl;

    public IEnumerable<CallbackTarget> List() => _targets.Values;

    public CallbackTarget? Get(string id) => _targets.TryGetValue(id, out var t) ? t : null;

    public CallbackTarget Register(CallbackTarget target)
    {
        if (string.IsNullOrEmpty(target.Id))
            target.Id = Guid.NewGuid().ToString("N");
        if (string.IsNullOrEmpty(target.Name))
            throw new ArgumentException("name is required");
        if (string.IsNullOrEmpty(target.Url))
            throw new ArgumentException("url is required");
        _targets[target.Id] = target;
        return target;
    }

    public bool Remove(string id) => _targets.TryRemove(id, out _);

    public IEnumerable<CallbackTarget> ResolveTargetsForAction(string actionName)
    {
        foreach (var t in _targets.Values)
        {
            if (t.SubscribedActions.Count == 0 || t.SubscribedActions.Contains(actionName))
                yield return t;
        }
    }
}

public class CallbackDispatcher
{
    private readonly HttpClient _http;
    private readonly OntologySettings _settings;
    private readonly CallbackTargetService _targets;
    private readonly ILogger<CallbackDispatcher> _logger;

    public CallbackDispatcher(HttpClient http, OntologySettings settings, CallbackTargetService targets, ILogger<CallbackDispatcher> logger)
    {
        _http = http;
        _settings = settings;
        _targets = targets;
        _logger = logger;
    }

    public async Task<List<CallbackResult>> DispatchAsync(DecisionResult decision)
    {
        var results = new List<CallbackResult>();
        if (decision.Actions.Count == 0)
            return results;

        var recipientUrls = new HashSet<(string url, string? auth)>();
        foreach (var action in decision.Actions)
        {
            foreach (var target in _targets.ResolveTargetsForAction(action.Action))
                recipientUrls.Add((target.Url, target.AuthHeader));
        }
        if (recipientUrls.Count == 0 && !string.IsNullOrEmpty(_targets.DefaultCallbackUrl))
            recipientUrls.Add((_targets.DefaultCallbackUrl!, null));

        foreach (var (url, auth) in recipientUrls)
        {
            results.Add(await DispatchOnceAsync(decision, url, auth));
        }
        return results;
    }

    private async Task<CallbackResult> DispatchOnceAsync(DecisionResult decision, string callbackUrl, string? authHeader)
    {
        var payload = new CallbackPayload
        {
            DecisionId = decision.DecisionId,
            Conclusion = decision.Conclusion,
            Confidence = decision.Confidence,
            ConfidenceLevel = decision.ConfidenceLevel,
            ReasoningChain = decision.ReasoningChain,
            Actions = decision.Actions,
            Timestamp = decision.Timestamp
        };

        using var request = new HttpRequestMessage(HttpMethod.Post, callbackUrl)
        {
            Content = JsonContent.Create(payload, AppJsonSerializerContext.Default.CallbackPayload)
        };
        if (!string.IsNullOrEmpty(callbackUrl) && authHeader != null)
        {
            try
            {
                request.Headers.Authorization = AuthenticationHeaderValue.Parse(authHeader);
            }
            catch (FormatException ex)
            {
                _logger.LogWarning(ex, "Invalid AuthHeader format for callback URL {Url}", callbackUrl);
            }
        }

        for (int attempt = 1; attempt <= _settings.CallbackRetryCount; attempt++)
        {
            try
            {
                var response = await _http.SendAsync(request);
                if (response.IsSuccessStatusCode)
                {
                    return new CallbackResult
                    {
                        Success = true,
                        DecisionId = decision.DecisionId,
                        CallbackUrl = callbackUrl,
                        Attempts = attempt
                    };
                }
            }
            catch (Exception ex)
            {
                if (attempt == _settings.CallbackRetryCount)
                {
                    return new CallbackResult
                    {
                        Success = false,
                        DecisionId = decision.DecisionId,
                        CallbackUrl = callbackUrl,
                        Error = ex.Message,
                        Attempts = attempt
                    };
                }
            }

            await Task.Delay(_settings.CallbackRetryDelayMs * (int)Math.Pow(2, attempt - 1));
        }

        return new CallbackResult
        {
            Success = false,
            DecisionId = decision.DecisionId,
            CallbackUrl = callbackUrl,
            Error = "Max retries exceeded",
            Attempts = _settings.CallbackRetryCount
        };
    }
}



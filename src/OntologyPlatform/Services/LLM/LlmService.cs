using System.Net.Http.Json;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace OntologyPlatform.Services.LLM;

public interface ILlmService
{
    Task<string> ChatAsync(string systemPrompt, string userMessage, string? model = null);
    Task<T> ChatStructuredAsync<T>(string systemPrompt, string userMessage, string? model = null);
    Task<List<float>> GetEmbeddingAsync(string text);
    IAsyncEnumerable<string> ChatStreamingAsync(string systemPrompt, string userMessage, string? model = null, CancellationToken ct = default);
}

public class OpenAiLlmService : ILlmService
{
    private readonly HttpClient _chatHttp;
    private readonly HttpClient _embeddingHttp;
    private readonly LlmConfig _config;
    private readonly EmbeddingConfig _embeddingConfig;
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    public OpenAiLlmService(IHttpClientFactory httpFactory, LlmConfig config, EmbeddingConfig embeddingConfig)
    {
        _chatHttp = httpFactory.CreateClient("LlmChat");
        _embeddingHttp = httpFactory.CreateClient("LlmEmbedding");
        _config = config;
        _embeddingConfig = embeddingConfig;
    }

    public async Task<string> ChatAsync(string systemPrompt, string userMessage, string? model = null)
    {
        var body = new
        {
            model = model ?? _config.Model,
            messages = new[]
            {
                new { role = "system", content = systemPrompt },
                new { role = "user", content = userMessage }
            }
        };

        var response = await _chatHttp.PostAsJsonAsync("chat/completions", body, JsonOptions);
        response.EnsureSuccessStatusCode();
        var result = await response.Content.ReadFromJsonAsync<ChatResponse>(JsonOptions);
        return result?.Choices?.FirstOrDefault()?.Message?.Content ?? "";
    }

    public async Task<T> ChatStructuredAsync<T>(string systemPrompt, string userMessage, string? model = null)
    {
        var body = new
        {
            model = model ?? _config.Model,
            messages = new[]
            {
                new { role = "system", content = systemPrompt },
                new { role = "user", content = userMessage }
            }
        };

        var response = await _chatHttp.PostAsJsonAsync("chat/completions", body, JsonOptions);
        response.EnsureSuccessStatusCode();
        var result = await response.Content.ReadFromJsonAsync<ChatResponse>(JsonOptions);
        var content = result?.Choices?.FirstOrDefault()?.Message?.Content ?? "{}";
        return DeserializeStructured<T>(content);
    }

    private static T DeserializeStructured<T>(string content)
    {
        content = content.Trim();
        var start = content.IndexOf('[');
        var end = content.LastIndexOf(']');
        if (start >= 0 && end > start)
        {
            content = content[start..(end + 1)];
        }
        else
        {
            start = content.IndexOf('{');
            end = content.LastIndexOf('}');
            if (start >= 0 && end > start)
                content = content[start..(end + 1)];
        }
        return JsonSerializer.Deserialize<T>(content, JsonOptions) ?? throw new InvalidOperationException("Failed to deserialize structured response");
    }

    public async Task<List<float>> GetEmbeddingAsync(string text)
    {
        var body = new
        {
            model = _embeddingConfig.Model,
            input = text
        };

        var response = await _embeddingHttp.PostAsJsonAsync("embeddings", body, JsonOptions);
        response.EnsureSuccessStatusCode();
        var result = await response.Content.ReadFromJsonAsync<EmbeddingResponse>(JsonOptions);
        return result?.Data?.FirstOrDefault()?.Embedding ?? [];
    }

    public async IAsyncEnumerable<string> ChatStreamingAsync(string systemPrompt, string userMessage, string? model = null, [EnumeratorCancellation] CancellationToken ct = default)
    {
        var body = new
        {
            model = model ?? _config.Model,
            messages = new[]
            {
                new { role = "system", content = systemPrompt },
                new { role = "user", content = userMessage }
            },
            stream = true
        };

        using var request = new HttpRequestMessage(HttpMethod.Post, "chat/completions")
        {
            Content = JsonContent.Create(body, options: JsonOptions)
        };

        using var response = await _chatHttp.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
        response.EnsureSuccessStatusCode();

        using var stream = await response.Content.ReadAsStreamAsync(ct);
        using var reader = new StreamReader(stream);

        string? line;
        while ((line = await reader.ReadLineAsync(ct)) != null)
        {
            ct.ThrowIfCancellationRequested();
            if (string.IsNullOrWhiteSpace(line)) continue;
            if (!line.StartsWith("data: ")) continue;

            var data = line[6..];
            if (data == "[DONE]") yield break;

            using var doc = JsonDocument.Parse(data);
            var choices = doc.RootElement.GetProperty("choices");
            if (choices.GetArrayLength() == 0) continue;

            var delta = choices[0].GetProperty("delta");
            if (delta.TryGetProperty("content", out var content))
            {
                yield return content.GetString() ?? "";
            }
        }
    }

    private class ChatResponse
    {
        public List<Choice>? Choices { get; set; }
    }

    private class Choice
    {
        public Message? Message { get; set; }
    }

    private class Message
    {
        public string? Content { get; set; }
    }

    private class EmbeddingResponse
    {
        public List<EmbeddingData>? Data { get; set; }
    }

    private class EmbeddingData
    {
        public List<float>? Embedding { get; set; }
    }
}

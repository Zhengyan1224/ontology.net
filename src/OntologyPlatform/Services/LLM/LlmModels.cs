using System.Text.Json.Serialization;

namespace OntologyPlatform.Services.LLM;

public class ChatRequest
{
    public string Model { get; set; } = string.Empty;
    public ChatMessage[] Messages { get; set; } = [];
}

public class StreamChatRequest
{
    public string Model { get; set; } = string.Empty;
    public ChatMessage[] Messages { get; set; } = [];
    public bool Stream { get; set; } = true;
}

public class ChatMessage
{
    public string Role { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
}

public class ChatResponse
{
    public List<Choice>? Choices { get; set; }
}

public class Choice
{
    public Message? Message { get; set; }
}

public class Message
{
    public string? Content { get; set; }
}

public class EmbeddingRequest
{
    public string Model { get; set; } = string.Empty;
    public string Input { get; set; } = string.Empty;
}

public class EmbeddingResponse
{
    public List<EmbeddingData>? Data { get; set; }
}

public class EmbeddingData
{
    public List<float>? Embedding { get; set; }
}

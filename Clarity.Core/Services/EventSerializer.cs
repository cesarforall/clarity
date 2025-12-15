using System.Text.Json;
using System.Text.Json.Serialization;

namespace Clarity.Core.Services;

public class EventSerializer
{
    private static readonly JsonSerializerOptions _options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = false,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Converters = { new JsonStringEnumConverter() }
    };

    public string Serialize<T>(T payload) where T : class
    {
        if (payload == null)
            throw new ArgumentNullException(nameof(payload));
        return JsonSerializer.Serialize(payload, payload.GetType(), _options);
    }

    public T Deserialize<T>(string json) where T : class
    {
        if (string.IsNullOrWhiteSpace(json))
            throw new ArgumentException("JSON cannot be null or empty", nameof(json));

        return JsonSerializer.Deserialize<T>(json, _options)
            ?? throw new InvalidOperationException($"Failed to deserialize JSON to {typeof(T).Name}");
    }

    public object Deserialize(string json, Type type)
    {
        if (string.IsNullOrWhiteSpace(json))
            throw new ArgumentException("JSON cannot be null or empty", nameof(json));

        return JsonSerializer.Deserialize(json, type, _options)
            ?? throw new InvalidOperationException($"Failed to deserialize JSON to {type.Name}");
    }
}

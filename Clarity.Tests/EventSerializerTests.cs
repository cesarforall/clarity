using Clarity.Core.Events.Payloads;
using Clarity.Core.Services;

namespace Clarity.Tests;

public class EventSerializerTests
{
    private readonly EventSerializer _serializer;

    public EventSerializerTests()
    {
        _serializer = new EventSerializer();
    }

    [Fact]
    public void Serialize_TimerStartedPayload_ShouldReturnValidJson()
    {
        var payload = new TimerStartedPayload
        {
            TaskId = "task-123",
            ProjectId = "project-456",
            StartTime = new DateTime(2025, 1, 1, 12, 0, 0, DateTimeKind.Utc)
        };

        var json = _serializer.Serialize(payload);

        Assert.NotNull(json);
        Assert.Contains("task-123", json);
        Assert.Contains("project-456", json);
    }

    [Fact]
    public void Deserialize_ValidJson_ShouldReturnPayload()
    {
        var json = """{"taskId":"task-123","projectId":"project-456","startTime":"2025-01-01T12:00:00Z"}""";

        var payload = _serializer.Deserialize<TimerStartedPayload>(json);

        Assert.NotNull(payload);
        Assert.Equal("task-123", payload.TaskId);
        Assert.Equal("project-456", payload.ProjectId);
    }

    [Fact]
    public void Serialize_Deserialize_RoundTrip_ShouldPreserveData()
    {
        var original = new TaskRecategorizedPayload
        {
            TaskId = "task-123",
            OldProjectId = "old-proj",
            NewProjectId = "new-proj",
            OldTagIds = new List<string> { "tag1", "tag2" },
            NewTagIds = new List<string> { "tag3", "tag4" }
        };

        var json = _serializer.Serialize(original);
        var deserialized = _serializer.Deserialize<TaskRecategorizedPayload>(json);

        Assert.Equal(original.TaskId, deserialized.TaskId);
        Assert.Equal(original.OldProjectId, deserialized.OldProjectId);
        Assert.Equal(original.NewProjectId, deserialized.NewProjectId);
        Assert.Equal(original.OldTagIds, deserialized.OldTagIds);
        Assert.Equal(original.NewTagIds, deserialized.NewTagIds);
    }

    [Fact]
    public void Deserialize_NullJson_ShouldThrowException()
    {
        Assert.Throws<ArgumentException>(() => _serializer.Deserialize<TimerStartedPayload>(null!));
    }

    [Fact]
    public void Deserialize_EmptyJson_ShouldThrowException()
    {
        Assert.Throws<ArgumentException>(() => _serializer.Deserialize<TimerStartedPayload>(""));
    }
}

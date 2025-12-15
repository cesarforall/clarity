namespace Clarity.Core.Events;

/// <summary>
/// Generic base event with strongly-typed payload
/// </summary>
public abstract class BaseEvent<TPayload> : BaseEvent where TPayload : IEventPayload
{
    public TPayload Payload { get; set; } = default!;

    public override IEventPayload GetPayload() => Payload;

    protected BaseEvent()
    {
        EventType = GetType().Name;
    }
}

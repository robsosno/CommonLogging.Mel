namespace JSimple.Logging;

/// <summary>
/// When <see cref="JSimpleFormatter"/> writes the <c>EventId</c> (and <c>EventName</c>) fields.
/// Selected by <see cref="JSimpleFormatterOptions.ShowEventId"/>; binds from configuration by name
/// (<c>"NonDefault"</c>) or by number (<c>0</c>).
/// </summary>
public enum ShowEvent
{
    /// <summary>
    /// Write the event id only when it differs from the default — a non-zero id or a named event.
    /// Entries logged without an event id (<c>LogInformation(...)</c>, Common.Logging <c>ILog</c>
    /// calls), which carry id <c>0</c> and no name, get no <c>EventId</c> field. The default.
    /// </summary>
    NonDefault = 0,

    /// <summary>Never write <c>EventId</c> or <c>EventName</c>.</summary>
    Never = 1,

    /// <summary>Always write <c>EventId</c>, including <c>0</c>; <c>EventName</c> when it is set.</summary>
    Always = 2,
}

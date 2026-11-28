using Microsoft.Extensions.Logging.Console;

namespace JSimple.Logging;

/// <summary>
/// Options for <see cref="JSimpleFormatter"/>. Derives from <see cref="ConsoleFormatterOptions"/>
/// so the inherited <see cref="ConsoleFormatterOptions.IncludeScopes"/>,
/// <see cref="ConsoleFormatterOptions.TimestampFormat"/> and
/// <see cref="ConsoleFormatterOptions.UseUtcTimestamp"/> bind from configuration the same way the
/// built-in <c>simple</c>/<c>json</c> formatter options do — i.e. from the
/// <c>Logging:Console:FormatterOptions</c> section of <c>appsettings.json</c>.
/// </summary>
/// <remarks>
/// Example configuration:
/// <code>
/// {
///   "Logging": {
///     "Console": {
///       "FormatterName": "jsimple",
///       "FormatterOptions": {
///         "IncludeScopes": true,
///         "IncludeSystemScopes": false,
///         "TimestampFormat": "yyyy-MM-ddTHH:mm:ss.fffzzz",
///         "UseUtcTimestamp": true,
///         "WriteIndented": false,
///         "SystemScopeKeys": [ "CorrelationId" ]
///       }
///     }
///   }
/// }
/// </code>
/// </remarks>
public sealed class JSimpleFormatterOptions : ConsoleFormatterOptions
{
    /// <summary>
    /// When <see langword="true"/>, JSON is pretty-printed (indented, multi-line). When
    /// <see langword="false"/> (the default), each log entry is written as a single compact line
    /// (newline-delimited JSON / NDJSON), which is what most log shippers expect.
    /// </summary>
    public bool WriteIndented { get; set; }

    /// <summary>
    /// When <see langword="true"/> (the default), the message template's own named arguments — e.g.
    /// <c>{OrderId}</c> in <c>"Processing {OrderId}"</c> — are written as top-level JSON properties
    /// in addition to being rendered into the <c>Message</c> text. Set to <see langword="false"/> to
    /// keep only the rendered <c>Message</c>. A message argument whose name collides with a reserved
    /// core field is skipped; where a message argument and a scope value share a name, the message
    /// argument wins.
    /// </summary>
    public bool IncludeMessageArguments { get; set; } = true;

    /// <summary>
    /// Controls whether framework-defined scope values (see <see cref="SystemScopeKeys"/>) are
    /// emitted when <see cref="ConsoleFormatterOptions.IncludeScopes"/> is enabled.
    /// </summary>
    /// <remarks>
    /// In hosted applications the runtime pushes its own scopes (request id, connection id, MVC
    /// action, …) alongside any scope the application opens. Set this to <see langword="false"/> to
    /// keep your own scope key/value pairs in the output while suppressing the system ones. Has no
    /// effect when <see cref="ConsoleFormatterOptions.IncludeScopes"/> is <see langword="false"/>
    /// (then no scopes are written at all). Defaults to <see langword="true"/> — the same entries
    /// you would otherwise see.
    /// </remarks>
    public bool IncludeSystemScopes { get; set; } = true;

    /// <summary>
    /// The set of scope key names treated as "system" / framework-defined for the purposes of
    /// <see cref="IncludeSystemScopes"/>. Comparison is case-insensitive. Seeded with the well-known
    /// ASP.NET Core / Generic Host scope keys; configuration values bind additively, so listing more
    /// keys in <c>appsettings.json</c> extends this set rather than replacing it.
    /// </summary>
    public ISet<string> SystemScopeKeys { get; } = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        // ASP.NET Core hosting (HostingApplicationDiagnostics)
        "RequestId",
        "RequestPath",
        // Kestrel connection (ConnectionLogScope)
        "ConnectionId",
        // MVC / endpoint routing (ActionLogScope, endpoint middleware)
        "ActionId",
        "ActionName",
        "EndpointName",
        // Distributed-tracing identifiers surfaced as scope state
        "SpanId",
        "TraceId",
        "ParentId",
    };
}

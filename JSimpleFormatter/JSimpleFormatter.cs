using System.Collections;
using System.Collections.Concurrent;
using System.Globalization;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Logging.Console;
using Microsoft.Extensions.Options;
using MelLogLevel = Microsoft.Extensions.Logging.LogLevel;

namespace JSimple.Logging;

/// <summary>
/// A Microsoft.Extensions.Logging <see cref="ConsoleFormatter"/> that writes each log entry as a
/// single JSON object using the built-in <c>System.Text.Json</c> writer. Register it with
/// <see cref="JSimpleConsoleLoggerExtensions.AddJSimpleConsole(ILoggingBuilder)"/> or by setting the
/// console <c>FormatterName</c> to <see cref="FormatterName"/>.
/// </summary>
/// <remarks>
/// <para>
/// Output is newline-delimited JSON (one object per line) by default; set
/// <see cref="JSimpleFormatterOptions.WriteIndented"/> for pretty-printed output. A line has the
/// shape:
/// </para>
/// <code>
/// {"Timestamp":"2026-06-26T10:00:00.000Z","LogLevel":"Information","Category":"My.Svc","ThreadId":7,"Message":"Done","OrderId":42}
/// </code>
/// <para>
/// <c>Timestamp</c> is written only when <see cref="ConsoleFormatterOptions.TimestampFormat"/> is
/// set; <c>EventId</c> follows <see cref="JSimpleFormatterOptions.ShowEventId"/> and <c>ThreadId</c>
/// <see cref="JSimpleFormatterOptions.ShowThreadId"/>.
/// </para>
/// <para>
/// When scope logging is enabled (<see cref="ConsoleFormatterOptions.IncludeScopes"/>), the
/// key/value pairs carried by each scope are written as top-level properties — <em>on par with</em>
/// the message — rather than nested under a separate object. Key/value scopes are message-template
/// scopes, any <c>IEnumerable&lt;KeyValuePair&lt;string, object?&gt;&gt;</c> or
/// <c>IEnumerable&lt;KeyValuePair&lt;string, string?&gt;&gt;</c>, any <see cref="IDictionary"/>
/// (e.g. <c>Dictionary&lt;string, int&gt;</c>) and a single <c>KeyValuePair&lt;string, T&gt;</c>.
/// Other (plain) scopes are collected into a <c>"Scopes"</c> string array so nothing is lost.
/// Framework-pushed scopes can be filtered out via
/// <see cref="JSimpleFormatterOptions.IncludeSystemScopes"/> /
/// <see cref="JSimpleFormatterOptions.SystemScopeKeys"/>.
/// </para>
/// <para>
/// Reserved top-level property names (<c>Timestamp</c>, <c>LogLevel</c>, <c>Category</c>,
/// <c>EventId</c>, <c>EventName</c>, <c>ThreadId</c>, <c>Message</c>, <c>Exception</c>,
/// <c>Scopes</c>) always win: a scope key colliding with one of them, or a duplicate scope key, is
/// skipped so the emitted JSON never contains duplicate property names.
/// </para>
/// </remarks>
public sealed class JSimpleFormatter : ConsoleFormatter, IDisposable
{
    /// <summary>The formatter name used to select this formatter (<c>"jsimple"</c>).</summary>
    public const string FormatterName = "jsimple";

    private const string OriginalFormatKey = "{OriginalFormat}";

    // Reserved property names that may never be overwritten by a scope key.
    private static readonly HashSet<string> ReservedNames = new(StringComparer.Ordinal)
    {
        "Timestamp", "LogLevel", "Category", "EventId", "EventName", "ThreadId", "Message", "Exception", "Scopes",
    };

    // DateOnly / TimeOnly exist only on .NET 6+. This assembly targets netstandard2.0, so they are
    // looked up at runtime (null on older frameworks, where no value can have those types anyway).
    private static readonly Type? DateOnlyType = Type.GetType("System.DateOnly", throwOnError: false);
    private static readonly Type? TimeOnlyType = Type.GetType("System.TimeOnly", throwOnError: false);

    // ISO 8601 date / time-of-day. Literal separators so no culture can change them; FFFFFFF drops
    // trailing zeros (and the '.' when the fraction is zero), like System.Text.Json does for DateTime.
    private const string IsoDateFormat = "yyyy'-'MM'-'dd";
    private const string IsoTimeFormat = "HH':'mm':'ss.FFFFFFF";

    // Per KeyValuePair<string, T> type: reads Key/Value of a boxed pair. Null for any other generic
    // type, so each scope type is inspected by reflection only once.
    private static readonly ConcurrentDictionary<Type, Func<object, KeyValuePair<string, object?>>?> PairReaders = new();

    // Per-thread scratch buffer: the default console logger drains its queue on a single thread, but
    // ThreadStatic keeps this correct even if a provider writes from several threads.
    [ThreadStatic] private static MemoryStream? _buffer;

    private readonly IDisposable? _optionsReloadToken;
    private JSimpleFormatterOptions _options;

    /// <summary>
    /// Creates the formatter. <paramref name="options"/> is supplied by DI; the current value is
    /// cached and refreshed whenever configuration reloads.
    /// </summary>
    public JSimpleFormatter(IOptionsMonitor<JSimpleFormatterOptions> options)
        : base(FormatterName)
    {
        _options            = options.CurrentValue;
        _optionsReloadToken = options.OnChange(updated => _options = updated);
    }

    /// <inheritdoc/>
    public void Dispose() => _optionsReloadToken?.Dispose();

    /// <inheritdoc/>
    public override void Write<TState>(
        in LogEntry<TState>      logEntry,
        IExternalScopeProvider?  scopeProvider,
        TextWriter               textWriter)
    {
        var options = _options;

        string message = logEntry.Formatter?.Invoke(logEntry.State, logEntry.Exception) ?? string.Empty;
        if (message.Length == 0 && logEntry.Exception is null)
            return; // nothing useful to emit — mirrors the built-in formatters

        var stream = _buffer ??= new MemoryStream(256);
        stream.SetLength(0);

        var writerOptions = new JsonWriterOptions
        {
            Indented   = options.WriteIndented,
            IndentSize = Math.Min(Math.Max(options.IndentationWidth, 0), 127),
            // Relaxed escaping keeps non-ASCII (e.g. Polish diacritics) and characters such as
            // '<' '>' '&' readable in the console instead of \uXXXX-escaped.
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        };

        using (var json = new Utf8JsonWriter(stream, writerOptions))
        {
            json.WriteStartObject();

            if (!string.IsNullOrEmpty(options.TimestampFormat))
                WriteTimestamp(json, options);
            json.WriteString("LogLevel", GetLogLevelString(logEntry.LogLevel));
            json.WriteString("Category", logEntry.Category);
            WriteEventId(json, logEntry.EventId, options.ShowEventId);
            if (options.ShowThreadId)
                json.WriteNumber("ThreadId", Environment.CurrentManagedThreadId);
            json.WriteString("Message", message);

            // Message template arguments and scope values are written as top-level properties through
            // a shared dedup set (lazily seeded with the reserved core names), so neither can clobber
            // a core field or each other. Message arguments are written first, so on a name clash the
            // message's own value — the more specific one — wins.
            HashSet<string>? written = options.IncludeMessageArguments
                ? WriteStateValues(json, logEntry.State, options)
                : null;

            if (options.IncludeScopes && scopeProvider is not null)
                WriteScopes(json, scopeProvider, options, written);

            if (logEntry.Exception is not null)
                json.WriteString("Exception", logEntry.Exception.ToString());

            json.WriteEndObject();
            json.Flush();
        }

        textWriter.Write(Encoding.UTF8.GetString(stream.GetBuffer(), 0, (int)stream.Length));
        textWriter.Write(Environment.NewLine);
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    private static void WriteTimestamp(Utf8JsonWriter json, JSimpleFormatterOptions options)
    {
        DateTimeOffset now = options.UseUtcTimestamp ? DateTimeOffset.UtcNow : DateTimeOffset.Now;
        // Always the invariant culture: machine-readable output must not depend on the host's
        // calendar (e.g. th-TH would otherwise print the Buddhist year) or on its separators.
        json.WriteString("Timestamp", now.ToString(options.TimestampFormat, CultureInfo.InvariantCulture));
    }

    private static void WriteEventId(Utf8JsonWriter json, EventId eventId, ShowEvent show)
    {
        bool hasName = !string.IsNullOrEmpty(eventId.Name);
        bool write = show switch
        {
            ShowEvent.Always => true,
            ShowEvent.Never  => false,
            // NonDefault (and any undefined value): EventId 0 with no name is MEL's "no event id".
            _                => eventId.Id != 0 || hasName,
        };
        if (!write)
            return;

        json.WriteNumber("EventId", eventId.Id);
        if (hasName)
            json.WriteString("EventName", eventId.Name);
    }

    /// <summary>
    /// Writes the message template's named arguments (the log entry <paramref name="state"/>, when it
    /// carries key/value pairs) as top-level properties, skipping <c>{OriginalFormat}</c>, reserved
    /// names, duplicates and — unless enabled — null values. Returns the (possibly newly-allocated)
    /// dedup set so scope rendering can continue against the same names.
    /// </summary>
    private static HashSet<string>? WriteStateValues<TState>(
        Utf8JsonWriter json, TState state, JSimpleFormatterOptions options)
    {
        HashSet<string>? written = null;
        if (state is IEnumerable<KeyValuePair<string, object?>> pairs)
        {
            foreach (var pair in pairs)
            {
                if (pair.Key == OriginalFormatKey)
                    continue;
                if (pair.Value is null && !options.IncludeNullValues)
                    continue;

                written ??= new HashSet<string>(ReservedNames, StringComparer.Ordinal);
                if (!written.Add(pair.Key))
                    continue;

                WriteValue(json, pair.Key, pair.Value);
            }
        }
        return written;
    }

    private static void WriteScopes(
        Utf8JsonWriter          json,
        IExternalScopeProvider  scopeProvider,
        JSimpleFormatterOptions options,
        HashSet<string>?        written)
    {
        var state = new ScopeState(json, options) { Written = written };

        // Static lambda: all per-entry state flows through the mutable `st` holder, so no closure
        // is allocated. Key/value scopes are flattened to top-level properties; plain scopes are
        // gathered for the trailing "Scopes" array.
        scopeProvider.ForEachScope(static (scope, st) =>
        {
            switch (scope)
            {
                case null:
                    break;

                // Message-template scopes, Dictionary<string, object?>, ActivityTrackingOptions.Tags.
                case IEnumerable<KeyValuePair<string, object?>> pairs:
                    foreach (var pair in pairs)
                        WriteScopeValue(st, pair.Key, pair.Value);
                    break;

                // Dictionary<string, string>, ActivityTrackingOptions.Baggage. KeyValuePair is a
                // struct, so these do not match the <string, object?> case above.
                case IEnumerable<KeyValuePair<string, string?>> stringPairs:
                    foreach (var pair in stringPairs)
                        WriteScopeValue(st, pair.Key, pair.Value);
                    break;

                // Any other dictionary, e.g. Dictionary<string, int>, Hashtable.
                case IDictionary dictionary:
                    foreach (DictionaryEntry entry in dictionary)
                    {
                        string? key = entry.Key as string ?? Convert.ToString(entry.Key, CultureInfo.InvariantCulture);
                        if (key is not null)
                            WriteScopeValue(st, key, entry.Value);
                    }
                    break;

                // A single KeyValuePair<string, T>.
                case KeyValuePair<string, object?> pair:
                    WriteScopeValue(st, pair.Key, pair.Value);
                    break;

                default:
                    if (TryReadPair(scope, out var single))
                        WriteScopeValue(st, single.Key, single.Value);
                    else
                        (st.Plain ??= []).Add(scope.ToString() ?? string.Empty);
                    break;
            }
        }, state);

        if (state.Plain is { Count: > 0 })
        {
            json.WriteStartArray("Scopes");
            foreach (string s in state.Plain)
                json.WriteStringValue(s);
            json.WriteEndArray();
        }
    }

    /// <summary>
    /// Writes one scope key/value pair unless it is <c>{OriginalFormat}</c>, a filtered system key,
    /// a suppressed null, a reserved name or a key already written.
    /// </summary>
    private static void WriteScopeValue(ScopeState st, string key, object? value)
    {
        if (key == OriginalFormatKey)
            return;
        if (value is null && !st.Options.IncludeNullValues)
            return;
        if (!st.Options.IncludeSystemScopes && st.Options.SystemScopeKeys.Contains(key))
            return;

        // Seeded with reserved names so a scope can never clobber a core field, and so duplicate
        // scope keys collapse to the first one (valid, non-duplicated JSON).
        var seen = st.Written ??= new HashSet<string>(ReservedNames, StringComparer.Ordinal);
        if (!seen.Add(key))
            return;

        WriteValue(st.Json, key, value);
    }

    /// <summary>Reads a boxed <c>KeyValuePair&lt;string, T&gt;</c> of any <c>T</c>.</summary>
    private static bool TryReadPair(object scope, out KeyValuePair<string, object?> pair)
    {
        Type type = scope.GetType();
        if (type.IsGenericType && PairReaders.GetOrAdd(type, CreatePairReader) is { } read)
        {
            pair = read(scope);
            return true;
        }
        pair = default;
        return false;
    }

    private static Func<object, KeyValuePair<string, object?>>? CreatePairReader(Type type)
    {
        if (type.GetGenericTypeDefinition() != typeof(KeyValuePair<,>) ||
            type.GetGenericArguments()[0] != typeof(string))
            return null;

        var keyProperty   = type.GetProperty(nameof(KeyValuePair<string, object>.Key))!;
        var valueProperty = type.GetProperty(nameof(KeyValuePair<string, object>.Value))!;
        return boxed => new KeyValuePair<string, object?>(
            (string?)keyProperty.GetValue(boxed) ?? string.Empty,
            valueProperty.GetValue(boxed));
    }

    /// <summary>Mutable holder threaded through <see cref="IExternalScopeProvider.ForEachScope"/>.</summary>
    private sealed class ScopeState
    {
        internal readonly Utf8JsonWriter          Json;
        internal readonly JSimpleFormatterOptions Options;
        internal HashSet<string>?                 Written;
        internal List<string>?                    Plain;

        internal ScopeState(Utf8JsonWriter json, JSimpleFormatterOptions options)
        {
            Json    = json;
            Options = options;
        }
    }

    private static void WriteValue(Utf8JsonWriter json, string key, object? value)
    {
        switch (value)
        {
            case null:        json.WriteNull(key);             break;
            case string s:    json.WriteString(key, s);        break;
            case bool b:      json.WriteBoolean(key, b);       break;
            case int i:       json.WriteNumber(key, i);        break;
            case long l:      json.WriteNumber(key, l);        break;
            case uint ui:     json.WriteNumber(key, ui);       break;
            case ulong ul:    json.WriteNumber(key, ul);       break;
            case short sh:    json.WriteNumber(key, sh);       break;
            case byte by:     json.WriteNumber(key, by);       break;
            case decimal m:   json.WriteNumber(key, m);        break;
            case double d when !double.IsNaN(d) && !double.IsInfinity(d): json.WriteNumber(key, d); break;
            case float f when !float.IsNaN(f) && !float.IsInfinity(f):    json.WriteNumber(key, f); break;
            // ISO 8601 via System.Text.Json instead of the culture-dependent ToString().
            case DateTime dt:        json.WriteString(key, dt);  break;
            case DateTimeOffset dto: json.WriteString(key, dto); break;
            case Guid g:             json.WriteString(key, g);   break;
            // ISO 8601 date only (2026-11-29) / time of day only (17:50:22.123).
            case IFormattable date when value.GetType() == DateOnlyType:
                json.WriteString(key, date.ToString(IsoDateFormat, CultureInfo.InvariantCulture)); break;
            case IFormattable time when value.GetType() == TimeOnlyType:
                json.WriteString(key, time.ToString(IsoTimeFormat, CultureInfo.InvariantCulture)); break;
            case IFormattable fmt:   json.WriteString(key, fmt.ToString(null, CultureInfo.InvariantCulture)); break;
            default:          json.WriteString(key, value.ToString()); break;
        }
    }

    private static string GetLogLevelString(MelLogLevel level) => level switch
    {
        MelLogLevel.Trace       => "Trace",
        MelLogLevel.Debug       => "Debug",
        MelLogLevel.Information => "Information",
        MelLogLevel.Warning     => "Warning",
        MelLogLevel.Error       => "Error",
        MelLogLevel.Critical    => "Critical",
        _                       => level.ToString(),
    };
}

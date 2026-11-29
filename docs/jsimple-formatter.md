# JSimpleFormatter — JSON console formatter for Microsoft.Extensions.Logging

`JSimpleFormatter` is a Microsoft.Extensions.Logging
[`ConsoleFormatter`](https://learn.microsoft.com/dotnet/core/extensions/console-log-formatter)
that writes each log entry to the console as a JSON object using the built-in `System.Text.Json`
writer. It plugs into the **standard** console logging pipeline, so it works for any host that
configures an `ILoggerFactory` — including the `CommonLogging.Mel` facades (`Common.Logging.LogManager` / `Logging.LogManager`), which
simply use whatever factory the host builds.

Targets **netstandard2.0**, so it runs on .NET Framework 4.6.1+, .NET Core 2.0+ and modern .NET.
Dependencies: `Microsoft.Extensions.Logging.Console` and `System.Text.Json`.

## Installation

```
dotnet add package JSimpleFormatter
```

`AddJSimpleConsole` is declared in the `Microsoft.Extensions.Logging` namespace, so no extra
`using` is needed to register it. The `JSimpleFormatter` and `JSimpleFormatterOptions` types live
in `JSimple.Logging`.

## Registration

```csharp
using Microsoft.Extensions.Logging;

using var factory = LoggerFactory.Create(b => b.AddJSimpleConsole(o =>
{
    o.IncludeScopes        = true;   // emit scope key/value pairs
    o.IncludeSystemScopes  = false;  // …but drop framework-pushed ones
    o.UseUtcTimestamp      = true;
}));
```

Or, in a generic-host / ASP.NET Core app, from configuration alone:

```csharp
builder.Logging.AddJSimpleConsole();   // formatter name "jsimple"
```

```jsonc
// appsettings.json
{
  "Logging": {
    "Console": {
      "FormatterName": "jsimple",
      "FormatterOptions": {
        "IncludeScopes": true,
        "IncludeSystemScopes": false,
        "TimestampFormat": "yyyy-MM-ddTHH:mm:ss.fffzzz",
        "UseUtcTimestamp": true,
        "ShowEventId": "NonDefault",
        "ShowThreadId": false,
        "IncludeNullValues": false,
        "WriteIndented": false,
        "SystemScopeKeys": [ "CorrelationId" ]
      }
    }
  }
}
```

`AddJSimpleConsole` registers the formatter and points the console logger at it. Because
`JSimpleFormatterOptions` derives from `ConsoleFormatterOptions`, every option — including the custom
ones — binds from the `Logging:Console:FormatterOptions` section automatically.

## Output

One compact JSON object per line (newline-delimited JSON):

```json
{"Timestamp":"2026-06-26T17:36:55.090Z","LogLevel":"Information","Category":"My.Service","ThreadId":7,"Message":"Processing 7","OrderId":7,"RequestId":"0HN1","TxnId":42,"Customer":"ACME","Scopes":["manual-scope"]}
```

Core fields come first, in this order: `Timestamp`, `LogLevel`, `Category`, `EventId` / `EventName`,
`ThreadId`, `Message`; `Exception`, when present, comes last. Set `WriteIndented = true` for
pretty-printed, multi-line JSON (`IndentationWidth` spaces per level, default 2).

Some core fields are optional:

| Field | Written when |
|---|---|
| `Timestamp` | `TimestampFormat` is set (as with the built-in formatters). Use `"o"` for round-trippable ISO 8601. |
| `EventId` / `EventName` | `ShowEventId` allows it (see below). `EventName` only for a named event. |
| `ThreadId` | `ShowThreadId` is `true` (the default). The managed id of the thread that logged the entry. |

`ShowEventId` takes a `ShowEvent` value (by name or number in configuration):

| Value | Effect |
|---|---|
| `NonDefault` (default, `0`) | Written only for a non-zero or named event id. Entries logged without one (`LogInformation(...)`, Common.Logging `ILog` calls) carry id `0` and get no `EventId` field. |
| `Never` (`1`) | Never written. |
| `Always` (`2`) | Always written, including `"EventId":0`. |

## Message arguments

By default the message template's own named arguments are written as top-level properties alongside
the rendered `Message`, so structured sinks get them as first-class fields:

```csharp
logger.LogInformation("Processing {OrderId}", 7);
// → … "Message":"Processing 7","OrderId":7
```

Set `IncludeMessageArguments = false` to keep only the rendered `Message` text. Message arguments are
written before scope values, so on a name clash the message's own value wins; an argument whose name
collides with a reserved core field is skipped. Set `IncludeNullValues = false` to leave out
arguments (and scope values) that are `null` instead of writing `"Name":null`.

Values keep their JSON type where there is one (numbers, `true`/`false`). Dates and times are
written in ISO 8601 regardless of the host's culture:

| Type | Example |
|---|---|
| `DateTime`, `DateTimeOffset` | `"2026-11-29T17:50:22.123+01:00"` |
| `DateOnly` | `"2026-11-29"` |
| `TimeOnly` | `"17:50:22.123"` (fraction left out when zero: `"17:50:22"`) |

Other `IFormattable` values use the invariant culture. The rendered `Message` text is produced by
Microsoft.Extensions.Logging itself, so these formats apply to the properties only.

## Scopes

When `IncludeScopes` is enabled, each scope's **key/value pairs are written as top-level
properties — on par with the message** — rather than nested under a separate object. A scope opened
with a message template contributes its named values:

```csharp
using (logger.BeginScope("Txn {TxnId} for {Customer}", 42, "ACME"))
    logger.LogInformation("Processing {OrderId}", 7);
// → … "Message":"Processing 7","OrderId":7,"TxnId":42,"Customer":"ACME"
```

Besides message-template scopes, these scope objects are flattened to properties too:

```csharp
logger.BeginScope(new Dictionary<string, object> { ["TenantId"] = 7 });
logger.BeginScope(new Dictionary<string, string> { ["Region"] = "eu" });
logger.BeginScope(new Dictionary<string, int> { ["Shard"] = 3 });     // any IDictionary
logger.BeginScope(new KeyValuePair<string, int>("Attempt", 2));     // a single pair
```

Plain (non key/value) scopes — e.g. `BeginScope("manual-scope")` — are collected into a `Scopes`
string array so nothing is lost. A scope key that collides with a reserved core field, or a
duplicate scope key, is skipped so the JSON never contains duplicate property names.

## Filtering framework scopes

In hosted applications the runtime opens its own scopes alongside yours (request id, request path,
connection id, MVC action, trace ids added by `LoggerFactoryOptions.ActivityTrackingOptions`, …). Toggle their inclusion without touching your own scopes:

| Option | Default | Effect |
|---|---|---|
| `IncludeScopes` | `false` | Master switch — when off, **no** scopes are written. |
| `IncludeSystemScopes` | `true` | When `false`, scope keys listed in `SystemScopeKeys` are suppressed while your own keys remain. |
| `SystemScopeKeys` | well-known ASP.NET Core keys | The set of keys treated as "system". Case-insensitive. Configuration values bind **additively** (they extend, not replace, the defaults). |

The default `SystemScopeKeys` covers `RequestId`, `RequestPath`, `ConnectionId`, `ActionId`,
`ActionName`, `EndpointName`, `SpanId`, `TraceId`, `ParentId`, `TraceState`, `TraceFlags`, and
`SourceContext`.

`ActivityTrackingOptions` decides upstream which Activity fields the `LoggerFactory` adds as a scope
(the host turns on `SpanId`, `TraceId` and `ParentId`). It does not affect core fields such as
`EventId`; those are controlled by the options above.

## Options reference

| Option | Type | Default | Description |
|---|---|---|---|
| `IncludeMessageArguments` | `bool` | `true` | Emit the message template's named arguments (e.g. `{OrderId}`) as top-level properties. |
| `IncludeNullValues` | `bool` | `true` | When `false`, leave out arguments and scope values that are `null`. |
| `ShowEventId` | `ShowEvent` | `NonDefault` | When to write `EventId` / `EventName`: `NonDefault`, `Never`, `Always`. |
| `ShowThreadId` | `bool` | `true` | Write the logging thread's managed id as `ThreadId`. |
| `IncludeScopes` | `bool` | `false` | Emit scope data (inherited from `ConsoleFormatterOptions`). |
| `IncludeSystemScopes` | `bool` | `true` | Include framework-defined scope keys (see above). |
| `SystemScopeKeys` | `ISet<string>` | ASP.NET Core and trace keys | Keys treated as system-defined. |
| `WriteIndented` | `bool` | `false` | Pretty-print instead of one line per entry. |
| `IndentationWidth` | `int` | `2` | Spaces per indentation level when `WriteIndented` is on (0 to 127). |
| `TimestampFormat` | `string?` | `null` (no `Timestamp`) | `DateTimeOffset` format for the `Timestamp` field, which is written only when this is set (inherited). |
| `UseUtcTimestamp` | `bool` | `false` | Use UTC rather than local time (inherited). |

> Non-ASCII text (e.g. Polish diacritics) and characters such as `<` `>` `&` are written
> unescaped (`JavaScriptEncoder.UnsafeRelaxedJsonEscaping`) so console output stays readable.


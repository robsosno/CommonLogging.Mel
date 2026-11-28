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
{"Timestamp":"2026-06-26T17:36:55.090Z","LogLevel":"Information","Category":"My.Service","EventId":0,"Message":"Processing 7","OrderId":7,"RequestId":"0HN1","TxnId":42,"Customer":"ACME","Scopes":["manual-scope"]}
```

Core fields (`Timestamp`, `LogLevel`, `Category`, `EventId`, `Message`, and `Exception` when present)
are always written first. Set `WriteIndented = true` for pretty-printed, multi-line JSON.

## Message arguments

By default the message template's own named arguments are written as top-level properties alongside
the rendered `Message`, so structured sinks get them as first-class fields:

```csharp
logger.LogInformation("Processing {OrderId}", 7);
// → … "Message":"Processing 7","OrderId":7
```

Set `IncludeMessageArguments = false` to keep only the rendered `Message` text. Message arguments are
written before scope values, so on a name clash the message's own value wins; an argument whose name
collides with a reserved core field is skipped.

## Scopes

When `IncludeScopes` is enabled, each scope's **key/value pairs are written as top-level
properties — on par with the message** — rather than nested under a separate object. A scope opened
with a message template contributes its named values:

```csharp
using (logger.BeginScope("Txn {TxnId} for {Customer}", 42, "ACME"))
    logger.LogInformation("Processing {OrderId}", 7);
// → … "Message":"Processing 7","OrderId":7,"TxnId":42,"Customer":"ACME"
```

Plain (non key/value) scopes — e.g. `BeginScope("manual-scope")` — are collected into a `Scopes`
string array so nothing is lost. A scope key that collides with a reserved core field, or a
duplicate scope key, is skipped so the JSON never contains duplicate property names.

## Filtering framework scopes

In hosted applications the runtime opens its own scopes alongside yours (request id, request path,
connection id, MVC action, …). Toggle their inclusion without touching your own scopes:

| Option | Default | Effect |
|---|---|---|
| `IncludeScopes` | `false` | Master switch — when off, **no** scopes are written. |
| `IncludeSystemScopes` | `true` | When `false`, scope keys listed in `SystemScopeKeys` are suppressed while your own keys remain. |
| `SystemScopeKeys` | well-known ASP.NET Core keys | The set of keys treated as "system". Case-insensitive. Configuration values bind **additively** (they extend, not replace, the defaults). |

The default `SystemScopeKeys` covers `RequestId`, `RequestPath`, `ConnectionId`, `ActionId`,
`ActionName`, `EndpointName`, `SpanId`, `TraceId`, and `ParentId`.

## Options reference

| Option | Type | Default | Description |
|---|---|---|---|
| `IncludeMessageArguments` | `bool` | `true` | Emit the message template's named arguments (e.g. `{OrderId}`) as top-level properties. |
| `IncludeScopes` | `bool` | `false` | Emit scope data (inherited from `ConsoleFormatterOptions`). |
| `IncludeSystemScopes` | `bool` | `true` | Include framework-defined scope keys (see above). |
| `SystemScopeKeys` | `ISet<string>` | ASP.NET Core keys | Keys treated as system-defined. |
| `WriteIndented` | `bool` | `false` | Pretty-print instead of one line per entry. |
| `TimestampFormat` | `string?` | `"o"` (ISO 8601) | `DateTimeOffset` format for the `Timestamp` field (inherited). |
| `UseUtcTimestamp` | `bool` | `false` | Use UTC rather than local time (inherited). |

> Non-ASCII text (e.g. Polish diacritics) and characters such as `<` `>` `&` are written
> unescaped (`JavaScriptEncoder.UnsafeRelaxedJsonEscaping`) so console output stays readable.


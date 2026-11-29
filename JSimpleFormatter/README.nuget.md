# JSimpleFormatter

JSON console formatter for **Microsoft.Extensions.Logging**. It writes each log entry as one JSON
object per line (NDJSON). Message arguments and scope key/value pairs become top-level properties,
and scopes pushed by the framework can be filtered out.

Targets netstandard2.0: .NET Framework 4.6.1+, .NET Core 2.0+ and modern .NET.

## Getting started

```
dotnet add package JSimpleFormatter
```

```csharp
using Microsoft.Extensions.Logging;

using var factory = LoggerFactory.Create(b => b.AddJSimpleConsole(o =>
{
    o.IncludeScopes       = true;
    o.IncludeSystemScopes = false;   // drop RequestId, TraceId, … added by ASP.NET Core
}));
```

In a generic host or ASP.NET Core app you can call `builder.Logging.AddJSimpleConsole()` and set
options in configuration instead:

```json
{
  "Logging": {
    "Console": {
      "FormatterName": "jsimple",
      "FormatterOptions": { "IncludeScopes": true, "TimestampFormat": "o", "UseUtcTimestamp": true }
    }
  }
}
```

## Output

```csharp
using (logger.BeginScope("Txn {TxnId} for {Customer}", 42, "ACME"))
    logger.LogInformation("Processing {OrderId}", 7);
```

```json
{"Timestamp":"2026-06-26T17:36:55.090Z","LogLevel":"Information","Category":"My.Service","ThreadId":7,"Message":"Processing 7","OrderId":7,"TxnId":42,"Customer":"ACME"}
```

## Options

| Option | Default | Description |
|---|---|---|
| `IncludeMessageArguments` | `true` | Write the message template's named arguments as properties. |
| `IncludeNullValues` | `true` | When `false`, skip properties whose value is `null`. |
| `ShowEventId` | `NonDefault` | When to write `EventId`: `NonDefault` (only non-zero or named), `Never`, `Always`. |
| `ShowThreadId` | `true` | Write the logging thread's id as `ThreadId`. |
| `IncludeScopes` | `false` | Write scope data. |
| `IncludeSystemScopes` | `true` | When `false`, skip the keys listed in `SystemScopeKeys`. |
| `SystemScopeKeys` | ASP.NET Core and trace keys | Scope keys treated as framework-defined. |
| `WriteIndented` | `false` | Pretty-print the JSON. |
| `IndentationWidth` | `2` | Spaces per indentation level when pretty-printing. |
| `TimestampFormat` | `null` | Format of the `Timestamp` field; no timestamp is written when unset (`"o"` = ISO 8601). |
| `UseUtcTimestamp` | `false` | Write timestamps in UTC. |

`DateOnly` and `TimeOnly` values are written as ISO 8601 `"2026-11-29"` and `"17:50:22.123"`.

## Learn more

[Full documentation](https://github.com/robsosno/CommonLogging.Mel/blob/main/docs/jsimple-formatter.md):
how name clashes are handled, plain-text scopes, and the default list of system scope keys.

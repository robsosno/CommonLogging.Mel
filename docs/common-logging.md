# Common.Logging — MEL-Backed Drop-in Replacement

[← Back to index](README.md)

---

## Introduction

`Common.Logging` is a standalone **netstandard2.0** library that replicates the public API of
[Common.Logging](https://netcommon.sourceforge.net/docs/2.1.0/reference/html/) but
delegates all logging internally to **Microsoft.Extensions.Logging (MEL)**. Targeting
netstandard2.0 means it is consumable from legacy **.NET Framework** apps (4.6.1+, ideally
4.7.2+) as well as .NET Core 2.0+ and modern .NET — which is the point: legacy applications
are the migration audience.

The goal is binary-compatible migration: existing application code that imports
`Common.Logging` and calls `LogManager`, `ILog`, and `FormatMessageCallback` requires
**no changes at all**. Only the one-time initialisation at application startup changes.

Migration then proceeds in two phases:

1. **Swap the DLL.** Legacy code keeps using `Common.Logging.ILog`; only logging
   initialisation changes (see below).
2. **Adopt MEL, class by class.** Replace `Common.Logging.ILog` with MEL's `ILogger`,
   obtained from [`Logging.LogManager`](#phase-2-migrating-to-mel-ilogger). Both facades
   share the same factory, so the two phases coexist with no second initialisation.

### Why not use Common.Logging directly?

Common.Logging has its own adapter discovery mechanism and a separate configuration
API. Modern .NET applications already configure a single `ILoggerFactory` (Serilog,
Application Insights, OpenTelemetry, etc.) and pass it through MEL. This library bridges
the two worlds without touching every class in the existing codebase.

### Structured logging

`XxxFormat(string format, params object[] args)` and `Xxx(FormatMessageCallback)` overloads
accept both formats, and the library picks one per call:

**Composite format (`{0}`, `{1:N2}`, `{0,5}`), the Common.Logging convention.** The message is
rendered with `string.Format` in the **caller's current culture**, exactly as Common.Logging did:
argument indices are honoured (`"{1} {0}"`), a placeholder may repeat (`"{0}-{0}"`), and
`{0:N2}` prints `3,50` under `pl-PL`. The arguments (as properties `0`, `1`, …) and the original
format (`{OriginalFormat}`) still reach MEL as key/value state, so structured sinks keep them.

```csharp
log.InfoFormat("Order {1} for {0}", user, orderId);   // → "Order 42 for alice"
```

**Named MEL template (`{OrderId}`).** If at least one placeholder has a non-numeric name, the
template and arguments are passed **directly to MEL**, with no pre-formatting. Structured log
sinks (Serilog, Seq, Application Insights) receive the named properties exactly as they would
from native MEL calls. MEL renders values in the invariant culture.

```csharp
log.InfoFormat("Processing {OrderId} for user {UserId}", orderId, userId);
// → MEL receives template "Processing {OrderId} for user {UserId}" + args [orderId, userId]
// → Serilog stores OrderId and UserId as first-class structured properties
```

The `XxxFormat(IFormatProvider, …)` and `Xxx(IFormatProvider, FormatMessageCallback, …)`
overloads always use `string.Format` with the given provider, because MEL has no
`IFormatProvider` API.

As in Common.Logging, a callback that passes no arguments (`log.Debug(m => m("100% {done}"))`)
logs its text verbatim. A malformed format string does not throw from the log call: the raw
format is logged, followed by the arguments in brackets.

---

## Installation

Add a project reference (or NuGet package reference) to `Common.Logging`:

```xml
<!-- .csproj -->
<ProjectReference Include="..\Common.Logging\Common.Logging.csproj" />
```

Core dependency: `Microsoft.Extensions.Logging.Abstractions`. The optional
[`JSimpleFormatter`](#json-console-formatter-jsimpleformatter) JSON console formatter additionally
pulls in `Microsoft.Extensions.Logging.Console` and `System.Text.Json` — both of which still ship a
`netstandard2.0` target, so the library remains consumable from .NET Framework 4.6.1+.

---

## Initialisation

### Application startup

Call `LogManager.SetLoggersFactory` once, after the DI container is built:

```csharp
// Program.cs
var host = Host.CreateDefaultBuilder(args)
    .ConfigureServices(services =>
    {
        // ... your registrations
    })
    .Build();

LogManager.SetLoggersFactory(host.Services.GetRequiredService<ILoggerFactory>());

await host.RunAsync();

LogManager.CleanLoggerFactory(); // optional: reset to no-op on shutdown
```

#### Set-once initialisation (DI-friendly)

If logging is wired from a component whose registration may run more than once — or you
simply don't want to overwrite an explicit factory the host already set — use
`TryInitialize`. It assigns only while logging is still uninitialised and is idempotent:

```csharp
// Safe to call from several places; the first non-null factory wins.
LogManager.TryInitialize(host.Services.GetRequiredService<ILoggerFactory>());
```

An explicit `SetLoggersFactory` assignment always takes precedence over a later
`TryInitialize`.

#### Early startup logging

If you need log output before the DI container is built, supply an early factory and replace
it once the host is up:

```csharp
using var earlyFactory = LoggerFactory.Create(b => b.AddConsole());
LogManager.SetLoggersFactory(earlyFactory);

// ... build host ...

LogManager.SetLoggersFactory(host.Services.GetRequiredService<ILoggerFactory>());
```

> **Order-independent.** Because loggers resolve lazily (see the API reference), even an
> `ILog` captured *before* either call above picks up the factory the moment it is set — no
> need to ensure logging is configured before the first `GetLogger`.

### Migrating from Common.Logging

Replace the old adapter assignment with the new call:

```csharp
// Before (Common.Logging):
LogManager.Adapter = new MicrosoftFactoryAdapter(loggerFactory);

// After:
LogManager.SetLoggersFactory(loggerFactory);
```

All other code — `LogManager.GetLogger`, `ILog.InfoFormat`, etc. — stays unchanged.

---

## Phase 2: migrating to MEL `ILogger`

Once an app is running on this library, individual classes can drop the `Common.Logging.ILog`
abstraction and use MEL's `ILogger` directly. For code that can't receive an `ILogger` via DI
(static classes, classes constructed outside the container), obtain one from the static
**`Logging.LogManager`** — a sibling facade that lives in the same DLL but in the `Logging`
namespace and returns `Microsoft.Extensions.Logging.ILogger`:

```csharp
using Microsoft.Extensions.Logging;

internal static class OrderProcessor
{
    // Was: private static readonly Common.Logging.ILog Log = Common.Logging.LogManager.GetLogger(typeof(OrderProcessor));
    private static readonly ILogger Log = Logging.LogManager.GetLogger(typeof(OrderProcessor));

    public static void Run(int orderId) =>
        Log.LogInformation("Processing {OrderId}", orderId);   // native MEL API
}
```

`Logging.LogManager` exposes `Factory`, `TryInitialize(ILoggerFactory?)`, `GetLogger(Type)`,
`GetLogger<T>()`, and `Reset()`. Returned loggers resolve lazily, exactly like `ILog` — a
logger captured in a `static readonly` field before startup begins emitting the moment the
factory is set.

### Shared initialisation

Both facades read the **same** `ILoggerFactory`, so **one** initialisation call configures
both — migrate classes in any order without a second wiring step. All of these are equivalent
and interchangeable:

```csharp
Common.Logging.LogManager.SetLoggersFactory(factory);  // from the ILog side
Logging.LogManager.Factory = factory;                  // from the ILogger side
Common.Logging.LogManager.TryInitialize(factory);      // set-once, either side
Logging.LogManager.TryInitialize(factory);
```

Both facades always resolve through this one shared `ILoggerFactory` — there is no separate
per-facade configuration to keep in sync.

---

## JSON console formatter (`JSimpleFormatter`)

`JSimpleFormatter` is a Microsoft.Extensions.Logging
[`ConsoleFormatter`](https://learn.microsoft.com/dotnet/core/extensions/console-log-formatter)
that writes each log entry to the console as a JSON object using the built-in `System.Text.Json`
writer. It plugs into the **standard** console logging pipeline, so it works for any host that
configures an `ILoggerFactory` — including the `Common.Logging`/`Logging.LogManager` facades, which
simply use whatever factory the host builds.

### Registration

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

### Output

One compact JSON object per line (newline-delimited JSON):

```json
{"Timestamp":"2026-06-26T17:36:55.090Z","LogLevel":"Information","Category":"My.Service","EventId":0,"Message":"Processing 7","OrderId":7,"RequestId":"0HN1","TxnId":42,"Customer":"ACME","Scopes":["manual-scope"]}
```

Core fields (`Timestamp`, `LogLevel`, `Category`, `EventId`, `Message`, and `Exception` when present)
are always written first. Set `WriteIndented = true` for pretty-printed, multi-line JSON.

### Message arguments

By default the message template's own named arguments are written as top-level properties alongside
the rendered `Message`, so structured sinks get them as first-class fields:

```csharp
logger.LogInformation("Processing {OrderId}", 7);
// → … "Message":"Processing 7","OrderId":7
```

Set `IncludeMessageArguments = false` to keep only the rendered `Message` text. Message arguments are
written before scope values, so on a name clash the message's own value wins; an argument whose name
collides with a reserved core field is skipped.

### Scopes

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

### Filtering framework scopes

In hosted applications the runtime opens its own scopes alongside yours (request id, request path,
connection id, MVC action, …). Toggle their inclusion without touching your own scopes:

| Option | Default | Effect |
|---|---|---|
| `IncludeScopes` | `false` | Master switch — when off, **no** scopes are written. |
| `IncludeSystemScopes` | `true` | When `false`, scope keys listed in `SystemScopeKeys` are suppressed while your own keys remain. |
| `SystemScopeKeys` | well-known ASP.NET Core keys | The set of keys treated as "system". Case-insensitive. Configuration values bind **additively** (they extend, not replace, the defaults). |

The default `SystemScopeKeys` covers `RequestId`, `RequestPath`, `ConnectionId`, `ActionId`,
`ActionName`, `EndpointName`, `SpanId`, `TraceId`, and `ParentId`.

### Options reference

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

---

## API Reference

### `LogManager`

Central access point for `ILog` instances.

| Member | Description |
|---|---|
| `SetLoggersFactory(ILoggerFactory?)` | Replaces the active factory (eager). `null` resets to no-op. |
| `TryInitialize(ILoggerFactory?)` | Set-once / idempotent: installs the factory only while logging is still uninitialised; returns whether it assigned. Won't clobber a prior explicit `SetLoggersFactory`. Safe to call from DI registrations that may run more than once. |
| `CleanLoggerFactory()` | Resets to no-op. Equivalent to `SetLoggersFactory(null)`. |
| `GetLogger<T>()` | Returns a lazily-resolving `ILog` whose category is `typeof(T).FullName`, as in Common.Logging: nested types use `+` (`My.Outer+Inner`) and generic types include their arguments. `Logging.LogManager.GetLogger<T>()` uses the same category. |
| `GetLogger(Type)` | Returns an `ILog` for the given type (category `type.FullName`, as above). |
| `GetLogger(string)` | Returns an `ILog` with the given category name. |
| `GetCurrentClassLogger()` | Returns an `ILog` for the immediate calling class. Uses a one-frame stack walk; prefer `GetLogger<T>()` in hot paths. |

> **Loggers are resolved lazily.** `GetLogger` hands back an `ILog` that caches its inner
> logger but re-resolves whenever the factory changes. A logger captured in a
> `static readonly` field *before* the host configures logging therefore starts emitting as
> soon as the factory is set — **initialisation order no longer matters**.

### `ILog`

Obtained from `LogManager`. All methods are thread-safe.

#### Level guard properties

| Property | Corresponding MEL level |
|---|---|
| `IsTraceEnabled` | `LogLevel.Trace` |
| `IsDebugEnabled` | `LogLevel.Debug` |
| `IsInfoEnabled` | `LogLevel.Information` |
| `IsWarnEnabled` | `LogLevel.Warning` |
| `IsErrorEnabled` | `LogLevel.Error` |
| `IsFatalEnabled` | `LogLevel.Critical` |

#### Log method families

Each of the six levels (`Trace`, `Debug`, `Info`, `Warn`, `Error`, `Fatal`) exposes
ten overloads in two families:

**Plain message (`Xxx`)**

```csharp
void Xxx(object message);
void Xxx(object message, Exception exception);
void Xxx(FormatMessageCallback formatMessageCallback);
void Xxx(FormatMessageCallback formatMessageCallback, Exception exception);
void Xxx(IFormatProvider formatProvider, FormatMessageCallback formatMessageCallback);
void Xxx(IFormatProvider formatProvider, FormatMessageCallback formatMessageCallback, Exception exception);
```

**Formatted message (`XxxFormat`)**

```csharp
void XxxFormat(string format, params object[] args);
void XxxFormat(string format, Exception exception, params object[] args);
void XxxFormat(IFormatProvider formatProvider, string format, params object[] args);
void XxxFormat(IFormatProvider formatProvider, string format, Exception exception, params object[] args);
```

### `FormatMessageCallback` (`Action<FormatMessageHandler>`)

```csharp
// FormatMessageCallback is not a public type: as in the original Common.Logging it is an alias
// for Action<FormatMessageHandler>, so the overloads above actually take Action<FormatMessageHandler>.
using FormatMessageCallback = System.Action<Common.Logging.FormatMessageHandler>;
public delegate string FormatMessageHandler(string format, params object[] args);
```

Code written against Common.Logging therefore compiles unchanged, including callbacks
stored in an `Action<FormatMessageHandler>` variable, custom `ILog` implementations and
mocks (`It.IsAny<Action<FormatMessageHandler>>()`). To use the short name in your own code,
add the same `using` alias.

The callback pattern defers string construction until it is known that the level is
enabled. The `FormatMessageHandler` argument is provided by the library; the caller
simply invokes it:

```csharp
log.Debug(m => m("Loaded {Count} records from {Table}", count, tableName));
```

If `Debug` is disabled, the lambda is never invoked.

---

## Usage Examples

### Field-per-class pattern

```csharp
using Common.Logging;

public class OrderService
{
    private readonly ILog _log = LogManager.GetLogger<OrderService>();

    public void PlaceOrder(Order order)
    {
        _log.InfoFormat("Placing order {OrderId} for customer {CustomerId}",
            order.Id, order.CustomerId);
        // ...
    }
}
```

### Static logger (mirror of NHibernate/DataAccess pattern)

```csharp
using Common.Logging;

public class OrderService
{
    private static readonly ILog Log = LogManager.GetLogger<OrderService>();

    public void PlaceOrder(Order order)
    {
        if (Log.IsDebugEnabled)
            Log.Debug(m => m("Order details: {Order}", order));
        // ...
    }
}
```

### `GetCurrentClassLogger` pattern

```csharp
public class PaymentProcessor
{
    // Category is resolved automatically to "PaymentProcessor"
    private static readonly ILog Log = LogManager.GetCurrentClassLogger();
}
```

### Exception logging

```csharp
try
{
    await _repository.SaveAsync(order);
}
catch (Exception ex)
{
    _log.ErrorFormat("Failed to save order {OrderId}", ex, order.Id);
    throw;
}
```

### Level guard with `FormatMessageCallback`

```csharp
_log.Debug(m => m("Query plan: {Plan}", expensiveCall.GetPlan()));
```

The lambda — including `expensiveCall.GetPlan()` — is only executed when `Debug` is enabled.

---

## Level Mapping

| Common.Logging | MEL `LogLevel` |
|---|---|
| `Trace` | `Trace` |
| `Debug` | `Debug` |
| `Info` | `Information` |
| `Warn` | `Warning` |
| `Error` | `Error` |
| `Fatal` | `Critical` |

`Common.Logging.LogLevel` keeps the numeric values of Common.Logging 3.x (`[Flags]`):
`All = 0`, `Trace = 1`, `Debug = 2`, `Info = 4`, `Warn = 8`, `Error = 16`, `Fatal = 32`, `Off = 64`.

---

## Thread Safety

`LogManager` publishes the active factory with volatile semantics; replacing it via
`SetLoggersFactory` is immediately visible to all threads without locking. `TryInitialize`
is atomic (compare-and-swap against the uninitialised sentinel): among concurrent callers
exactly one wins, and it can never overwrite a factory installed by a concurrent
`SetLoggersFactory`. Lazily-resolving loggers publish their cached inner logger and its
factory version as one immutable unit, so a reader never pairs a fresh version with a
logger resolved from a previous factory. Individual `ILog` instances are lightweight
wrappers over MEL's `ILogger`, which is itself thread-safe.

---

## Limitations

| Scenario | Behaviour |
|---|---|
| `IFormatProvider` overloads (`XxxFormat(IFormatProvider, …)`, `Xxx(IFormatProvider, FormatMessageCallback, …)`) | Always rendered with `string.Format` and the provider; named MEL templates (`{OrderId}`) are not supported with a provider. These overloads are rarely used in practice. |
| Logging after the host disposed its `ILoggerFactory` | Loggers that have not resolved yet fall back to a no-op logger instead of throwing `ObjectDisposedException`. |
| `GetCurrentClassLogger()` in AOT / trimmed builds | Uses `StackFrame` which may not be available. Prefer `GetLogger<T>()`. |
| Log scopes via the `ILog` facade | The `Common.Logging.ILog` API has no `BeginScope` — open scopes with MEL's `ILogger.BeginScope` directly (e.g. via `Logging.LogManager`). Scopes are then rendered by the configured formatter, including [`JSimpleFormatter`](#json-console-formatter-jsimpleformatter). |

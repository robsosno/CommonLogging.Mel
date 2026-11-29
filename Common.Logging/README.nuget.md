# CommonLogging.Mel

Source-compatible replacement for [Common.Logging](https://netcommon.sourceforge.net/) that
delegates all logging to **Microsoft.Extensions.Logging (MEL)**. Code that uses `LogManager`,
`ILog` and `FormatMessageCallback` compiles unchanged — only the startup wiring changes.

It is not a binary drop-in: the assembly is `CommonLogging.Mel` (unsigned), not the strong-named
`Common.Logging`, so swap the package reference and rebuild rather than copying the DLL over
an existing build.

Targets netstandard2.0: .NET Framework 4.6.1+, .NET Core 2.0+ and modern .NET.
Its only dependency is `Microsoft.Extensions.Logging.Abstractions`.

## Getting started

```
dotnet add package CommonLogging.Mel
```

Replace the old adapter with your host's `ILoggerFactory`:

```csharp
// Before (Common.Logging):
LogManager.Adapter = new MicrosoftFactoryAdapter(loggerFactory);

// After:
LogManager.SetLoggersFactory(host.Services.GetRequiredService<ILoggerFactory>());
```

Application code stays as it is:

```csharp
using Common.Logging;

private static readonly ILog Log = LogManager.GetLogger<OrderService>();

Log.InfoFormat("Order {1} for {0}", user, orderId);  // composite format, caller's culture
Log.InfoFormat("Processing {OrderId}", orderId);     // named template → structured MEL properties
Log.Debug(m => m("Loaded {0} rows", count));         // lambda runs only if Debug is enabled
Log.ErrorFormat("Failed to save {0}", ex, orderId);
```

## Highlights

- **Order-independent startup.** Loggers resolve lazily, so an `ILog` stored in a
  `static readonly` field before logging is configured starts emitting as soon as the factory is set.
- **Set-once initialisation.** `LogManager.TryInitialize(factory)` installs a factory only if none
  has been set yet, so it is safe in DI registrations that may run more than once.
- **Both format styles.** Composite formats (`{0}`, `{1:N2}`) are rendered like Common.Logging did.
  Named templates (`{OrderId}`) are passed to MEL as-is, so Serilog, Seq or Application Insights
  receive first-class properties.
- **Gradual move to `ILogger`.** `Logging.LogManager.GetLogger<T>()` returns a MEL `ILogger` from the
  same factory, so classes can migrate one at a time without a second initialisation.
- **Level mapping:** `Info` → `Information`, `Warn` → `Warning`, `Fatal` → `Critical`; the other
  levels map one-to-one.

## Learn more

- [Full documentation](https://github.com/robsosno/CommonLogging.Mel/blob/main/docs/common-logging.md):
  API reference, migration guide, thread safety and limitations.
- [JSimpleFormatter](https://www.nuget.org/packages/JSimpleFormatter): an optional JSON console
  formatter for MEL that works well with this package.

using Common.Logging;
using DemoAppSettings;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

// CreateApplicationBuilder reads appsettings.json (and appsettings.{Environment}.json) and binds
// the "Logging" section to builder.Logging, so no logging settings are set in code here:
//   Logging:LogLevel                  → level filters (replaces AddFilter(...) in ../demo)
//   Logging:Console:FormatterOptions  → JSimpleFormatterOptions (TimestampFormat,
//                                       ShowEventId, ShowThreadId, IncludeScopes, ...)
// The file is watched for changes and JSimpleFormatter picks up edits to FormatterOptions
// while the app is running.
//
// ContentRootPath = the .exe folder (where appsettings.json is copied), so the file is found no
// matter which directory the app is started from — by default the host looks in the current
// directory, which for `dotnet run --project demo-appsettings` is the repository root.
var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings
{
    Args            = args,
    ContentRootPath = AppContext.BaseDirectory,
});

// Only the formatter itself is chosen in code; AddJSimpleConsole() sets FormatterName = "jsimple",
// and its options bind from Logging:Console:FormatterOptions.
builder.Logging.ClearProviders();
builder.Logging.AddJSimpleConsole();

builder.Services.AddHostedService<HelloWorldService>();

using var host = builder.Build();

// One call wires the host's ILoggerFactory into both Common.Logging facades.
Common.Logging.LogManager.SetLoggersFactory(host.Services.GetRequiredService<ILoggerFactory>());

await host.RunAsync();

namespace DemoAppSettings
{
    /// <summary>Logs "Hello world" and the current year once through each API, then stops the host.</summary>
    internal sealed class HelloWorldService(
        IHostApplicationLifetime lifetime) : IHostedService
    {
        // Legacy Common.Logging API — resolved lazily from the shared ILoggerFactory.
        private static readonly ILog Log = Common.Logging.LogManager.GetLogger<HelloWorldService>();
        // MEL ILogger<T> without DI — from the ambient Logging.LogManager facade (same shared factory).
        private static readonly ILogger logger = Logging.LogManager.GetLogger<HelloWorldService>();

        public Task StartAsync(CancellationToken cancellationToken)
        {
            var year = DateTime.Now.Year;

            // 1) Common.Logging ILog — positional format string, as in legacy code.
            Log.InfoFormat("Hello world from ILog! Current year: {0}", year);

            // 2) MEL ILogger<T> — structured template; {Year} becomes a JSON property.
            //    The scope's {Source} shows up as a property too, because appsettings.json sets
            //    "IncludeScopes": true.
            using (logger.BeginScope("Configured from {Source}", "appsettings.json"))
                logger.LogInformation("Hello world from ILogger! Current year: {Year}", year);

            lifetime.StopApplication();
            return Task.CompletedTask;
        }

        public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }
}

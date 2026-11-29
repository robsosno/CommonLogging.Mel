using Common.Logging;
using Demo;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

var builder = Host.CreateApplicationBuilder(args);

// Console output formatted as JSON by JSimpleFormatter (one object per line).
builder.Logging.ClearProviders();
// Timestamp is written only because TimestampFormat is set. EventId is left out: the default
// ShowEventId = ShowEvent.NonDefault skips it for entries logged without an event id.
// (demo-appsettings shows the same setup read from appsettings.json instead of code.)
builder.Logging.AddJSimpleConsole(options =>
{
    options.TimestampFormat = "yyyy-MM-ddTHH:mm:ss.fffzzz";
});

// Hide the host's own "Application started / Hosting environment" messages so only the demo shows.
builder.Logging.AddFilter("Microsoft.Hosting.Lifetime", Microsoft.Extensions.Logging.LogLevel.Warning);

builder.Services.AddHostedService<HelloWorldService>();

using var host = builder.Build();

// One call wires the host's ILoggerFactory into both Common.Logging facades.
Common.Logging.LogManager.SetLoggersFactory(host.Services.GetRequiredService<ILoggerFactory>());

await host.RunAsync();

namespace Demo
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
            logger.LogInformation("Hello world from ILogger! Current year: {Year}", year);

            lifetime.StopApplication();
            return Task.CompletedTask;
        }

        public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }
}
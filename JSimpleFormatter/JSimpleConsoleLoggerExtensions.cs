using JSimple.Logging;
using Microsoft.Extensions.Logging.Console;

// Placed in the Microsoft.Extensions.Logging namespace (matching AddConsole / AddConsoleFormatter)
// so it surfaces wherever logging is configured, with no extra using.
namespace Microsoft.Extensions.Logging;

/// <summary>
/// <see cref="ILoggingBuilder"/> helpers for registering the <see cref="JSimpleFormatter"/>
/// JSON console formatter.
/// </summary>
public static class JSimpleConsoleLoggerExtensions
{
    /// <summary>
    /// Adds the console logger using <see cref="JSimpleFormatter"/> with default options.
    /// </summary>
    public static ILoggingBuilder AddJSimpleConsole(this ILoggingBuilder builder)
        => builder.AddJSimpleConsole(static _ => { });

    /// <summary>
    /// Adds the console logger using <see cref="JSimpleFormatter"/> and configures its options.
    /// </summary>
    /// <param name="builder">The logging builder.</param>
    /// <param name="configure">Callback to configure <see cref="JSimpleFormatterOptions"/>.</param>
    public static ILoggingBuilder AddJSimpleConsole(
        this ILoggingBuilder builder,
        Action<JSimpleFormatterOptions> configure)
    {
        if (builder is null)   throw new ArgumentNullException(nameof(builder));
        if (configure is null) throw new ArgumentNullException(nameof(configure));

        builder.AddConsole(options => options.FormatterName = JSimpleFormatter.FormatterName);
        builder.AddConsoleFormatter<JSimpleFormatter, JSimpleFormatterOptions>(configure);
        return builder;
    }
}

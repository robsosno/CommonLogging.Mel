namespace Common.Logging;

/// <summary>
/// Delegate used as the inner handler that receives a format string and arguments and returns the formatted message.
/// </summary>
/// <param name="format">A composite format string.</param>
/// <param name="args">An object array that contains zero or more objects to format.</param>
/// <returns>The formatted message.</returns>
public delegate string FormatMessageHandler(string format, params object[] args);

/// <summary>
/// Delegate used as a deferred message producer. The implementation receives a <see cref="FormatMessageHandler"/>
/// and calls it with the desired format string and arguments. The delegate is only invoked when the
/// corresponding log level is enabled, avoiding unnecessary string allocations.
/// </summary>
/// <param name="formatMessageHandler">The handler to call with the format string and arguments.</param>
public delegate void FormatMessageCallback(FormatMessageHandler formatMessageHandler);

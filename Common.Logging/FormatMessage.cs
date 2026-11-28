// As in the original Common.Logging (2.x and 3.x), "FormatMessageCallback" is only a compile-time
// alias for Action<FormatMessageHandler>, not a type of its own. The public ILog surface therefore
// takes Action<FormatMessageHandler>, so callers can pass an Action<FormatMessageHandler> variable,
// and ILog implementations or mocks written against the original library compile unchanged.
// The alias is visible only inside this assembly.
global using FormatMessageCallback = System.Action<Common.Logging.FormatMessageHandler>;

namespace Common.Logging;

/// <summary>
/// Delegate used as the inner handler that receives a format string and arguments and returns the formatted message.
/// </summary>
/// <param name="format">A composite format string.</param>
/// <param name="args">An object array that contains zero or more objects to format.</param>
/// <returns>The formatted message.</returns>
public delegate string FormatMessageHandler(string format, params object[] args);

using Common.Logging.Internal;
using Microsoft.Extensions.Logging;
using MelLogLevel = Microsoft.Extensions.Logging.LogLevel;

namespace Common.Logging;

internal sealed class MelLog : ILog
{
    private readonly ILogger _logger;

    public MelLog(ILogger logger)
    {
        _logger = logger;
    }

    #region IsEnabled

    public bool IsTraceEnabled => _logger.IsEnabled(MelLogLevel.Trace);
    public bool IsDebugEnabled => _logger.IsEnabled(MelLogLevel.Debug);
    public bool IsInfoEnabled  => _logger.IsEnabled(MelLogLevel.Information);
    public bool IsWarnEnabled  => _logger.IsEnabled(MelLogLevel.Warning);
    public bool IsErrorEnabled => _logger.IsEnabled(MelLogLevel.Error);
    public bool IsFatalEnabled => _logger.IsEnabled(MelLogLevel.Critical);

    #endregion

    // -------------------------------------------------------------------------
    // Private helpers
    // -------------------------------------------------------------------------

    /// <summary>
    /// Handles all XxxFormat overloads.
    /// <list type="bullet">
    /// <item><description>Composite formats (<c>"{0} {1}"</c>, the Common.Logging convention) and any
    /// call with an <paramref name="formatProvider"/> are rendered with <c>string.Format</c> — argument
    /// indices, repeated placeholders and culture behave exactly as in Common.Logging. The arguments
    /// and the original format still reach MEL as key/value state.</description></item>
    /// <item><description>Named MEL templates (<c>"{OrderId}"</c>) are passed straight through to MEL so
    /// structured properties keep their names.</description></item>
    /// </list>
    /// </summary>
    private void LogFormattedMsg(MelLogLevel level, IFormatProvider? formatProvider, string format, Exception? exception, object[]? args)
    {
        if (!_logger.IsEnabled(level))
            return;

        if (formatProvider is null && StringFormatState.IsNamedTemplate(format))
        {
#pragma warning disable CA2254 // Template should be a static expression
            _logger.Log(level, exception, format, args ?? []);
#pragma warning restore CA2254
        }
        else
        {
            _logger.Log(level, default, new StringFormatState(format, args, formatProvider), exception, StringFormatState.Formatter);
        }
    }

    /// <summary>
    /// Handles all Xxx(FormatMessageCallback) overloads. The callback is only invoked when the
    /// level is enabled. The handler captures the format and arguments, which are then logged with
    /// the same rules as <see cref="LogFormattedMsg"/>. As in Common.Logging, a callback that passes
    /// no arguments (and no provider is given) logs its text verbatim, without <c>string.Format</c>.
    /// </summary>
    private void LogCallbackMsg(MelLogLevel level, IFormatProvider? formatProvider, FormatMessageCallback callback, Exception? exception)
    {
        if (!_logger.IsEnabled(level))
            return;

        string? capturedFormat = null;
        object[]? capturedArgs = null;
        StringFormatState? state = null;

        callback((fmt, args) =>
        {
            capturedFormat = fmt;
            capturedArgs   = args ?? [];
            if (formatProvider is null && capturedArgs.Length > 0 && StringFormatState.IsNamedTemplate(fmt))
            {
                // Rendered by MEL later; there is no public MEL API to render a template here.
                state = null;
                return fmt;
            }
            state = new StringFormatState(fmt, capturedArgs, formatProvider,
                verbatim: formatProvider is null && capturedArgs.Length == 0);
            return state.ToString();
        });

        if (capturedFormat is null)
            return;

        if (state is not null)
        {
            _logger.Log(level, default, state, exception, StringFormatState.Formatter);
        }
        else
        {
#pragma warning disable CA2254
            _logger.Log(level, exception, capturedFormat, capturedArgs!);
#pragma warning restore CA2254
        }
    }

    // -------------------------------------------------------------------------
    // Trace
    // -------------------------------------------------------------------------

    public void Trace(object message) =>
        _logger.Log(MelLogLevel.Trace, (Exception?)null, "{Message}", message?.ToString());

    public void Trace(object message, Exception exception) =>
        _logger.Log(MelLogLevel.Trace, exception, "{Message}", message?.ToString());

    public void Trace(FormatMessageCallback formatMessageCallback) =>
        LogCallbackMsg(MelLogLevel.Trace, null, formatMessageCallback, null);

    public void Trace(FormatMessageCallback formatMessageCallback, Exception exception) =>
        LogCallbackMsg(MelLogLevel.Trace, null, formatMessageCallback, exception);

    public void Trace(IFormatProvider formatProvider, FormatMessageCallback formatMessageCallback) =>
        LogCallbackMsg(MelLogLevel.Trace, formatProvider, formatMessageCallback, null);

    public void Trace(IFormatProvider formatProvider, FormatMessageCallback formatMessageCallback, Exception exception) =>
        LogCallbackMsg(MelLogLevel.Trace, formatProvider, formatMessageCallback, exception);

    public void TraceFormat(string format, params object[] args) =>
        LogFormattedMsg(MelLogLevel.Trace, null, format, null, args);

    public void TraceFormat(string format, Exception exception, params object[] args) =>
        LogFormattedMsg(MelLogLevel.Trace, null, format, exception, args);

    public void TraceFormat(IFormatProvider formatProvider, string format, params object[] args) =>
        LogFormattedMsg(MelLogLevel.Trace, formatProvider, format, null, args);

    public void TraceFormat(IFormatProvider formatProvider, string format, Exception exception, params object[] args) =>
        LogFormattedMsg(MelLogLevel.Trace, formatProvider, format, exception, args);

    // -------------------------------------------------------------------------
    // Debug
    // -------------------------------------------------------------------------

    public void Debug(object message) =>
        _logger.Log(MelLogLevel.Debug, (Exception?)null, "{Message}", message?.ToString());

    public void Debug(object message, Exception exception) =>
        _logger.Log(MelLogLevel.Debug, exception, "{Message}", message?.ToString());

    public void Debug(FormatMessageCallback formatMessageCallback) =>
        LogCallbackMsg(MelLogLevel.Debug, null, formatMessageCallback, null);

    public void Debug(FormatMessageCallback formatMessageCallback, Exception exception) =>
        LogCallbackMsg(MelLogLevel.Debug, null, formatMessageCallback, exception);

    public void Debug(IFormatProvider formatProvider, FormatMessageCallback formatMessageCallback) =>
        LogCallbackMsg(MelLogLevel.Debug, formatProvider, formatMessageCallback, null);

    public void Debug(IFormatProvider formatProvider, FormatMessageCallback formatMessageCallback, Exception exception) =>
        LogCallbackMsg(MelLogLevel.Debug, formatProvider, formatMessageCallback, exception);

    public void DebugFormat(string format, params object[] args) =>
        LogFormattedMsg(MelLogLevel.Debug, null, format, null, args);

    public void DebugFormat(string format, Exception exception, params object[] args) =>
        LogFormattedMsg(MelLogLevel.Debug, null, format, exception, args);

    public void DebugFormat(IFormatProvider formatProvider, string format, params object[] args) =>
        LogFormattedMsg(MelLogLevel.Debug, formatProvider, format, null, args);

    public void DebugFormat(IFormatProvider formatProvider, string format, Exception exception, params object[] args) =>
        LogFormattedMsg(MelLogLevel.Debug, formatProvider, format, exception, args);

    // -------------------------------------------------------------------------
    // Info
    // -------------------------------------------------------------------------

    public void Info(object message) =>
        _logger.Log(MelLogLevel.Information, (Exception?)null, "{Message}", message?.ToString());

    public void Info(object message, Exception exception) =>
        _logger.Log(MelLogLevel.Information, exception, "{Message}", message?.ToString());

    public void Info(FormatMessageCallback formatMessageCallback) =>
        LogCallbackMsg(MelLogLevel.Information, null, formatMessageCallback, null);

    public void Info(FormatMessageCallback formatMessageCallback, Exception exception) =>
        LogCallbackMsg(MelLogLevel.Information, null, formatMessageCallback, exception);

    public void Info(IFormatProvider formatProvider, FormatMessageCallback formatMessageCallback) =>
        LogCallbackMsg(MelLogLevel.Information, formatProvider, formatMessageCallback, null);

    public void Info(IFormatProvider formatProvider, FormatMessageCallback formatMessageCallback, Exception exception) =>
        LogCallbackMsg(MelLogLevel.Information, formatProvider, formatMessageCallback, exception);

    public void InfoFormat(string format, params object[] args) =>
        LogFormattedMsg(MelLogLevel.Information, null, format, null, args);

    public void InfoFormat(string format, Exception exception, params object[] args) =>
        LogFormattedMsg(MelLogLevel.Information, null, format, exception, args);

    public void InfoFormat(IFormatProvider formatProvider, string format, params object[] args) =>
        LogFormattedMsg(MelLogLevel.Information, formatProvider, format, null, args);

    public void InfoFormat(IFormatProvider formatProvider, string format, Exception exception, params object[] args) =>
        LogFormattedMsg(MelLogLevel.Information, formatProvider, format, exception, args);

    // -------------------------------------------------------------------------
    // Warn
    // -------------------------------------------------------------------------

    public void Warn(object message) =>
        _logger.Log(MelLogLevel.Warning, (Exception?)null, "{Message}", message?.ToString());

    public void Warn(object message, Exception exception) =>
        _logger.Log(MelLogLevel.Warning, exception, "{Message}", message?.ToString());

    public void Warn(FormatMessageCallback formatMessageCallback) =>
        LogCallbackMsg(MelLogLevel.Warning, null, formatMessageCallback, null);

    public void Warn(FormatMessageCallback formatMessageCallback, Exception exception) =>
        LogCallbackMsg(MelLogLevel.Warning, null, formatMessageCallback, exception);

    public void Warn(IFormatProvider formatProvider, FormatMessageCallback formatMessageCallback) =>
        LogCallbackMsg(MelLogLevel.Warning, formatProvider, formatMessageCallback, null);

    public void Warn(IFormatProvider formatProvider, FormatMessageCallback formatMessageCallback, Exception exception) =>
        LogCallbackMsg(MelLogLevel.Warning, formatProvider, formatMessageCallback, exception);

    public void WarnFormat(string format, params object[] args) =>
        LogFormattedMsg(MelLogLevel.Warning, null, format, null, args);

    public void WarnFormat(string format, Exception exception, params object[] args) =>
        LogFormattedMsg(MelLogLevel.Warning, null, format, exception, args);

    public void WarnFormat(IFormatProvider formatProvider, string format, params object[] args) =>
        LogFormattedMsg(MelLogLevel.Warning, formatProvider, format, null, args);

    public void WarnFormat(IFormatProvider formatProvider, string format, Exception exception, params object[] args) =>
        LogFormattedMsg(MelLogLevel.Warning, formatProvider, format, exception, args);

    // -------------------------------------------------------------------------
    // Error
    // -------------------------------------------------------------------------

    public void Error(object message) =>
        _logger.Log(MelLogLevel.Error, (Exception?)null, "{Message}", message?.ToString());

    public void Error(object message, Exception exception) =>
        _logger.Log(MelLogLevel.Error, exception, "{Message}", message?.ToString());

    public void Error(FormatMessageCallback formatMessageCallback) =>
        LogCallbackMsg(MelLogLevel.Error, null, formatMessageCallback, null);

    public void Error(FormatMessageCallback formatMessageCallback, Exception exception) =>
        LogCallbackMsg(MelLogLevel.Error, null, formatMessageCallback, exception);

    public void Error(IFormatProvider formatProvider, FormatMessageCallback formatMessageCallback) =>
        LogCallbackMsg(MelLogLevel.Error, formatProvider, formatMessageCallback, null);

    public void Error(IFormatProvider formatProvider, FormatMessageCallback formatMessageCallback, Exception exception) =>
        LogCallbackMsg(MelLogLevel.Error, formatProvider, formatMessageCallback, exception);

    public void ErrorFormat(string format, params object[] args) =>
        LogFormattedMsg(MelLogLevel.Error, null, format, null, args);

    public void ErrorFormat(string format, Exception exception, params object[] args) =>
        LogFormattedMsg(MelLogLevel.Error, null, format, exception, args);

    public void ErrorFormat(IFormatProvider formatProvider, string format, params object[] args) =>
        LogFormattedMsg(MelLogLevel.Error, formatProvider, format, null, args);

    public void ErrorFormat(IFormatProvider formatProvider, string format, Exception exception, params object[] args) =>
        LogFormattedMsg(MelLogLevel.Error, formatProvider, format, exception, args);

    // -------------------------------------------------------------------------
    // Fatal
    // -------------------------------------------------------------------------

    public void Fatal(object message) =>
        _logger.Log(MelLogLevel.Critical, (Exception?)null, "{Message}", message?.ToString());

    public void Fatal(object message, Exception exception) =>
        _logger.Log(MelLogLevel.Critical, exception, "{Message}", message?.ToString());

    public void Fatal(FormatMessageCallback formatMessageCallback) =>
        LogCallbackMsg(MelLogLevel.Critical, null, formatMessageCallback, null);

    public void Fatal(FormatMessageCallback formatMessageCallback, Exception exception) =>
        LogCallbackMsg(MelLogLevel.Critical, null, formatMessageCallback, exception);

    public void Fatal(IFormatProvider formatProvider, FormatMessageCallback formatMessageCallback) =>
        LogCallbackMsg(MelLogLevel.Critical, formatProvider, formatMessageCallback, null);

    public void Fatal(IFormatProvider formatProvider, FormatMessageCallback formatMessageCallback, Exception exception) =>
        LogCallbackMsg(MelLogLevel.Critical, formatProvider, formatMessageCallback, exception);

    public void FatalFormat(string format, params object[] args) =>
        LogFormattedMsg(MelLogLevel.Critical, null, format, null, args);

    public void FatalFormat(string format, Exception exception, params object[] args) =>
        LogFormattedMsg(MelLogLevel.Critical, null, format, exception, args);

    public void FatalFormat(IFormatProvider formatProvider, string format, params object[] args) =>
        LogFormattedMsg(MelLogLevel.Critical, formatProvider, format, null, args);

    public void FatalFormat(IFormatProvider formatProvider, string format, Exception exception, params object[] args) =>
        LogFormattedMsg(MelLogLevel.Critical, formatProvider, format, exception, args);
}

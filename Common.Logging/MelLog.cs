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
    /// Handles all XxxFormat overloads. When <paramref name="formatProvider"/> is null the format
    /// template and args are passed straight through to MEL so structured properties are preserved.
    /// When a provider is supplied MEL has no matching API, so we pre-format and pass a plain string.
    /// </summary>
    private void LogFormattedMsg(MelLogLevel level, IFormatProvider? formatProvider, string format, Exception? exception, object[] args)
    {
        if (!_logger.IsEnabled(level))
            return;

        if (formatProvider is null)
        {
            // Pass template + args to MEL — structured properties preserved.
#pragma warning disable CA2254 // Template should be a static expression
            _logger.Log(level, exception, format, args);
#pragma warning restore CA2254
        }
        else
        {
            // MEL has no IFormatProvider support; pre-format and log as plain message.
            var message = string.Format(formatProvider, format, args);
            _logger.Log(level, exception, "{Message}", message);
        }
    }

    /// <summary>
    /// Handles all Xxx(FormatMessageCallback) overloads. The callback is only invoked when the
    /// level is enabled. The handler lambda captures the format template and args so they can be
    /// passed structurally to MEL — preserving named properties.
    /// When <paramref name="formatProvider"/> is non-null, the handler formats via the provider
    /// and the result is logged as a plain string.
    /// </summary>
    private void LogCallbackMsg(MelLogLevel level, IFormatProvider? formatProvider, FormatMessageCallback callback, Exception? exception)
    {
        if (!_logger.IsEnabled(level))
            return;

        if (formatProvider is null)
        {
            string? capturedFormat = null;
            object[]? capturedArgs = null;

            callback((fmt, args) =>
            {
                capturedFormat = fmt;
                capturedArgs = args;
                return string.Format(fmt, args);
            });

            if (capturedFormat is not null)
            {
#pragma warning disable CA2254
                _logger.Log(level, exception, capturedFormat, capturedArgs ?? []);
#pragma warning restore CA2254
            }
        }
        else
        {
            // Provider-aware formatting; structured logging not preserved for this overload.
            string? message = null;
            callback((fmt, args) =>
            {
                message = string.Format(formatProvider, fmt, args);
                return message;
            });

            if (message is not null)
                _logger.Log(level, exception, "{Message}", message);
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

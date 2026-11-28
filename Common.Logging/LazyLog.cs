using Microsoft.Extensions.Logging;
using Common.Logging.Internal;

namespace Common.Logging;

/// <summary>
/// An <see cref="ILog"/> that defers resolution to the shared <see cref="ILoggerFactory"/> held in
/// <see cref="LoggingState"/>. It caches the resolved inner logger but re-resolves whenever the
/// factory changes (tracked by <see cref="LoggingState.Version"/>), so a logger captured before
/// logging is configured begins emitting as soon as a factory is installed — initialisation order
/// no longer matters.
/// </summary>
internal sealed class LazyLog : ILog
{
    // Logger and the version it was resolved at travel in one immutable object, published
    // through a single volatile reference — a reader can never pair a fresh version with a
    // logger resolved from the previous factory (possible when they were two separate fields).
    private sealed class Resolved
    {
        internal readonly ILog Inner;
        internal readonly int Version;
        internal Resolved(ILog inner, int version) { Inner = inner; Version = version; }
    }

    private readonly Func<ILoggerFactory, ILogger> _create;
    private volatile Resolved? _resolved;

    internal LazyLog(Func<ILoggerFactory, ILogger> create) => _create = create;

    private ILog Resolve()
    {
        // Benign race: two threads may both resolve a new inner logger. Both produce
        // equivalent loggers; the extra allocation is acceptable, and a later factory
        // change is picked up on the next call once the version moves.
        int v = LoggingState.Version;
        var r = _resolved;
        if (r is null || r.Version != v)
        {
            r = new Resolved(new MelLog(LoggingState.CreateLogger(_create)), v);
            _resolved = r;
        }
        return r.Inner;
    }

    // ── IsEnabled ─────────────────────────────────────────────────────────

    public bool IsTraceEnabled => Resolve().IsTraceEnabled;
    public bool IsDebugEnabled => Resolve().IsDebugEnabled;
    public bool IsInfoEnabled  => Resolve().IsInfoEnabled;
    public bool IsWarnEnabled  => Resolve().IsWarnEnabled;
    public bool IsErrorEnabled => Resolve().IsErrorEnabled;
    public bool IsFatalEnabled => Resolve().IsFatalEnabled;

    // ── Trace ─────────────────────────────────────────────────────────────

    public void Trace(object message) => Resolve().Trace(message);
    public void Trace(object message, Exception exception) => Resolve().Trace(message, exception);
    public void Trace(FormatMessageCallback cb) => Resolve().Trace(cb);
    public void Trace(FormatMessageCallback cb, Exception exception) => Resolve().Trace(cb, exception);
    public void Trace(IFormatProvider fp, FormatMessageCallback cb) => Resolve().Trace(fp, cb);
    public void Trace(IFormatProvider fp, FormatMessageCallback cb, Exception exception) => Resolve().Trace(fp, cb, exception);
    public void TraceFormat(string format, params object[] args) => Resolve().TraceFormat(format, args);
    public void TraceFormat(string format, Exception exception, params object[] args) => Resolve().TraceFormat(format, exception, args);
    public void TraceFormat(IFormatProvider fp, string format, params object[] args) => Resolve().TraceFormat(fp, format, args);
    public void TraceFormat(IFormatProvider fp, string format, Exception exception, params object[] args) => Resolve().TraceFormat(fp, format, exception, args);

    // ── Debug ─────────────────────────────────────────────────────────────

    public void Debug(object message) => Resolve().Debug(message);
    public void Debug(object message, Exception exception) => Resolve().Debug(message, exception);
    public void Debug(FormatMessageCallback cb) => Resolve().Debug(cb);
    public void Debug(FormatMessageCallback cb, Exception exception) => Resolve().Debug(cb, exception);
    public void Debug(IFormatProvider fp, FormatMessageCallback cb) => Resolve().Debug(fp, cb);
    public void Debug(IFormatProvider fp, FormatMessageCallback cb, Exception exception) => Resolve().Debug(fp, cb, exception);
    public void DebugFormat(string format, params object[] args) => Resolve().DebugFormat(format, args);
    public void DebugFormat(string format, Exception exception, params object[] args) => Resolve().DebugFormat(format, exception, args);
    public void DebugFormat(IFormatProvider fp, string format, params object[] args) => Resolve().DebugFormat(fp, format, args);
    public void DebugFormat(IFormatProvider fp, string format, Exception exception, params object[] args) => Resolve().DebugFormat(fp, format, exception, args);

    // ── Info ──────────────────────────────────────────────────────────────

    public void Info(object message) => Resolve().Info(message);
    public void Info(object message, Exception exception) => Resolve().Info(message, exception);
    public void Info(FormatMessageCallback cb) => Resolve().Info(cb);
    public void Info(FormatMessageCallback cb, Exception exception) => Resolve().Info(cb, exception);
    public void Info(IFormatProvider fp, FormatMessageCallback cb) => Resolve().Info(fp, cb);
    public void Info(IFormatProvider fp, FormatMessageCallback cb, Exception exception) => Resolve().Info(fp, cb, exception);
    public void InfoFormat(string format, params object[] args) => Resolve().InfoFormat(format, args);
    public void InfoFormat(string format, Exception exception, params object[] args) => Resolve().InfoFormat(format, exception, args);
    public void InfoFormat(IFormatProvider fp, string format, params object[] args) => Resolve().InfoFormat(fp, format, args);
    public void InfoFormat(IFormatProvider fp, string format, Exception exception, params object[] args) => Resolve().InfoFormat(fp, format, exception, args);

    // ── Warn ──────────────────────────────────────────────────────────────

    public void Warn(object message) => Resolve().Warn(message);
    public void Warn(object message, Exception exception) => Resolve().Warn(message, exception);
    public void Warn(FormatMessageCallback cb) => Resolve().Warn(cb);
    public void Warn(FormatMessageCallback cb, Exception exception) => Resolve().Warn(cb, exception);
    public void Warn(IFormatProvider fp, FormatMessageCallback cb) => Resolve().Warn(fp, cb);
    public void Warn(IFormatProvider fp, FormatMessageCallback cb, Exception exception) => Resolve().Warn(fp, cb, exception);
    public void WarnFormat(string format, params object[] args) => Resolve().WarnFormat(format, args);
    public void WarnFormat(string format, Exception exception, params object[] args) => Resolve().WarnFormat(format, exception, args);
    public void WarnFormat(IFormatProvider fp, string format, params object[] args) => Resolve().WarnFormat(fp, format, args);
    public void WarnFormat(IFormatProvider fp, string format, Exception exception, params object[] args) => Resolve().WarnFormat(fp, format, exception, args);

    // ── Error ─────────────────────────────────────────────────────────────

    public void Error(object message) => Resolve().Error(message);
    public void Error(object message, Exception exception) => Resolve().Error(message, exception);
    public void Error(FormatMessageCallback cb) => Resolve().Error(cb);
    public void Error(FormatMessageCallback cb, Exception exception) => Resolve().Error(cb, exception);
    public void Error(IFormatProvider fp, FormatMessageCallback cb) => Resolve().Error(fp, cb);
    public void Error(IFormatProvider fp, FormatMessageCallback cb, Exception exception) => Resolve().Error(fp, cb, exception);
    public void ErrorFormat(string format, params object[] args) => Resolve().ErrorFormat(format, args);
    public void ErrorFormat(string format, Exception exception, params object[] args) => Resolve().ErrorFormat(format, exception, args);
    public void ErrorFormat(IFormatProvider fp, string format, params object[] args) => Resolve().ErrorFormat(fp, format, args);
    public void ErrorFormat(IFormatProvider fp, string format, Exception exception, params object[] args) => Resolve().ErrorFormat(fp, format, exception, args);

    // ── Fatal ─────────────────────────────────────────────────────────────

    public void Fatal(object message) => Resolve().Fatal(message);
    public void Fatal(object message, Exception exception) => Resolve().Fatal(message, exception);
    public void Fatal(FormatMessageCallback cb) => Resolve().Fatal(cb);
    public void Fatal(FormatMessageCallback cb, Exception exception) => Resolve().Fatal(cb, exception);
    public void Fatal(IFormatProvider fp, FormatMessageCallback cb) => Resolve().Fatal(fp, cb);
    public void Fatal(IFormatProvider fp, FormatMessageCallback cb, Exception exception) => Resolve().Fatal(fp, cb, exception);
    public void FatalFormat(string format, params object[] args) => Resolve().FatalFormat(format, args);
    public void FatalFormat(string format, Exception exception, params object[] args) => Resolve().FatalFormat(format, exception, args);
    public void FatalFormat(IFormatProvider fp, string format, params object[] args) => Resolve().FatalFormat(fp, format, args);
    public void FatalFormat(IFormatProvider fp, string format, Exception exception, params object[] args) => Resolve().FatalFormat(fp, format, exception, args);
}

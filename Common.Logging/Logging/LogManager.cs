using System;
using Microsoft.Extensions.Logging;
using Common.Logging.Internal;

namespace Logging;

/// <summary>
/// Ambient logging facade that hands out Microsoft.Extensions.Logging <see cref="ILogger"/>
/// instances to code (including static classes) that cannot receive one via DI.
/// </summary>
/// <remarks>
/// <para>
/// This is the <em>forward path</em> for code migrating off the Common.Logging <c>ILog</c> API:
/// a class swaps <c>Common.Logging.ILog</c> for an <see cref="ILogger"/> obtained here, one class
/// at a time, with no change to how logging is initialised.
/// </para>
/// <para>
/// The underlying <see cref="ILoggerFactory"/> is shared with <see cref="Common.Logging.LogManager"/>
/// (both read <c>Common.Logging.Internal.LoggingState</c>), so a single initialisation call —
/// <see cref="Factory"/>, <see cref="TryInitialize"/>, or
/// <see cref="Common.Logging.LogManager.SetLoggersFactory"/> — configures both facades. Defaults to
/// a no-op factory; the host assigns a real one once at startup:
/// </para>
/// <code>
/// Logging.LogManager.Factory = host.Services.GetRequiredService&lt;ILoggerFactory&gt;();
/// </code>
/// </remarks>
public static class LogManager
{
    /// <summary>
    /// Gets or sets the current logger factory (shared with <see cref="Common.Logging.LogManager"/>).
    /// Setting <see langword="null"/> coerces to a no-op factory. Loggers handed out by
    /// <see cref="GetLogger{T}"/> refresh automatically.
    /// </summary>
    public static ILoggerFactory Factory
    {
        get => LoggingState.Factory;
        set => LoggingState.Set(value);
    }

    /// <summary>
    /// Set-once initialiser: assigns <paramref name="factory"/> only while logging is still
    /// uninitialised. Returns <see langword="true"/> when it assigned. Idempotent — won't clobber
    /// an explicit <see cref="Factory"/> / <see cref="Common.Logging.LogManager.SetLoggersFactory"/>
    /// assignment, and is safe to call from several DI registrations.
    /// </summary>
    public static bool TryInitialize(ILoggerFactory? factory) => LoggingState.TryInitialize(factory);

    /// <summary>
    /// Returns a lazily-resolving <see cref="ILogger"/> for <paramref name="type"/>. The category is
    /// <see cref="Type.FullName"/> (e.g. <c>Outer+Inner</c>) — the original Common.Logging convention
    /// and the same one <see cref="Common.Logging.LogManager.GetLogger(Type)"/> uses, so a class keeps
    /// its category when it migrates from <c>ILog</c> to <see cref="ILogger"/>.
    /// </summary>
    public static ILogger GetLogger(Type type)
    {
        string category = LoggingState.CategoryOf(type);
        return new LazyLogger(f => f.CreateLogger(category));
    }

    /// <summary>Returns a lazily-resolving <see cref="ILogger"/> for <typeparamref name="T"/>.</summary>
    public static ILogger GetLogger<T>() => GetLogger(typeof(T));

    /// <summary>Resets the shared factory to the no-op factory. Test-isolation hook.</summary>
    public static void Reset() => LoggingState.Reset();

    // ── Lazy wrapper ───────────────────────────────────────────────────────────

    private sealed class LazyLogger : ILogger
    {
        // Logger and the version it was resolved at travel in one immutable object, published
        // through a single volatile reference — a reader can never pair a fresh version with a
        // logger resolved from the previous factory (possible when they were two separate fields).
        private sealed class Resolved
        {
            internal readonly ILogger Inner;
            internal readonly int Version;
            internal Resolved(ILogger inner, int version) { Inner = inner; Version = version; }
        }

        private readonly Func<ILoggerFactory, ILogger> _create;
        private volatile Resolved? _resolved;

        internal LazyLogger(Func<ILoggerFactory, ILogger> create) => _create = create;

        private ILogger Resolve()
        {
            // Benign race: two threads may both create a new inner logger. Both produce
            // equivalent loggers; the extra allocation is acceptable.
            int v = LoggingState.Version;
            var r = _resolved;
            if (r is null || r.Version != v)
            {
                r = new Resolved(LoggingState.CreateLogger(_create), v);
                _resolved = r;
            }
            return r.Inner;
        }

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state,
            Exception? exception, Func<TState, Exception?, string> formatter)
            => Resolve().Log(logLevel, eventId, state, exception, formatter);

        public bool IsEnabled(LogLevel logLevel) => Resolve().IsEnabled(logLevel);

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull
            => Resolve().BeginScope(state);
    }
}

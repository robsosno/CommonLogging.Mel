using System;
using System.Diagnostics;
using Microsoft.Extensions.Logging;
using Common.Logging.Internal;

namespace Common.Logging;

/// <summary>
/// Central access point for obtaining <see cref="ILog"/> instances.
/// Mirrors the Common.Logging 2.1 <c>LogManager</c> API.
/// </summary>
/// <remarks>
/// <para>
/// By default all loggers are no-ops. The host wires in a real <see cref="ILoggerFactory"/>
/// once at startup, in one of two ways:
/// </para>
/// <list type="bullet">
/// <item><description><see cref="SetLoggersFactory"/> — eager; replaces whatever is current.</description></item>
/// <item><description><see cref="TryInitialize"/> — set-once / idempotent; safe to call from DI
/// registrations that may run more than once, and won't clobber an explicit assignment.</description></item>
/// </list>
/// <para>
/// The <see cref="ILoggerFactory"/> set here is shared with <see cref="Logging.LogManager"/> (the
/// MEL <c>ILogger</c> facade) — one initialisation call lights up both.
/// </para>
/// <para>
/// <see cref="GetLogger{T}"/> hands back a lazily-resolving <see cref="ILog"/>: it caches its inner
/// logger but re-resolves whenever the factory changes. A logger captured in a static field
/// <em>before</em> the host configures logging therefore starts emitting as soon as the factory is
/// set — initialisation order no longer matters.
/// </para>
/// </remarks>
public static class LogManager
{
    /// <summary>
    /// Replaces the active <see cref="ILoggerFactory"/> (shared with <see cref="Logging.LogManager"/>).
    /// Passing <see langword="null"/> resets to
    /// <see cref="Microsoft.Extensions.Logging.Abstractions.NullLoggerFactory"/> (no-op logging).
    /// </summary>
    public static void SetLoggersFactory(ILoggerFactory? factory) => LoggingState.Set(factory);

    /// <summary>
    /// Set-once initialiser for the shared <see cref="ILoggerFactory"/>: installs
    /// <paramref name="factory"/> only while logging is still uninitialised. Returns whether it
    /// assigned. Idempotent — safe to call from several DI singleton factories without overwriting
    /// an explicit <see cref="SetLoggersFactory"/> / <see cref="Logging.LogManager.Factory"/>
    /// assignment.
    /// </summary>
    public static bool TryInitialize(ILoggerFactory? factory) => LoggingState.TryInitialize(factory);

    /// <summary>Resets logging to no-op (same effect as passing <see langword="null"/> to <see cref="SetLoggersFactory"/>).</summary>
    public static void CleanLoggerFactory() => LoggingState.Set(null);

    /// <summary>Returns an <see cref="ILog"/> whose category is the fully-qualified name of <typeparamref name="T"/>.</summary>
    public static ILog GetLogger<T>() => new LazyLog(f => new MelLog(f.CreateLogger(typeof(T))));

    /// <summary>Returns an <see cref="ILog"/> whose category is the fully-qualified name of <paramref name="type"/>.</summary>
    public static ILog GetLogger(Type type) => new LazyLog(f => new MelLog(f.CreateLogger(type)));

    /// <summary>Returns an <see cref="ILog"/> with the given category <paramref name="name"/>.</summary>
    public static ILog GetLogger(string name) => new LazyLog(f => new MelLog(f.CreateLogger(name)));

    /// <summary>
    /// Returns an <see cref="ILog"/> whose category is the type of the immediate caller.
    /// Uses a one-frame stack walk; slightly more expensive than <see cref="GetLogger{T}"/>.
    /// </summary>
    public static ILog GetCurrentClassLogger()
    {
        var callerType = new StackFrame(1, false).GetMethod()?.DeclaringType;
        return callerType is not null
            ? new LazyLog(f => new MelLog(f.CreateLogger(callerType)))
            : new LazyLog(f => new MelLog(f.CreateLogger("Unknown")));
    }
}

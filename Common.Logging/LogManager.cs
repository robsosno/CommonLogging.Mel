using System;
using System.Diagnostics;
using System.Runtime.CompilerServices;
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

    /// <summary>
    /// Returns an <see cref="ILog"/> whose category is <see cref="Type.FullName"/> of
    /// <typeparamref name="T"/> (as in Common.Logging, e.g. <c>Outer+Inner</c>).
    /// </summary>
    public static ILog GetLogger<T>() => GetLogger(typeof(T));

    /// <summary>
    /// Returns an <see cref="ILog"/> whose category is <see cref="Type.FullName"/> of
    /// <paramref name="type"/> (as in Common.Logging, e.g. <c>Outer+Inner</c>).
    /// </summary>
    public static ILog GetLogger(Type type) => GetLogger(LoggingState.CategoryOf(type));

    /// <summary>Returns an <see cref="ILog"/> with the given category <paramref name="name"/>.</summary>
    public static ILog GetLogger(string name) => new LazyLog(f => f.CreateLogger(name));

    /// <summary>
    /// Returns an <see cref="ILog"/> whose category is the type of the immediate caller.
    /// Uses a one-frame stack walk; slightly more expensive than <see cref="GetLogger{T}"/>.
    /// When called from a lambda, local function, iterator or <c>async</c> method, the category is
    /// the user type that declares it, not the compiler-generated helper class.
    /// </summary>
    // NoInlining (as in the original Common.Logging): if the JIT inlined this method into its
    // caller, frame 1 would be the caller's caller and the logger would get the wrong category.
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static ILog GetCurrentClassLogger()
    {
        var callerType = new StackFrame(1, false).GetMethod()?.DeclaringType;
        while (callerType is { DeclaringType: not null }
               && callerType.IsDefined(typeof(CompilerGeneratedAttribute), inherit: false))
            callerType = callerType.DeclaringType;
        return GetLogger(callerType is not null ? LoggingState.CategoryOf(callerType) : "Unknown");
    }
}

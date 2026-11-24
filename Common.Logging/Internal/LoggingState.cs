using System.Threading;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace Common.Logging.Internal;

/// <summary>
/// Single source of truth for the process-wide <see cref="ILoggerFactory"/> shared by the
/// Common.Logging <c>ILog</c> facade (<see cref="Common.Logging.LogManager"/>) and the
/// MEL <c>ILogger</c> facade (<c>Logging.LogManager</c>). Because both read from here, one
/// initialisation call configures both. Defaults to <see cref="NullLoggerFactory.Instance"/>.
/// </summary>
internal static class LoggingState
{
    private static ILoggerFactory _factory = NullLoggerFactory.Instance;
    private static int _version;

    /// <summary>The current factory (never null).</summary>
    internal static ILoggerFactory Factory => Volatile.Read(ref _factory);

    /// <summary>Monotonic counter bumped on every factory change; lazy loggers re-resolve when it moves.</summary>
    internal static int Version => Volatile.Read(ref _version);

    /// <summary>True while no real factory has been installed (still the no-op sentinel).</summary>
    internal static bool IsUninitialised
        => ReferenceEquals(Volatile.Read(ref _factory), NullLoggerFactory.Instance);

    /// <summary>Replaces the factory; <see langword="null"/> coerces to the no-op factory.</summary>
    /// <remarks>The factory is written before the version is bumped; readers do the reverse
    /// (version, then factory), so a reader that observes the new version also sees the new
    /// factory.</remarks>
    internal static void Set(ILoggerFactory? factory)
    {
        Volatile.Write(ref _factory, factory ?? NullLoggerFactory.Instance);
        Interlocked.Increment(ref _version);
    }

    /// <summary>
    /// Set-once: installs <paramref name="factory"/> only while uninitialised. Returns whether it
    /// assigned. Atomic — among concurrent callers exactly one wins, and a factory installed via
    /// <see cref="Set"/> is never overwritten.
    /// </summary>
    internal static bool TryInitialize(ILoggerFactory? factory)
    {
        if (factory is null) return false;
        // CAS against the sentinel instead of check-then-act, so this can never clobber a
        // factory that a concurrent Set/TryInitialize installed after the "uninitialised" check.
        var seen = Interlocked.CompareExchange(ref _factory, factory, NullLoggerFactory.Instance);
        if (!ReferenceEquals(seen, NullLoggerFactory.Instance)) return false;
        Interlocked.Increment(ref _version);
        return true;
    }

    /// <summary>Resets to the no-op factory. Equivalent to <see cref="Set"/> with <see langword="null"/>.</summary>
    internal static void Reset() => Set(null);
}

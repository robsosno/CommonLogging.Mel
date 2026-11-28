namespace Common.Logging;

/// <summary>
/// Logging level constants matching the original Common.Logging 3.x <c>LogLevel</c> enum —
/// same <see cref="FlagsAttribute"/> and same numeric values (powers of two), so values that are
/// cast, stored or read from configuration as integers stay compatible.
/// Values grow from most verbose (<see cref="All"/> = 0) to least verbose (<see cref="Off"/> = 64),
/// so comparison operators work as expected:
/// <c>configuredLevel &lt;= LogLevel.Debug</c> means "Debug or more verbose is enabled".
/// </summary>
[Flags]
public enum LogLevel
{
    /// <summary>Log all messages (most verbose).</summary>
    All   = 0,

    /// <summary>Trace-level messages (finest detail).</summary>
    Trace = 1,

    /// <summary>Debug-level messages.</summary>
    Debug = 2,

    /// <summary>Informational messages.</summary>
    Info  = 4,

    /// <summary>Warning messages.</summary>
    Warn  = 8,

    /// <summary>Error messages.</summary>
    Error = 16,

    /// <summary>Fatal / critical messages.</summary>
    Fatal = 32,

    /// <summary>Disable all logging (least verbose).</summary>
    Off   = 64,
}

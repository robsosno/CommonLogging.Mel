namespace Common.Logging;

/// <summary>
/// Logging level constants matching the original Common.Logging 2.1 <c>LogLevel</c> enum.
/// Values are ordered from most verbose (<see cref="All"/> = 0) to least verbose
/// (<see cref="Off"/> = <see cref="int.MaxValue"/>), so comparison operators
/// work as expected:
/// <c>configuredLevel &lt;= LogLevel.Debug</c> means "Debug or more verbose is enabled".
/// </summary>
public enum LogLevel
{
    /// <summary>Log all messages (most verbose).</summary>
    All   = 0,

    /// <summary>Trace-level messages (finest detail).</summary>
    Trace = 1,

    /// <summary>Debug-level messages.</summary>
    Debug = 2,

    /// <summary>Informational messages.</summary>
    Info  = 3,

    /// <summary>Warning messages.</summary>
    Warn  = 4,

    /// <summary>Error messages.</summary>
    Error = 5,

    /// <summary>Fatal / critical messages.</summary>
    Fatal = 6,

    /// <summary>Disable all logging (least verbose).</summary>
    Off   = int.MaxValue,
}

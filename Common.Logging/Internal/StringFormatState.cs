using System.Collections;
using System.Globalization;

namespace Common.Logging.Internal;

/// <summary>
/// MEL log state for a composite-format message (<c>"{0} … {1}"</c>) as used by the original
/// Common.Logging <c>XxxFormat</c> / callback API. The message is rendered with
/// <see cref="string.Format(IFormatProvider, string, object[])"/> — honouring argument indices,
/// repeated placeholders and the caller's culture, exactly like Common.Logging — while the
/// arguments and the <c>{OriginalFormat}</c> template are still exposed as key/value pairs so
/// structured sinks keep them.
/// </summary>
internal sealed class StringFormatState : IReadOnlyList<KeyValuePair<string, object?>>
{
    private const string OriginalFormatKey = "{OriginalFormat}";

    /// <summary>Formatter delegate handed to <see cref="Microsoft.Extensions.Logging.ILogger.Log{TState}"/>.</summary>
    internal static readonly Func<StringFormatState, Exception?, string> Formatter = static (s, _) => s.ToString();

    private readonly string _format;
    private readonly object[] _args;
    private readonly IFormatProvider _provider;
    private readonly bool _verbatim;
    private string? _message;

    /// <param name="format">Composite format string.</param>
    /// <param name="args">Format arguments (<see langword="null"/> is treated as none).</param>
    /// <param name="provider">Format provider; <see langword="null"/> means the current culture,
    /// captured now so a provider that renders on another thread still uses the caller's culture.</param>
    /// <param name="verbatim">When <see langword="true"/> the format is returned as-is, without
    /// <see cref="string.Format(string, object[])"/> (Common.Logging's behaviour for a callback
    /// invoked with no arguments and no provider).</param>
    internal StringFormatState(string? format, object[]? args, IFormatProvider? provider, bool verbatim = false)
    {
        _format   = format ?? string.Empty;
        _args     = args ?? [];
        _provider = provider ?? CultureInfo.CurrentCulture;
        _verbatim = verbatim;
    }

    public int Count => _args.Length + 1;

    public KeyValuePair<string, object?> this[int index]
    {
        get
        {
            if (index < _args.Length)
                return new KeyValuePair<string, object?>(index.ToString(CultureInfo.InvariantCulture), _args[index]);
            if (index == _args.Length)
                return new KeyValuePair<string, object?>(OriginalFormatKey, _format);
            throw new ArgumentOutOfRangeException(nameof(index));
        }
    }

    public IEnumerator<KeyValuePair<string, object?>> GetEnumerator()
    {
        for (int i = 0; i < Count; i++)
            yield return this[i];
    }

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    /// <summary>The rendered message (computed once, then cached).</summary>
    public override string ToString() => _message ??= Render();

    private string Render()
    {
        if (_verbatim)
            return _format;
        try
        {
            return string.Format(_provider, _format, _args);
        }
        catch (FormatException)
        {
            // A malformed format string must never turn a log call into a crash: fall back to
            // the raw format followed by the arguments so nothing is lost.
            return _args.Length == 0
                ? _format
                : _format + " [" + string.Join(", ", _args.Select(a => a?.ToString() ?? "null")) + "]";
        }
    }

    /// <summary>
    /// Returns <see langword="true"/> when <paramref name="format"/> is a MEL message template, i.e.
    /// contains at least one placeholder whose name is not a number (<c>{OrderId}</c>). Pure
    /// composite formats (<c>{0}</c>, <c>{1:N2}</c>, <c>{0,5}</c>) and strings without placeholders
    /// return <see langword="false"/> and are rendered with <see cref="string.Format(string, object[])"/>.
    /// Escaped braces (<c>{{</c>, <c>}}</c>) are not placeholders.
    /// </summary>
    internal static bool IsNamedTemplate(string? format)
    {
        if (format is null) return false;
        for (int i = 0; i < format.Length; i++)
        {
            if (format[i] != '{') continue;
            if (i + 1 < format.Length && format[i + 1] == '{') { i++; continue; }

            int close = format.IndexOf('}', i + 1);
            if (close < 0) return false;

            int end = close;
            for (int j = i + 1; j < close; j++)
                if (format[j] == ',' || format[j] == ':') { end = j; break; }

            var name = format.Substring(i + 1, end - i - 1).Trim();
            if (name.Length > 0 && !name.All(c => c >= '0' && c <= '9'))
                return true;

            i = close;
        }
        return false;
    }
}

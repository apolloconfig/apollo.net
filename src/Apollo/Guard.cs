using System.Runtime.CompilerServices;

namespace Com.Ctrip.Framework.Apollo;

/// <summary>
///     Methods for guarding against exception throwing values.
/// </summary>
internal static class Guard
{
    /// <summary>Throws an <see cref="ArgumentNullException"/> if <paramref name="argument"/> is null.</summary>
    /// <param name="argument">The reference type argument to validate as non-null.</param>
    /// <param name="paramName">The name of the parameter with which <paramref name="argument"/> corresponds.</param>
    [DebuggerHidden]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static T ThrowIfNull<T>([NotNull] [ValidatedNotNull] this T? argument,
        [CallerArgumentExpression(nameof(argument))] string? paramName = null)
    {
        ArgumentNullException.ThrowIfNull(argument, paramName);

        return argument;
    }

    [AttributeUsage(AttributeTargets.Parameter)]
    private sealed class ValidatedNotNullAttribute : Attribute;

#if NETFRAMEWORK
    extension(ArgumentNullException)
    {
        public static void ThrowIfNull([NotNull] object? argument,
            [CallerArgumentExpression(nameof(argument))] string? paramName = null)
        {
#pragma warning disable RCS1256
            if (argument is null) throw new ArgumentNullException(paramName);
#pragma warning restore RCS1256
        }
    }

    extension(ArgumentException)
    {
        public static void ThrowIfNullOrEmpty([NotNull] string? argument, [CallerArgumentExpression(nameof(argument))] string? paramName = null)
        {
#pragma warning disable RCS1256 // Invalid argument null check
            if (argument is null) throw new ArgumentNullException(paramName);
#pragma warning restore RCS1256 // Invalid argument null check

            if (argument.Length == 0) throw new ArgumentException("The value cannot be an empty string.", paramName);
        }

        public static void ThrowIfNullOrWhiteSpace([NotNull] string? argument, [CallerArgumentExpression(nameof(argument))] string? paramName = null)
        {
#pragma warning disable RCS1256 // Invalid argument null check
            if (argument is null) throw new ArgumentNullException(paramName);
#pragma warning restore RCS1256 // Invalid argument null check

            if (string.IsNullOrWhiteSpace(argument)) throw new ArgumentException("The value cannot be an empty string or composed entirely of whitespace.", paramName);
        }
    }
#endif
}

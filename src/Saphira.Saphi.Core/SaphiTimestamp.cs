using System.Globalization;

namespace Saphira.Saphi.Core;

/// <summary>
/// Every timestamp the Saphi API returns is UTC formatted as <c>yyyy-MM-dd HH:mm:ss</c> without a zone suffix.
/// </summary>
public static class SaphiTimestamp
{
    private const string Format = "yyyy-MM-dd HH:mm:ss";

    public static DateTimeOffset? Parse(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        return DateTimeOffset.TryParseExact(value, Format, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out var parsed)
            ? parsed
            : null;
    }

    public static long? ToUnixSeconds(string? value) => Parse(value)?.ToUnixTimeSeconds();
}

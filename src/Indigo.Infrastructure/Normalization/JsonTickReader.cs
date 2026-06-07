using System.Globalization;
using System.Text.Json;

namespace Indigo.Infrastructure.Normalization;

internal static class JsonTickReader
{
    public static bool TryGetString(JsonElement root, string name, out string value)
    {
        value = string.Empty;

        if (!root.TryGetProperty(name, out var element))
        {
            return false;
        }

        value = element.ValueKind == JsonValueKind.String
            ? element.GetString() ?? string.Empty
            : element.ToString();

        return !string.IsNullOrWhiteSpace(value);
    }

    public static bool TryGetDecimal(JsonElement root, string name, out decimal value)
    {
        value = default;

        if (!root.TryGetProperty(name, out var element))
        {
            return false;
        }

        if (element.ValueKind == JsonValueKind.Number)
        {
            return element.TryGetDecimal(out value);
        }

        return element.ValueKind == JsonValueKind.String
            && decimal.TryParse(
                element.GetString(),
                NumberStyles.Number,
                CultureInfo.InvariantCulture,
                out value);
    }

    public static bool TryGetUnixMilliseconds(JsonElement root, string name, out DateTimeOffset timestamp)
    {
        timestamp = default;

        if (!root.TryGetProperty(name, out var element))
        {
            return false;
        }

        if (element.ValueKind == JsonValueKind.Number && element.TryGetInt64(out var milliseconds))
        {
            timestamp = DateTimeOffset.FromUnixTimeMilliseconds(milliseconds);
            return true;
        }

        return element.ValueKind == JsonValueKind.String
            && long.TryParse(element.GetString(), CultureInfo.InvariantCulture, out milliseconds)
            && TryFromUnixMilliseconds(milliseconds, out timestamp);
    }

    public static bool TryGetUnixMicroseconds(JsonElement root, string name, out DateTimeOffset timestamp)
    {
        timestamp = default;

        if (!root.TryGetProperty(name, out var element))
        {
            return false;
        }

        if (element.ValueKind == JsonValueKind.Number && element.TryGetInt64(out var microseconds))
        {
            timestamp = DateTimeOffset.FromUnixTimeMilliseconds(microseconds / 1000);
            return true;
        }

        return element.ValueKind == JsonValueKind.String
            && long.TryParse(element.GetString(), CultureInfo.InvariantCulture, out microseconds)
            && TryFromUnixMilliseconds(microseconds / 1000, out timestamp);
    }

    public static bool TryGetDateTimeOffset(JsonElement root, string name, out DateTimeOffset timestamp)
    {
        timestamp = default;

        if (!root.TryGetProperty(name, out var element))
        {
            return false;
        }

        if (element.ValueKind == JsonValueKind.String
            && DateTimeOffset.TryParse(
                element.GetString(),
                CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal,
                out timestamp))
        {
            timestamp = timestamp.ToUniversalTime();
            return true;
        }

        return false;
    }

    private static bool TryFromUnixMilliseconds(long milliseconds, out DateTimeOffset timestamp)
    {
        try
        {
            timestamp = DateTimeOffset.FromUnixTimeMilliseconds(milliseconds);
            return true;
        }
        catch (ArgumentOutOfRangeException)
        {
            timestamp = default;
            return false;
        }
    }
}

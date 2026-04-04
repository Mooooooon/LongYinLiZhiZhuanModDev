using System.Globalization;

namespace SectManagerMod;

internal static class PriorityMapCodec
{
    public static Dictionary<int, int> Parse(string? raw)
    {
        Dictionary<int, int> result = new();
        if (string.IsNullOrWhiteSpace(raw))
            return result;

        string[] items = raw.Split('|', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        foreach (string item in items)
        {
            string[] parts = item.Split('=', 2, StringSplitOptions.TrimEntries);
            if (parts.Length != 2)
                continue;

            if (!int.TryParse(parts[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out int id))
                continue;

            if (!int.TryParse(parts[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out int priority))
                continue;

            if (priority != 0)
                result[id] = priority;
        }

        return result;
    }

    public static string Serialize(IReadOnlyDictionary<int, int> values)
    {
        if (values.Count == 0)
            return string.Empty;

        return string.Join(
            "|",
            values
                .Where(static pair => pair.Value != 0)
                .OrderBy(static pair => pair.Key)
                .Select(static pair => pair.Key.ToString(CultureInfo.InvariantCulture) + "=" + pair.Value.ToString(CultureInfo.InvariantCulture)));
    }
}

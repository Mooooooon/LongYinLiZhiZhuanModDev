using System.Globalization;

namespace SectManagerMod;

internal static class IdSetCodec
{
    public static HashSet<int> Parse(string? raw)
    {
        HashSet<int> result = new();
        if (string.IsNullOrWhiteSpace(raw))
            return result;

        string[] items = raw.Split('|', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        foreach (string item in items)
        {
            if (int.TryParse(item, NumberStyles.Integer, CultureInfo.InvariantCulture, out int id))
                result.Add(id);
        }

        return result;
    }

    public static string Serialize(IEnumerable<int> ids)
    {
        return string.Join(
            "|",
            ids.OrderBy(static id => id)
               .Select(static id => id.ToString(CultureInfo.InvariantCulture)));
    }
}

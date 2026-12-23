using System.Globalization;
using System.Text;

namespace ECommerce.Core.Text;

/// <summary>Единый формат строки объекта: <c>Kind{key=value, key=value}</c>.</summary>
public static class EntityText
{
    public static string Format(string kind, params (string Key, object Value)[] fields)
    {
        var body = string.Join(", ", fields.Select(field =>
            $"{field.Key}={Escape(Convert.ToString(field.Value, CultureInfo.InvariantCulture) ?? string.Empty)}"));

        return $"{kind}{{{body}}}";
    }

    public static bool TryRead(string? text, string kind, out Dictionary<string, string> fields)
    {
        fields = [];
        if (text is null || !text.StartsWith(kind + "{", StringComparison.Ordinal) || !text.EndsWith('}'))
        {
            return false;
        }

        var body = text[(kind.Length + 1)..^1];
        var token = new StringBuilder();
        string? key = null;

        for (var index = 0; index <= body.Length; index++)
        {
            if (index == body.Length || body[index] == ',')
            {
                if (key is null || !fields.TryAdd(key, token.ToString()))
                {
                    return false;
                }

                key = null;
                token.Clear();
            }
            else if (body[index] == '\\' && index + 1 < body.Length)
            {
                token.Append(body[++index]);
            }
            else if (body[index] == '=' && key is null)
            {
                key = token.ToString().Trim();
                token.Clear();
            }
            else
            {
                token.Append(body[index]);
            }
        }

        return true;
    }

    private static string Escape(string value) => value
        .Replace("\\", "\\\\")
        .Replace(",", "\\,")
        .Replace('\r', ' ')
        .Replace('\n', ' ');
}

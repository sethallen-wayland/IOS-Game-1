using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace Meridian.Core;

/// Reading and writing matches as JSON in the same shape the TypeScript game uses.
public static class Json
{
    public static readonly JsonSerializerOptions Options = new()
    {
        IncludeFields = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        NumberHandling = JsonNumberHandling.AllowReadingFromString,
    };
    public static string Text<T>(T value) => JsonSerializer.Serialize(value, Options);
    public static T Parse<T>(string text) => JsonSerializer.Deserialize<T>(text, Options) ?? throw new InvalidDataException("Empty JSON");

    /// A canonical text of any value, for comparing a C# match with a TypeScript one: object keys sorted,
    /// null and false members left out, whole numbers printed plainly and fractions as their exact bits.
    /// tests/trace.test.ts writes the same form.
    public static string Canon<T>(T value)
    {
        var sb = new StringBuilder(1 << 16);
        using var doc = JsonSerializer.SerializeToDocument(value, Options);
        Canon(doc.RootElement, sb);
        return sb.ToString();
    }
    public static string Canon(JsonElement e) { var sb = new StringBuilder(); Canon(e, sb); return sb.ToString(); }
    static void Canon(JsonElement e, StringBuilder sb)
    {
        switch (e.ValueKind)
        {
            case JsonValueKind.Object:
                sb.Append('{');
                var props = e.EnumerateObject().Where(p => p.Value.ValueKind != JsonValueKind.Null && p.Value.ValueKind != JsonValueKind.False).ToList();
                props.Sort((a, b) => string.CompareOrdinal(a.Name, b.Name));
                for (int i = 0; i < props.Count; i++)
                {
                    if (i > 0) sb.Append(',');
                    sb.Append(props[i].Name).Append(':');
                    Canon(props[i].Value, sb);
                }
                sb.Append('}');
                break;
            case JsonValueKind.Array:
                sb.Append('[');
                bool first = true;
                foreach (var x in e.EnumerateArray()) { if (!first) sb.Append(','); first = false; Canon(x, sb); }
                sb.Append(']');
                break;
            case JsonValueKind.Number:
                double d = e.GetDouble();
                if (d == Math.Floor(d) && Math.Abs(d) < 9e15) sb.Append(((long)d).ToString(CultureInfo.InvariantCulture));
                else sb.Append('#').Append(BitConverter.DoubleToInt64Bits(d).ToString("x16", CultureInfo.InvariantCulture));
                break;
            case JsonValueKind.String: sb.Append('"').Append(e.GetString()).Append('"'); break;
            case JsonValueKind.True: sb.Append("true"); break;
            case JsonValueKind.False: sb.Append("false"); break;
            default: sb.Append("null"); break;
        }
    }
    /// 32-bit FNV-1a over UTF-16 code units, as 8 hex digits.
    public static string Hash(string text)
    {
        uint h = 2166136261;
        foreach (char c in text) { h ^= c; h = unchecked(h * 16777619); }
        return h.ToString("x8", CultureInfo.InvariantCulture);
    }
}

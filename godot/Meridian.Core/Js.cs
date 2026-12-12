// Helpers that reproduce JavaScript behaviour the rules rely on, so the C# rules give the same results as the TypeScript.
using System.Collections;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;

namespace Meridian.Core;

public static class Js
{
    /// Math.round: halves round up (towards +infinity), unlike Math.Round.
    public static double Round(double x) => Math.Floor(x + 0.5);
    public static int RoundI(double x) => (int)Math.Floor(x + 0.5);
    public static int FloorI(double x) => (int)Math.Floor(x);
    public static int CeilI(double x) => (int)Math.Ceiling(x);
    /// Math.imul.
    public static int Imul(int a, int b) => unchecked(a * b);
    /// JavaScript % on numbers (sign follows the dividend); same as C# % on doubles and ints.
    /// Number to text as JavaScript prints it in template strings.
    public static string Str(double x)
    {
        if (double.IsNaN(x)) return "NaN";
        if (x == Math.Floor(x) && Math.Abs(x) < 1e21) return ((long)x).ToString(CultureInfo.InvariantCulture);
        return x.ToString("R", CultureInfo.InvariantCulture);
    }
    /// Array.prototype.sort with a comparator: stable, and the comparator may return fractions.
    public static void Sort<T>(List<T> list, Func<T, T, double> cmp)
    {
        if (list.Count < 2) return;
        var a = list.ToArray();
        var b = new T[a.Length];
        MergeSort(a, b, 0, a.Length, cmp);
        for (int i = 0; i < a.Length; i++) list[i] = a[i];
    }
    static void MergeSort<T>(T[] a, T[] b, int lo, int hi, Func<T, T, double> cmp)
    {
        if (hi - lo < 2) return;
        int mid = (lo + hi) / 2;
        MergeSort(a, b, lo, mid, cmp);
        MergeSort(a, b, mid, hi, cmp);
        int i = lo, j = mid, k = lo;
        while (i < mid && j < hi) b[k++] = cmp(a[j], a[i]) < 0 ? a[j++] : a[i++];
        while (i < mid) b[k++] = a[i++];
        while (j < hi) b[k++] = a[j++];
        Array.Copy(b, lo, a, lo, hi - lo);
    }
    /// [...list].sort(cmp)
    public static List<T> Sorted<T>(IEnumerable<T> items, Func<T, T, double> cmp)
    {
        var l = items.ToList();
        Sort(l, cmp);
        return l;
    }
    /// Array.prototype.sort() with no comparator on strings: by UTF-16 code units.
    public static void SortStrings(List<string> list) => Sort(list, (x, y) => string.CompareOrdinal(x, y));
    /// Array.prototype.splice(start, count): removes and returns.
    public static List<T> Splice<T>(List<T> list, int start, int count)
    {
        if (start < 0) start = Math.Max(0, list.Count + start);
        if (start > list.Count) start = list.Count;
        count = Math.Max(0, Math.Min(count, list.Count - start));
        var removed = list.GetRange(start, count);
        list.RemoveRange(start, count);
        return removed;
    }
    /// Array.prototype.slice(start, end) with negative indexes.
    public static List<T> Slice<T>(List<T> list, int start = 0, int? end = null)
    {
        int n = list.Count;
        int s = start < 0 ? Math.Max(0, n + start) : Math.Min(start, n);
        int e = end is null ? n : end.Value < 0 ? Math.Max(0, n + end.Value) : Math.Min(end.Value, n);
        return e > s ? list.GetRange(s, e - s) : new List<T>();
    }
    /// Deep copy by way of JSON, as structuredClone / JSON.parse(JSON.stringify(x)) would.
    public static T Clone<T>(T value) => Json.Parse<T>(Json.Text(value));
}

/// A string-keyed record that keeps the order keys were first added, as a JavaScript object does
/// (for keys that are not whole numbers). Reading a missing key through TryGetValue/Get gives the default.
public class JsMap<V> : IDictionary<string, V>
{
    readonly List<string> order = new();
    readonly Dictionary<string, V> map = new();

    public V this[string key]
    {
        get => map[key];
        set { if (!map.ContainsKey(key)) order.Add(key); map[key] = value; }
    }
    /// obj[key] ?? fallback
    public V Get(string key, V fallback) => map.TryGetValue(key, out var v) ? v : fallback;
    public ICollection<string> Keys => order.ToList();
    public ICollection<V> Values => order.Select(k => map[k]).ToList();
    public int Count => order.Count;
    public bool IsReadOnly => false;
    public void Add(string key, V value) { map.Add(key, value); order.Add(key); }
    public void Add(KeyValuePair<string, V> item) => Add(item.Key, item.Value);
    public void Clear() { order.Clear(); map.Clear(); }
    public bool Contains(KeyValuePair<string, V> item) => map.TryGetValue(item.Key, out var v) && EqualityComparer<V>.Default.Equals(v, item.Value);
    public bool ContainsKey(string key) => map.ContainsKey(key);
    public void CopyTo(KeyValuePair<string, V>[] array, int arrayIndex) { foreach (var kv in this) array[arrayIndex++] = kv; }
    /// delete obj[key]
    public bool Remove(string key) { if (!map.Remove(key)) return false; order.Remove(key); return true; }
    public bool Remove(KeyValuePair<string, V> item) => Contains(item) && Remove(item.Key);
    public bool TryGetValue(string key, [MaybeNullWhen(false)] out V value) => map.TryGetValue(key, out value);
    /// Iterates a snapshot, so entries may be removed while looping, as in JavaScript.
    public IEnumerator<KeyValuePair<string, V>> GetEnumerator() => order.ToList().Select(k => new KeyValuePair<string, V>(k, map[k])).GetEnumerator();
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}

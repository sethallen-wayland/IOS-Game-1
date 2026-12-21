// Tooltips that hold other tooltips. A control given a rich tip (RichTips.Attach) shows it after a short hover, as an ordinary
// tooltip would; the game's words in it (names of units, buildings, techs, and the rules' ideas such as loyalty or dread) are
// underlined. Once the tip has been up a second, or at once while Alt is held, it locks: it stays while the pointer moves onto it,
// and hovering an underlined word opens that word's own tip beside it, which locks in turn, and so on. Clicking a word opens its
// page in the encyclopedia. Nothing needs a key: Alt only hurries the lock.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Godot;

namespace Meridian.Game;

public static class RichTips
{
    /// The meta key under which a control keeps the builder of its rich tip.
    const string META = "rich_tip";
    static readonly Dictionary<ulong, Func<Control>> builders = new();

    /// Gives a control a rich tip, built when it is shown. The control's ordinary tooltip is taken away so that only one shows.
    public static TC Attach<TC>(TC c, Func<Control> build) where TC : Control
    {
        builders[c.GetInstanceId()] = build;
        c.SetMeta(META, true);
        c.TooltipText = "";
        if (c.MouseFilter == Control.MouseFilterEnum.Ignore) c.MouseFilter = Control.MouseFilterEnum.Pass;
        return c;
    }
    /// A rich tip of plain text: a first line in bold, the rest as paragraphs (lines split on "\n").
    public static TC Attach<TC>(TC c, string text) where TC : Control => Attach(c, () => Plain(text));
    static bool IsInstanceValid(GodotObject o) => GodotObject.IsInstanceValid(o);
    /// Forgets the tips of controls that are gone (panels are built afresh often).
    public static void Prune() { foreach (var id in builders.Keys.ToList()) if (GodotObject.InstanceFromId(id) == null) builders.Remove(id); }
    /// The builder of a control's rich tip, if it has one.
    public static Func<Control>? BuilderOf(Control c) => c.HasMeta(META) && builders.TryGetValue(c.GetInstanceId(), out var b) ? b : null;

    // ---------- what goes in a tip ----------
    /// Text with the game's words made into links: brackets are escaped, and the first mention of each word is underlined.
    /// `self`: the entry whose own page or tip this is, which does not link to itself.
    public static string Link(string plain, string? self = null)
    {
        var sb = new StringBuilder();
        var used = new HashSet<string>();
        if (self != null) used.Add(self);
        var keys = Pedia.Keywords;
        int i = 0;
        while (i < plain.Length)
        {
            char ch = plain[i];
            bool start = i == 0 || !char.IsLetterOrDigit(plain[i - 1]);
            (string word, string id)? hit = null; int len = 0;
            if (start && char.IsLetter(ch) && keys.TryGetValue(char.ToLowerInvariant(ch), out var list))
                foreach (var k in list)
                {
                    if (i + k.word.Length > plain.Length) continue;
                    if (string.Compare(plain, i, k.word, 0, k.word.Length, k.exact ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase) != 0) continue;
                    int end = i + k.word.Length;
                    if (end < plain.Length && plain[end] == 's' && (end + 1 >= plain.Length || !char.IsLetterOrDigit(plain[end + 1]))) end++;
                    if (end < plain.Length && char.IsLetterOrDigit(plain[end])) continue;
                    if (used.Contains(k.id)) { hit = null; len = end - i; break; }
                    hit = (k.word, k.id); len = end - i; break;
                }
            if (hit != null)
            {
                used.Add(hit.Value.id);
                sb.Append($"[url={hit.Value.id}][color=#{Ui.Lit.ToHtml(false)}]").Append(Esc(plain.Substring(i, len))).Append("[/color][/url]");
                i += len;
            }
            else if (len > 0) { sb.Append(Esc(plain.Substring(i, len))); i += len; }
            else { sb.Append(ch == '[' ? "[lb]" : ch.ToString()); i++; }
        }
        return sb.ToString();
    }
    public static string Esc(string s) => s.Replace("[", "[lb]");
    /// A paragraph of text with the game's words linked, as wide as it is given (or `width` units).
    public static RichTextLabel Para(string plain, double size = 13, Color? color = null, int weight = 400, string? self = null, float width = 0, bool linked = true)
    {
        var l = new RichTextLabel
        {
            BbcodeEnabled = true, FitContent = true, ScrollActive = false, MouseFilter = Control.MouseFilterEnum.Ignore, MetaUnderlined = true,
            AutowrapMode = TextServer.AutowrapMode.WordSmart, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, SelectionEnabled = false,
        };
        l.AddThemeFontOverride("normal_font", Ui.Font(weight)); l.AddThemeFontOverride("bold_font", Ui.Font(700));
        l.AddThemeFontSizeOverride("normal_font_size", Ui.Fs(size)); l.AddThemeFontSizeOverride("bold_font_size", Ui.Fs(size));
        l.AddThemeColorOverride("default_color", color ?? Ui.Ink);
        l.AddThemeConstantOverride("line_separation", 2);
        l.Text = linked ? Link(plain, self) : Esc(plain);
        l.CustomMinimumSize = new Vector2(width > 0 ? width : Ui.Px(60), 0);
        return l;
    }
    /// How wide a line of text is in a tip's letters.
    public static float Measure(string text, double size = 13, int weight = 400) => Ui.Font(weight).GetStringSize(text, HorizontalAlignment.Left, -1, Ui.Fs(size)).X;
    /// A tip's usual width for its longest line: as wide as the text, up to `max` units.
    public static float WidthFor(IEnumerable<string> lines, double size = 13, float max = 0)
    {
        if (max <= 0) max = Ui.Px(400);
        float w = lines.Select((l) => Measure(l, size)).DefaultIfEmpty(0).Max() + Ui.Px(6);
        return Math.Clamp(w, Ui.Px(120), max);
    }
    /// A plain tip: the first line as a heading, the rest as paragraphs.
    public static Control Plain(string text)
    {
        var parts = text.Split('\n');
        float w = WidthFor(parts);
        var col = Ui.Col(3);
        for (int k = 0; k < parts.Length; k++) col.AddChild(Para(parts[k].Trim(), 13, k == 0 ? Ui.Lit : Ui.Ink, k == 0 ? 700 : 400, null, w));
        return col;
    }
    /// Lines of a breakdown: a label at the left (linked) and its amount at the right, then a rule and the total.
    public static Control Lines(IEnumerable<(string label, double n)> lines, string? totalLabel, double? total, Func<double, string> fmt, float width)
    {
        var col = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore, CustomMinimumSize = new Vector2(width, 0) };
        col.AddThemeConstantOverride("separation", Ui.Px(1));
        void row(string label, string value, Color ink, int weight)
        {
            var l = Para(label, 12.5, weight == 700 ? Ui.Ink : Ui.Ink2, weight, null, width - Ui.Px(64));
            var v = Ui.Text(value, 12.5, ink, 700, false, false); v.HorizontalAlignment = HorizontalAlignment.Right; v.CustomMinimumSize = new Vector2(Ui.Px(52), 0);
            v.SizeFlagsVertical = Control.SizeFlags.ShrinkBegin;
            var r = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
            r.AddThemeConstantOverride("separation", Ui.Px(8));
            r.AddChild(l); r.AddChild(v);
            col.AddChild(r);
        }
        foreach (var (label, n) in lines) row(label, fmt(n), n < 0 ? Ui.Warn : Ui.Ink, 400);
        if (totalLabel != null && total != null)
        {
            col.AddChild(Ui.Rule());
            row(totalLabel, fmt(total.Value), total < 0 ? Ui.Warn : Ui.Good, 700);
        }
        return col;
    }
}

/// The layer the rich tips float on, over every panel of the match. One per match screen.
public partial class RichTipLayer : CanvasLayer
{
    /// The tips up now, from the first (over a control) to the deepest (over a word in the tip before it).
    sealed class Level
    {
        public Control? Source;              // level 0 over a control
        public RichTextLabel? SourceLabel;   // level 0 over a word outside any tip (the encyclopedia), or a word in the tip before
        public string? Meta;                 // the word's entry
        public PanelContainer Panel = null!;
        public double Shown, LastOk;
        public bool Locked;
        public string? HoverMeta; public RichTextLabel? HoverLabel; public double HoverSince;
    }
    readonly List<Level> stack = new();
    readonly Control root;
    /// What opens an entry of the encyclopedia (a word clicked).
    public Action<string>? OpenEntry;
    /// The word hovered outside any tip, and since when.
    RichTextLabel? baseLabel; string? baseMeta; double baseSince;
    Control? pendingSource; double pendingSince;
    double lastClosed = -1e9;
    public static RichTipLayer? Cur { get; private set; }

    const double DELAY = 500, QUICK = 120, LOCK = 1000, WORD = 350, GRACE = 350;

    public RichTipLayer()
    {
        Layer = 60;
        root = new Control { Name = "richtips", MouseFilter = Control.MouseFilterEnum.Ignore };
        root.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        root.Theme = Ui.MakeTheme();
        AddChild(root);
        Cur = this;
    }
    public override void _ExitTree() { if (Cur == this) Cur = null; }
    static double Now => MapView.Now;

    /// Makes a label outside the tips (an encyclopedia page) open tips over its words.
    public void Hook(RichTextLabel l)
    {
        if (l.MouseFilter == Control.MouseFilterEnum.Ignore) l.MouseFilter = Control.MouseFilterEnum.Pass;
        l.MetaHoverStarted += (m) => { baseLabel = l; baseMeta = m.AsString(); baseSince = Now; };
        l.MetaHoverEnded += (m) => { if (baseLabel == l && baseMeta == m.AsString()) { baseLabel = null; baseMeta = null; } };
        l.MetaClicked += (m) => { CloseAll(); OpenEntry?.Invoke(m.AsString()); };
    }

    public override void _Process(double delta)
    {
        try { Step(); } catch (Exception e) { GD.PrintErr($"rich tips: {e.Message}"); CloseAll(); }
    }
    double pruneAt;
    void Step()
    {
        double now = Now;
        if (now > pruneAt) { pruneAt = now + 5000; RichTips.Prune(); }
        var vp = root.GetViewport();
        if (vp == null) return;
        Vector2 mouse = vp.GetMousePosition();
        bool alt = Input.IsKeyPressed(Key.Alt);
        // the deepest locked tip the pointer is over
        int inside = -1;
        for (int i = 0; i < stack.Count; i++) if (stack[i].Locked && stack[i].Panel.GetGlobalRect().Grow(2).HasPoint(mouse)) inside = i;
        var hovered = inside >= 0 ? null : vp.GuiGetHoveredControl();
        Control? src = null;
        for (var c = hovered; c != null; c = c.GetParent() as Control) if (RichTips.BuilderOf(c) != null) { src = c; break; }
        // which tips still have a reason to stay
        int keep = inside;
        for (int i = keep + 1; i < stack.Count; i++)
        {
            var lv = stack[i];
            bool ok = i == 0
                ? lv.Source != null ? GodotObject.IsInstanceValid(lv.Source) && lv.Source.IsVisibleInTree() && lv.Source.GetGlobalRect().HasPoint(mouse) && (src == null || src == lv.Source)
                    : lv.SourceLabel != null && baseLabel == lv.SourceLabel && baseMeta == lv.Meta
                : stack[i - 1].HoverMeta == lv.Meta && stack[i - 1].Panel.GetGlobalRect().HasPoint(mouse);
            if (!ok) break;
            keep = i;
        }
        for (int i = 0; i <= keep && i < stack.Count; i++) stack[i].LastOk = now;
        for (int i = stack.Count - 1; i > keep; i--)
        {
            var lv = stack[i];
            bool switching = i == 0 && src != null && src != lv.Source;
            if (lv.Locked && !switching && now - lv.LastOk < GRACE) break;
            Close(i);
        }
        // each tip as small as what it holds (its paragraphs settle their height once laid out at their width), and on screen
        var view = root.GetViewportRect().Size;
        foreach (var lv in stack)
        {
            var want = lv.Panel.GetCombinedMinimumSize();
            if (lv.Panel.Size != want) lv.Panel.Size = want;
            var p = lv.Panel.Position;
            if (p.Y + want.Y > view.Y - 4) lv.Panel.Position = new Vector2(p.X, Math.Max(4, view.Y - want.Y - 4));
        }
        // locking
        foreach (var lv in stack) if (!lv.Locked && (now - lv.Shown >= LOCK || alt)) Lock(lv);
        // opening
        if (stack.Count == 0)
        {
            if (src != null)
            {
                if (pendingSource != src) { pendingSource = src; pendingSince = now; }
                if (now - pendingSince >= (now - lastClosed < 300 ? QUICK : DELAY)) Open(src, null, null, mouse);
            }
            else
            {
                pendingSource = null;
                if (baseLabel != null && baseMeta != null && GodotObject.IsInstanceValid(baseLabel) && now - baseSince >= WORD) Open(null, baseLabel, baseMeta, mouse);
            }
        }
        else
        {
            var top = stack[^1];
            if (top.Locked && top.HoverMeta != null && now - top.HoverSince >= WORD && top.Panel.GetGlobalRect().HasPoint(mouse)) Open(null, top.HoverLabel, top.HoverMeta, mouse);
        }
    }

    void Open(Control? source, RichTextLabel? label, string? meta, Vector2 at)
    {
        Control? body = null;
        if (source != null) body = RichTips.BuilderOf(source)?.Invoke();
        else if (meta != null) body = Pedia.TipFor(meta);
        if (body == null) return;
        var lv = new Level { Source = source, SourceLabel = label, Meta = meta, Shown = Now, LastOk = Now };
        lv.Panel = new PanelContainer { Name = $"richtip-{stack.Count}", MouseFilter = Control.MouseFilterEnum.Ignore };
        lv.Panel.AddThemeStyleboxOverride("panel", Ui.Frame("well", Ui.Well, Ui.Trim, 8, 1, 10, 7, 8));
        lv.Panel.AddChild(body);
        root.AddChild(lv.Panel);
        stack.Add(lv);
        foreach (var l in Labels(lv.Panel))
        {
            l.MetaHoverStarted += (m) => { lv.HoverMeta = m.AsString(); lv.HoverLabel = l; lv.HoverSince = Now; };
            l.MetaHoverEnded += (m) => { if (lv.HoverMeta == m.AsString()) lv.HoverMeta = null; };
            l.MetaClicked += (m) => { string id = m.AsString(); CloseAll(); OpenEntry?.Invoke(id); };
        }
        if (stack.Count > 1)
        {
            // a word's tip stands beside the tip it came from, at the height of the word, so as not to hide it
            var parent = stack[^2].Panel.GetGlobalRect();
            var size = lv.Panel.GetCombinedMinimumSize();
            float vw = root.GetViewportRect().Size.X;
            float x = parent.End.X + Ui.Px(6);
            if (x + size.X > vw - 4) x = Math.Max(4, parent.Position.X - size.X - Ui.Px(6));
            Place(lv, new Vector2(x - Ui.Px(14), at.Y - Ui.Px(20) - Ui.Px(8)));
        }
        else Place(lv, at);
        pendingSource = null;
    }
    static IEnumerable<RichTextLabel> Labels(Node n) => n.FindChildren("*", "RichTextLabel", true, false).OfType<RichTextLabel>();
    void Place(Level lv, Vector2 at)
    {
        var size = lv.Panel.GetCombinedMinimumSize();
        lv.Panel.Size = size;
        var view = root.GetViewportRect().Size;
        float x = at.X + Ui.Px(14), y = at.Y + Ui.Px(20);
        if (x + size.X > view.X - 4) x = Math.Max(4, at.X - size.X - Ui.Px(10));
        if (y + size.Y > view.Y - 4) y = Math.Max(4, view.Y - size.Y - 4);
        x = Math.Clamp(x, 4, Math.Max(4, view.X - size.X - 4)); y = Math.Max(4, y);
        lv.Panel.Position = new Vector2(x, y).Round();
    }
    void Lock(Level lv)
    {
        lv.Locked = true;
        lv.Panel.MouseFilter = Control.MouseFilterEnum.Stop;
        lv.Panel.AddThemeStyleboxOverride("panel", Ui.Frame("well", Ui.Well, Ui.Lit, 8, 2, 10, 7, 8));
        foreach (var l in Labels(lv.Panel)) l.MouseFilter = Control.MouseFilterEnum.Stop;
    }
    void Close(int i)
    {
        while (stack.Count > i) { var lv = stack[^1]; stack.RemoveAt(stack.Count - 1); lv.Panel.QueueFree(); }
        lastClosed = Now;
    }
    public void CloseAll() { if (stack.Count > 0) Close(0); pendingSource = null; }

    // ---------- for tests ----------
    /// Opens the tip of a control by its name at once, locked, as if hovered past a second.
    public string ForceOpen(Control c)
    {
        CloseAll();
        if (RichTips.BuilderOf(c) == null) return "NO RICH TIP";
        var r = c.GetGlobalRect();
        Open(c, null, null, r.Position + r.Size / 2);
        if (stack.Count == 0) return "NOT OPENED";
        Lock(stack[0]);
        stack[0].LastOk = double.MaxValue / 2;
        return Describe();
    }
    /// Opens the tip of a word in the deepest tip up now (the first linked word, or the one with this entry id).
    public string ForceWord(string? id)
    {
        if (stack.Count == 0) return "NO TIP UP";
        var top = stack[^1];
        var links = Labels(top.Panel).SelectMany((l) => Links(l.Text).Select((m) => (l, m))).ToList();
        if (links.Count == 0) return "NO WORDS";
        var pick = id == null || id == "" ? links[0] : links.FirstOrDefault((x) => x.m == id);
        if (pick.l == null) return $"NO WORD {id}; words: {string.Join(" ", links.Select((x) => x.m))}";
        var r = top.Panel.GetGlobalRect();
        Open(null, pick.l, pick.m, r.Position + new Vector2(r.Size.X * 0.6f, Ui.Px(12)));
        var lv = stack[^1];
        Lock(lv); lv.LastOk = double.MaxValue / 2; top.LastOk = double.MaxValue / 2;
        top.HoverMeta = pick.m; top.HoverLabel = pick.l;
        return Describe();
    }
    /// The entries linked in a label's text.
    public static List<string> Links(string bbcode)
    {
        var res = new List<string>();
        int i = 0;
        while ((i = bbcode.IndexOf("[url=", i, StringComparison.Ordinal)) >= 0)
        {
            int e = bbcode.IndexOf(']', i);
            if (e < 0) break;
            res.Add(bbcode.Substring(i + 5, e - i - 5));
            i = e;
        }
        return res;
    }
    /// Every tip up now, its words and its links, one tip a line.
    public string Describe() => stack.Count == 0 ? "no tips" : string.Join(" || ", stack.Select((lv, k) =>
        $"tip {k}{(lv.Locked ? " (locked)" : "")}: " + string.Join(" / ", lv.Panel.FindChildren("*", "", true, false).Select((c) => c is RichTextLabel r ? r.GetParsedText() : c is Label l ? l.Text : "").Where((t) => t != ""))
        + $" [links: {string.Join(" ", Labels(lv.Panel).SelectMany((l) => Links(l.Text)).Distinct())}]"));
    public int Depth => stack.Count;
    /// Holds every tip up for pictures.
    public void Hold() { foreach (var lv in stack) lv.LastOk = double.MaxValue / 2; }
}

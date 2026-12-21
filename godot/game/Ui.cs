// Shared look and small widgets of the interface: the colours of src/ui/style.css and stand-ins for its classes
// (button.act, button.option, .tag, .tip, .panel ...), built from Godot controls in code.
using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Meridian.Game;

public static class Ui
{
    // ---- the palette ----
    // Worked out by Apply() from the theme in use (Theme.cs) and the world's mood; controls read these when they are built.
    public static Color Paper, Paper2, Card, Card2, Ink, Ink2, Line, Edge, Trim, Lit, Accent, Gold;
    public static Color LitInk, AccentInk, Good, Warn, Todo, Light, LightInk;
    /// The face of an ordinary button, the ground of panels and of the top bar.
    public static Color Face, FaceHover, FaceDown, PanelBg, BarBg;
    /// The glow at the top of the menu pages, and the primary button.
    public static Color Glow, Primary, PrimaryHover, PrimaryDown, PrimaryEdge;
    /// A ground a little darker than the panel: wells, tracks of bars, tooltips.
    public static Color Well;
    /// The theme in use: the race's while its match is on screen, the neutral one on the menus.
    public static UiTheme Cur { get; private set; } = UiTheme.Neutral;
    /// The theme as it is worn: Cur, or Cur in the grim dress while the world has the Grim mood (GrimUi).
    public static UiTheme Look => GrimUi.On ? GrimUi.Tone(Cur, GrimUi.Cur) : Cur;
    /// The grim dress is on (GrimUi): frames are drawn by GrimFrame, letters are Cinzel and Alegreya Sans.
    public static bool Grim => GrimUi.On;
    static Ui() { Apply(); }
    /// Wears the theme of a race (null: the neutral one). Controls built afterwards have its colours and shapes.
    public static void UseTheme(string? race) { var t = UiTheme.For(race); if (t == Cur) return; Cur = t; Apply(); }
    /// The interface's share of the world's mood: a slight shade over the theme's grounds. Text keeps its contrast.
    public static void ApplyMood(Mood m) => Apply();
    static void Apply(Mood? mood = null)
    {
        var m = mood ?? Mood.Cur; var t = GrimUi.IsGrim(m) ? GrimUi.Tone(Cur, Dress.For(m)) : Cur;
        Color shade(Color c, float k = 1)
        {
            if (m.UiShadeAmount <= 0) return c;
            float g = c.R * 0.3f + c.G * 0.59f + c.B * 0.11f, q = m.UiGrey * k;
            return new Color(c.R + (g - c.R) * q, c.G + (g - c.G) * q, c.B + (g - c.B) * q).Lerp(m.UiShade, m.UiShadeAmount * k);
        }
        Color lift(Color c, float by) => UiTheme.Lifted(c, by * t.Lift);
        var b = shade(t.Base);
        Paper2 = b; Paper = lift(b, 0.03f); BarBg = lift(b, 0.035f); PanelBg = lift(b, 0.045f); Well = b.Darkened(0.25f);
        Card = lift(b, 0.085f); Face = lift(b, 0.115f); Card2 = lift(b, 0.15f); FaceHover = lift(b, 0.17f); FaceDown = lift(b, 0.06f);
        Line = lift(b, 0.21f); Edge = b.Darkened(0.6f); Glow = lift(b, 0.13f);
        Ink = UiTheme.Legible(t.Ink, 7, Card2, FaceHover);
        Ink2 = UiTheme.Legible(t.Ink.Lerp(b, 0.34f), 4.6, Card2, FaceHover);
        Lit = UiTheme.Legible(shade(t.Accent, 0.5f), 4.6, Card2, FaceHover); Gold = Lit;
        LitInk = UiTheme.Legible(b.Darkened(0.35f), 5, Lit, Lit.Lightened(0.12f).Darkened(0.02f));
        Trim = UiTheme.Legible(shade(t.Trim, 0.5f), 4.6, PanelBg, Card);
        // the primary colour gives way until pale text stands on it, and on its lighter hover, at 4.6 to 1
        Primary = shade(t.Primary, 0.5f);
        var pale = new Color("#fff6e8");
        for (int k = 0; k < 20 && UiTheme.Contrast(pale, Primary.Lightened(0.07f)) < 4.6; k++) Primary = Primary.Darkened(0.04f);
        AccentInk = pale; PrimaryHover = Primary.Lightened(0.07f);
        PrimaryDown = Primary.Darkened(0.18f); PrimaryEdge = Primary.Darkened(0.5f);
        Accent = UiTheme.Legible(Primary.Lightened(0.25f), 4.6, Paper, PanelBg);
        Good = UiTheme.Legible(new Color("#8cc46a"), 4.6, Card2, FaceHover);
        Warn = UiTheme.Legible(new Color("#f08a6e"), 4.6, Card2, FaceHover);
        Todo = UiTheme.Legible(new Color("#e2b64a"), 4.6, Card2, FaceHover);
        Light = t.Ink; LightInk = UiTheme.Legible(b, 7, Light, Light.Darkened(0.12f));
    }
    /// How the theme in use reads: the contrast of each kind of text against the lightest ground it is written on. For tests.
    public static string ContrastReport(string? mood = null)
    {
        double c(Color a, Color g) => Math.Round(UiTheme.Contrast(a, g), 2);
        // the schools' colours as the spell tree writes them: on the frame behind the tree, and on the lightest card
        double schools = SCHOOL.Values.Min((k) => Math.Min(UiTheme.Contrast(UiTheme.Legible(k, 4.6, Paper2), Paper2), UiTheme.Contrast(UiTheme.Legible(k, 4.6, Card2), Card2)));
        return $"{Cur.Id}/{mood ?? Mood.Cur.Id}: schools {Math.Round(schools, 2)}; ink {c(Ink, Card2)} on card, {c(Ink, FaceHover)} on hover; quiet {c(Ink2, Card2)} / {c(Ink2, FaceHover)}; heading {c(Trim, Card)}; title {c(Lit, Card2)}; on-accent {c(LitInk, Lit)}; on-primary {c(AccentInk, Primary)} / {c(AccentInk, PrimaryHover)}; good {c(Good, Card2)}; warn {c(Warn, Card2)}; todo {c(Todo, Card2)}; light {c(LightInk, Light)}";
    }

    /// The same for every theme under every mood, one line each, and the lowest figure of all. The theme in use is put back afterwards.
    public static string ContrastAll()
    {
        var was = Cur; var lines = new List<string>(); double worst = 99; string where = "";
        foreach (var t in new[] { UiTheme.Neutral }.Concat(UiTheme.Races.Values))
            foreach (var m in Mood.All)
            {
                Cur = t; Apply(m);
                string line = ContrastReport(m.Id); lines.Add(line);
                foreach (System.Text.RegularExpressions.Match x in System.Text.RegularExpressions.Regex.Matches(line.Substring(line.IndexOf(':')), @"\d+(\.\d+)?"))
                { double v = double.Parse(x.Value, System.Globalization.CultureInfo.InvariantCulture); if (v < worst) { worst = v; where = $"{t.Id}/{m.Id}"; } }
            }
        Cur = was; Apply();
        lines.Add($"lowest contrast of any text in any theme and mood: {worst} ({where})");
        return string.Join("\n", lines);
    }

    public static Color C(string css) => Canvas2D.ParseColor(css);
    /// The colours of the four schools of magic, before they are made to read on a ground (UiTheme.Legible).
    public static readonly Dictionary<string, Color> SCHOOL = new() { ["life"] = new("#8cc46a"), ["flame"] = new("#f0914a"), ["sight"] = new("#62b6ea"), ["shadow"] = new("#b684ea") };
    public static Color SchoolColor(string? school) => school != null && SCHOOL.TryGetValue(school, out var c) ? c : Lit;

    /// CSS pixels of the page to units of the 1600 x 900 window.
    public const float K = 1.12f;
    public static int Px(double css) => Math.Max(1, (int)Math.Round(css * K));
    /// A size of letters: Px, a little larger in the grim dress, whose letters are smaller for their size.
    public static int Fs(double css) => Px(css * (Grim ? 1.12 : 1) * TextScale);
    /// access: the setting "Text size" (Access.cs), on top of the interface's size: 1, 1.15 or 1.3.
    public static double TextScale = 1;

    public static Font Font(int weight = 400, bool serif = false) => (Grim ? GrimUi.Font(serif, weight) : null) ?? Canvas2D.FontFor(serif, weight);

    // ---- boxes ----
    public static StyleBoxFlat Box(Color bg, Color? border = null, int radius = 10, int borderWidth = 1, int padX = 14, int padY = 8)
    {
        var b = new StyleBoxFlat { BgColor = bg, AntiAliasing = true };
        Round(b, radius);
        if (border != null) { b.BorderColor = border.Value; b.SetBorderWidthAll(borderWidth); }
        b.ContentMarginLeft = b.ContentMarginRight = Px(padX);
        b.ContentMarginTop = b.ContentMarginBottom = Px(padY);
        return b;
    }
    /// A frame: in the grim dress a hand-drawn GrimFrame of the given kind (panel | plate | primary | well | bar), otherwise Box.
    /// `shadow` is the size of the soft shadow under it (CSS pixels).
    public static StyleBox Frame(string kind, Color bg, Color? border = null, int radius = 10, int borderWidth = 1, int padX = 14, int padY = 8, double shadow = 0)
    {
        if (!Grim)
        {
            var b = Box(bg, border, radius, borderWidth, padX, padY);
            if (shadow > 0) { b.ShadowColor = new Color(0, 0, 0, 0.6f); b.ShadowSize = Px(shadow); b.ShadowOffset = new Vector2(0, Px(shadow * 0.4)); }
            return b;
        }
        float cut = Math.Max(3, Math.Min(Rad(radius), Px(radius) * 0.75f));
        if (radius >= 15) cut = Px(radius); // round picture buttons and pills keep their round ends as discs or deep cuts
        var f = new GrimFrame(kind, bg, border ?? new Color(0, 0, 0, 0), Trim, cut, kind == "panel" ? Math.Max(3, borderWidth + 2) : borderWidth, Px(padX), Px(padY))
        { Shadow = shadow > 0 ? Px(shadow) : 0, ShadowY = shadow > 0 ? Px(shadow * 0.35) : 0 };
        return f;
    }
    /// A corner radius of the page in the shape of the theme in use: scaled, and cut straight where the theme says so.
    public static int Rad(double css) => Look.Radius <= 0 ? 0 : Math.Max(1, (int)Math.Round(css * K * Look.Radius));
    public static void Round(StyleBoxFlat b, double css)
    {
        b.SetCornerRadiusAll(Rad(css));
        if (Look.Chamfer) b.CornerDetail = 1;
    }
    public static StyleBoxEmpty Pad(int x, int y)
    {
        var b = new StyleBoxEmpty();
        b.ContentMarginLeft = b.ContentMarginRight = Px(x); b.ContentMarginTop = b.ContentMarginBottom = Px(y);
        return b;
    }

    /// The theme every control of the match screen inherits: fonts, scroll bars, tooltips.
    public static Theme MakeTheme()
    {
        var t = new Theme { DefaultFont = Font(), DefaultFontSize = Fs(15) };
        t.SetColor("font_color", "Label", Ink);
        t.SetConstant("line_spacing", "Label", 2);
        t.SetStylebox("panel", "TooltipPanel", Frame("well", Well, Trim, 8, 1, 10, 6));
        t.SetColor("font_color", "TooltipLabel", Ink);
        t.SetFontSize("font_size", "TooltipLabel", Fs(13));
        t.SetFont("font", "TooltipLabel", Font());
        // thin scroll bars
        var track = new StyleBoxFlat { BgColor = new Color(0, 0, 0, 0.18f) }; track.SetCornerRadiusAll(4); track.ContentMarginLeft = track.ContentMarginRight = 4;
        var grab = new StyleBoxFlat { BgColor = Line.Lightened(0.08f) }; grab.SetCornerRadiusAll(4);
        var grabHi = new StyleBoxFlat { BgColor = Line.Lightened(0.3f) }; grabHi.SetCornerRadiusAll(4);
        foreach (string bar in new[] { "VScrollBar", "HScrollBar" })
        {
            t.SetStylebox("scroll", bar, track); t.SetStylebox("scroll_focus", bar, track);
            t.SetStylebox("grabber", bar, grab); t.SetStylebox("grabber_highlight", bar, grabHi); t.SetStylebox("grabber_pressed", bar, grabHi);
        }
        t.SetConstant("separation", "VBoxContainer", Px(4));
        t.SetConstant("separation", "HBoxContainer", Px(8));
        t.SetConstant("h_separation", "HFlowContainer", Px(8));
        t.SetConstant("v_separation", "HFlowContainer", Px(6));
        t.SetConstant("h_separation", "GridContainer", Px(6));
        t.SetConstant("v_separation", "GridContainer", Px(6));
        return t;
    }

    // ---- text ----
    /// A line or paragraph of text. `size` is in CSS pixels of the page.
    public static Label Text(string text, double size = 15, Color? color = null, int weight = 400, bool serif = false, bool wrap = true)
    {
        var l = new Label { Text = text, MouseFilter = Control.MouseFilterEnum.Ignore };
        l.AddThemeFontOverride("font", Font(weight, serif));
        l.AddThemeFontSizeOverride("font_size", Fs(size));
        l.AddThemeColorOverride("font_color", color ?? Ink);
        if (wrap) { l.AutowrapMode = TextServer.AutowrapMode.WordSmart; l.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill; l.CustomMinimumSize = new Vector2(Px(40), 0); }
        return l;
    }
    /// One line that is cut short with an ellipsis rather than wrapped.
    public static Label Clip(string text, double size = 15, Color? color = null, int weight = 400)
    {
        var l = Text(text, size, color, weight, false, false);
        l.ClipText = true; l.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis; l.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        return l;
    }
    public static Label Muted(string text, double size = 15) => Text(text, size, Ink2);
    public static Label Stats(string text, Color? color = null) => Text(text, 13.5, color);
    /// .note: small, quiet, italic on the page (the system fonts here have no italic, so colour alone sets it apart).
    public static Label Note(string text) => Text(text, 13, Ink2);
    /// Strikes a line of text through (the page's `text-decoration: line-through`): the first line of the label, as wide as its words.
    public static Label Strike(Label l)
    {
        l.Draw += () =>
        {
            var font = l.GetThemeFont("font"); int size = l.GetThemeFontSize("font_size");
            float w = Math.Min(l.Size.X, font.GetStringSize(l.Text, HorizontalAlignment.Left, -1, size).X), y = Mathf.Round(font.GetAscent(size) * 0.62f) + 0.5f;
            l.DrawLine(new Vector2(0, y), new Vector2(w, y), l.GetThemeColor("font_color"), Math.Max(1, Px(1.3)));
        };
        return l;
    }
    /// h4: a small spaced heading in brass.
    public static Control H4(string text, int top = 14, string? icon = null)
    {
        var l = Text(text.ToUpperInvariant(), 12, Trim, 600, false, true);
        var m = new MarginContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        m.AddThemeConstantOverride("margin_top", Px(top)); m.AddThemeConstantOverride("margin_bottom", Px(2));
        m.AddChild(icon != null ? Row(6, new IconView(icon, 14, Trim, true), l) : l);
        return m;
    }
    /// .tip: what the selected thing needs, with a bar down its left side (bright when it is waiting on the player).
    public static Control Tip(string text, bool todo, string? name = null)
    {
        var box = new StyleBoxFlat { BgColor = new Color(0, 0, 0, 0), BorderColor = todo ? Todo : Edge, BorderWidthLeft = Px(3) };
        box.ContentMarginLeft = Px(8); box.ContentMarginTop = box.ContentMarginBottom = Px(3); box.ContentMarginRight = 0;
        var p = new PanelContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        if (name != null) p.Name = name;
        p.AddThemeStyleboxOverride("panel", box);
        p.AddChild(Text(text, 13, todo ? Ink : Ink2));
        return p;
    }
    /// .tag: a small coloured label (whose unit or city this is).
    public static Control Tag(string text, Color bg, Color ink)
    {
        var box = Box(bg, new Color(0, 0, 0, 0.5f), 10, 1, 8, 2);
        var p = new PanelContainer { MouseFilter = Control.MouseFilterEnum.Ignore, SizeFlagsVertical = Control.SizeFlags.ShrinkCenter };
        p.AddThemeStyleboxOverride("panel", box);
        p.AddChild(Text(text, 11.5, ink, 600, false, false));
        return p;
    }

    /// An icon with a figure beside it, with what it is as its tooltip: the top bar's readouts, a unit's health and moves.
    public static HBoxContainer Chip(string icon, string text, string? tip = null, Color? ink = null, double size = 14, double iconSize = 16, bool mono = false)
    {
        var row = Row(4, new IconView(icon, iconSize, mono ? ink ?? Ink2 : null, mono), Text(text, size, ink ?? Ink, 600, false, false));
        if (tip != null) Tipped(row, tip);
        return row;
    }
    /// A picture button (see IconButton). `tip` is required: the picture alone must never be the only explanation.
    public static IconButton Icon(string glyph, string name, string tip, Action? onPress = null, string? label = null, string shape = "round", string tone = "plain")
    {
        var b = new IconButton(glyph, label, shape, tone) { Name = name, TooltipText = tip };
        if (onPress != null) b.Pressed += onPress;
        return b;
    }
    /// A picture button that must be pressed twice (see Confirm): armed, its label asks again.
    public static IconButton ConfirmIcon(string glyph, string name, string tip, string label, string armed, Action act)
    {
        bool on = false; ulong token = 0;
        IconButton b = null!;
        b = Icon(glyph, name, tip, () =>
        {
            if (on) { act(); return; }
            on = true; b.Set(glyph, armed, "armed");
            ulong mine = ++token;
            var timer = b.GetTree().CreateTimer(2.5);
            timer.Timeout += () => { if (!GodotObject.IsInstanceValid(b) || mine != token) return; on = false; b.Set(glyph, label, "plain"); };
        }, label, "tile");
        return b;
    }
    /// A line with an icon, what it measures, and a bar: growth, housing, production.
    public static Control Meter(string icon, string text, double frac, Color fill, Color? ink = null, string? tip = null)
    {
        var col = Col(3, Text(text, 12.5, ink ?? Ink), new Bar(frac, fill, 0, 5));
        col.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        var row = Row(9, new IconView(icon, 18, Ink2, !Icons.ICONS.ContainsKey(icon)), col);
        row.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill; col.CustomMinimumSize = new Vector2(Px(150), 0);
        if (tip != null) Tipped(row, tip);
        return row;
    }

    // ---- buttons ----
    /// A plain button. kind: act | primary | danger | armed | mini | wide | wide-primary | lens | lens-on | realm | spell | bar | bar-primary | light | dark | bare.
    public static Button Btn(string text, string kind = "act", Action? onPress = null, string? name = null, string? tip = null)
    {
        var b = new Button { Text = text, FocusMode = Control.FocusModeEnum.None, MouseDefaultCursorShape = Control.CursorShape.PointingHand };
        if (name != null) b.Name = name;
        if (tip != null) b.TooltipText = tip;
        Style(b, kind);
        if (onPress != null) b.Pressed += onPress;
        return b;
    }
    public static void Style(Button b, string kind)
    {
        Color bg = Face, hover = FaceHover, down = FaceDown, ink = Ink, border = Edge;
        int radius = 10, padX = 14, padY = 6; double size = 14; int weight = 600; float minH = 40, minW = 0;
        switch (kind)
        {
            case "primary": case "danger": case "wide-primary": case "bar-primary": bg = Primary; hover = PrimaryHover; down = PrimaryDown; ink = AccentInk; border = PrimaryEdge; break;
            case "armed": bg = Lit; hover = Lit.Lightened(0.12f); down = Lit.Darkened(0.1f); ink = LitInk; break;
            case "light": case "lens-on": bg = Light; hover = Light.Lightened(0.3f); down = Light.Darkened(0.12f); ink = LightInk; break;
            case "realm": bg = Lit.Darkened(0.4f); hover = Lit.Darkened(0.3f); down = Lit.Darkened(0.5f); ink = C("#fff6e4"); break;
            case "spell": bg = C("#6b40a2"); hover = C("#7d4fb5"); down = C("#5a3190"); ink = C("#f6effb"); break;
            case "dark": bg = Paper; hover = Card; down = Paper2; break;
            case "lens": bg = new Color(Paper, 0.9f); hover = Face; down = Paper2; break;
            case "bare": bg = new Color(0, 0, 0, 0); hover = new Color(1, 1, 1, 0.08f); down = new Color(0, 0, 0, 0.2f); border = new Color(0, 0, 0, 0); break;
        }
        switch (kind)
        {
            case "mini": radius = 8; padX = 0; padY = 0; minH = 34; minW = 34; size = 15; break;
            case "wide": case "wide-primary": minH = 44; break;
            case "lens": case "lens-on": case "realm": case "spell": radius = 15; padX = 11; padY = 2; minH = 30; size = 12.5; weight = kind is "realm" or "spell" ? 600 : 500; break;
            case "bar": case "bar-primary": padX = 6; minH = 46; size = 13.5; break;
            case "light": case "dark": radius = 16; padX = 12; padY = 2; minH = 32; size = 13.5; break;
            case "bare": padX = 0; padY = 0; minH = 32; minW = 32; size = 20; weight = 400; break;
        }
        string fk = !Grim ? "plate" : kind is "primary" or "danger" or "wide-primary" or "bar-primary" ? "primary" : kind == "bare" ? "" : "plate";
        StyleBox face(Color c, Color e, bool lit = false)
        {
            if (fk == "") return Box(c, e, radius, 1, padX, padY);
            var f = Frame(fk, c, e, radius, 1, padX, padY);
            if (lit && f is GrimFrame g) g.Glow = fk == "primary" ? new Color(GrimUi.Cur.HotGlow, 0.35f) : new Color(Lit, 0.16f);
            return f;
        }
        b.AddThemeStyleboxOverride("normal", face(bg, border));
        b.AddThemeStyleboxOverride("hover", face(hover, border, true));
        b.AddThemeStyleboxOverride("pressed", face(down, border));
        b.AddThemeStyleboxOverride("disabled", face(new Color(bg, bg.A * 0.45f), new Color(border, 0.45f)));
        b.AddThemeStyleboxOverride("focus", new StyleBoxEmpty());
        foreach (string c in new[] { "font_color", "font_hover_color", "font_pressed_color", "font_focus_color", "font_hover_pressed_color" }) b.AddThemeColorOverride(c, ink);
        b.AddThemeColorOverride("font_disabled_color", new Color(ink, 0.4f));
        b.AddThemeFontOverride("font", Font(weight));
        b.AddThemeFontSizeOverride("font_size", Fs(size));
        b.CustomMinimumSize = new Vector2(Px(minW), Px(minH));
    }
    /// button.off: looks unavailable but can still be pressed, to say why.
    public static TC Off<TC>(TC c, bool off) where TC : Control { c.Modulate = off ? new Color(1, 1, 1, 0.5f) : Colors.White; return c; }

    /// A button that must be pressed twice: the first press changes its label, the second acts (dom.ts confirmButton).
    public static Button Confirm(string kind, string label, string armed, Action act, string? name = null)
    {
        bool on = false; ulong token = 0;
        Button b = null!;
        b = Btn(label, kind, () =>
        {
            if (on) { act(); return; }
            on = true; b.Text = armed; Style(b, "armed");
            ulong mine = ++token;
            var timer = b.GetTree().CreateTimer(2.5);
            timer.Timeout += () => { if (!GodotObject.IsInstanceValid(b) || mine != token) return; on = false; b.Text = label; Style(b, kind); };
        }, name);
        return b;
    }

    // ---- layout helpers ----
    public static VBoxContainer Col(int gap = 4, params Control?[] kids)
    {
        var v = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        v.AddThemeConstantOverride("separation", Px(gap));
        foreach (var k in kids) if (k != null) v.AddChild(k);
        return v;
    }
    public static HBoxContainer Row(int gap = 8, params Control?[] kids)
    {
        var h = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        h.AddThemeConstantOverride("separation", Px(gap));
        foreach (var k in kids) if (k != null) h.AddChild(k);
        return h;
    }
    /// .row: buttons side by side that wrap onto more lines.
    public static HFlowContainer Flow(params Control?[] kids)
    {
        var f = new HFlowContainer { MouseFilter = Control.MouseFilterEnum.Ignore, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        foreach (var k in kids) if (k != null) f.AddChild(k);
        return f;
    }
    public static GridContainer Grid(int columns, params Control?[] kids)
    {
        var g = new GridContainer { Columns = columns, MouseFilter = Control.MouseFilterEnum.Ignore, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        foreach (var k in kids) if (k != null) g.AddChild(k);
        return g;
    }
    public static Control Spacer(bool expand = true, int w = 0, int h = 0) =>
        new Control { MouseFilter = Control.MouseFilterEnum.Ignore, SizeFlagsHorizontal = expand ? Control.SizeFlags.ExpandFill : Control.SizeFlags.ShrinkBegin, CustomMinimumSize = new Vector2(Px(w), Px(h)) };
    public static Control Rule(Color? color = null)
    {
        return new ColorRect { Color = color ?? Line, CustomMinimumSize = new Vector2(0, 1), MouseFilter = Control.MouseFilterEnum.Ignore, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
    }
    public static TC Expand<TC>(TC c) where TC : Control { c.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill; return c; }
    public static TC Named<TC>(TC c, string name) where TC : Node { c.Name = name; return c; }
    public static TC Tipped<TC>(TC c, string tip) where TC : Control { c.TooltipText = tip; if (c.MouseFilter == Control.MouseFilterEnum.Ignore) c.MouseFilter = Control.MouseFilterEnum.Pass; return c; }
    public static MarginContainer Margin(Control kid, int left = 0, int top = 0, int right = 0, int bottom = 0)
    {
        var m = new MarginContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        m.AddThemeConstantOverride("margin_left", Px(left)); m.AddThemeConstantOverride("margin_top", Px(top));
        m.AddThemeConstantOverride("margin_right", Px(right)); m.AddThemeConstantOverride("margin_bottom", Px(bottom));
        m.AddChild(kid);
        return m;
    }
    /// Takes every child out of a node and frees it (replaceChildren()).
    public static void Clear(Node n)
    {
        foreach (var k in n.GetChildren()) { n.RemoveChild(k); k.QueueFree(); }
    }
    public static void Fill(Node n, IEnumerable<Control?> kids)
    {
        Clear(n);
        foreach (var k in kids) if (k != null) n.AddChild(k);
    }

    /// Presses a button or tappable card as a click would: for tests and keyboard shortcuts.
    public static bool Press(Node? n)
    {
        if (n is Tap t) { t.Fire(); return true; }
        if (n is BaseButton b) { if (b.Disabled) return false; b.EmitSignal(BaseButton.SignalName.Pressed); return true; }
        return false;
    }
}

/// A card that can be pressed and holds other controls: the page's multi-line buttons (button.option, button.tech, button.chip, button.yield).
public partial class Tap : PanelContainer
{
    public event Action? Pressed;
    StyleBox normal, hover, down;
    bool inside, held;
    /// Pressing does nothing (and it looks faded).
    public bool Disabled;

    public Tap(Color bg, Color border, int radius = 8, int padX = 8, int padY = 6, int borderWidth = 1, Color? hoverBg = null)
    {
        string kind = bg == Ui.Primary ? "primary" : "plate";
        normal = Ui.Frame(kind, bg, border, radius, borderWidth, padX, padY);
        hover = Ui.Frame(kind, hoverBg ?? bg.Lightened(0.07f), border, radius, borderWidth, padX, padY);
        if (hover is GrimFrame g) g.Glow = kind == "primary" ? new Color(GrimUi.Cur.HotGlow, 0.35f) : new Color(Ui.Lit, 0.14f);
        down = Ui.Frame(kind, bg.Darkened(0.12f), border, radius, borderWidth, padX, padY);
        MouseFilter = MouseFilterEnum.Stop;
        MouseDefaultCursorShape = CursorShape.PointingHand;
        FocusMode = FocusModeEnum.None;
        AddThemeStyleboxOverride("panel", normal);
        MouseEntered += () => { inside = true; Restyle(); };
        MouseExited += () => { inside = false; held = false; Restyle(); };
    }
    public Tap() : this(Ui.Face, Ui.Edge) { }
    void Restyle() => AddThemeStyleboxOverride("panel", held ? down : inside ? hover : normal);
    public void Fire() { if (!Disabled) Pressed?.Invoke(); }
    public override void _GuiInput(InputEvent e)
    {
        if (e is not InputEventMouseButton mb || mb.ButtonIndex != MouseButton.Left) return;
        if (mb.Pressed) { held = true; Restyle(); AcceptEvent(); }
        else
        {
            bool was = held; held = false; Restyle(); AcceptEvent();
            if (was && new Rect2(Vector2.Zero, Size).HasPoint(mb.Position)) Fire();
        }
    }
    /// The usual contents: a column of labels that ignore the mouse.
    public Tap With(params Control?[] kids)
    {
        var v = Ui.Col(1, kids);
        AddChild(v);
        return this;
    }
}

/// A picture from Icons as a control: a yield in its own colour, or a glyph in one ink (the page's icon()).
public partial class IconView : Control
{
    readonly string kind; readonly float size; readonly Color? ink; readonly bool mono;
    public IconView(string kind, double cssSize = 15, Color? ink = null, bool mono = false)
    {
        this.kind = kind; size = Ui.Px(cssSize); this.ink = ink; this.mono = mono;
        CustomMinimumSize = new Vector2(size, size);
        MouseFilter = MouseFilterEnum.Ignore;
        SizeFlagsVertical = SizeFlags.ShrinkCenter;
    }
    public IconView() : this("gold") { }
    public override void _Draw()
    {
        // in the grim dress single-ink pictures are struck into the metal: a dark copy a pixel lower first
        if (Ui.Grim && mono) Icons.Draw(this, kind, Size / 2 + new Vector2(0, Mathf.Max(1, size / 18)), size, new Color(0, 0, 0, 0.55f), true);
        Icons.Draw(this, kind, Size / 2, size, ink ?? Ui.Ink, mono);
    }
}

/// A button that is a picture: alone in a round face (shape "round" and the smaller "mini"), or over a short label ("tile").
/// Tones: plain | primary | on | armed | quiet. Every one of these is given a tooltip and a name by whoever makes it.
public partial class IconButton : Button
{
    public string Glyph; public string? Label; public string Shape; public string Tone;
    /// A small count at the corner (things waiting, casts left).
    public string? Badge;
    Color ink;
    public IconButton(string glyph, string? label, string shape = "round", string tone = "plain")
    {
        Glyph = glyph; Label = label; Shape = shape; Tone = tone;
        FocusMode = FocusModeEnum.None; MouseDefaultCursorShape = CursorShape.PointingHand;
        Restyle();
    }
    public IconButton() : this("close", null) { }
    float IconSize => Ui.Px(Shape == "mini" ? 15 : Shape == "bar" ? 18 : Shape == "tile" ? 21 : Shape == "big" ? 24 : 20);
    static Font LabelFont => Ui.Font(600);
    static int LabelSize => Ui.Fs(10.5);
    public void Set(string glyph, string? label, string tone) { Glyph = glyph; Label = label; Tone = tone; Restyle(); }
    public void Restyle()
    {
        Color bg = Ui.Face, hover = Ui.FaceHover, down = Ui.FaceDown, border = Ui.Edge; ink = Ui.Ink;
        switch (Tone)
        {
            case "primary": bg = Ui.Primary; hover = Ui.PrimaryHover; down = Ui.PrimaryDown; border = Ui.PrimaryEdge; ink = Ui.AccentInk; break;
            case "on": case "armed": bg = Ui.Lit; hover = Ui.Lit.Lightened(0.12f); down = Ui.Lit.Darkened(0.1f); ink = Ui.LitInk; break;
            case "quiet": bg = new Color(Ui.PanelBg, 0.92f); hover = Ui.Face; down = Ui.Paper2; border = Ui.Line; break;
            case "bare": bg = new Color(0, 0, 0, 0); hover = new Color(Ui.Ink, 0.1f); down = new Color(0, 0, 0, 0.25f); border = new Color(0, 0, 0, 0); break;
        }
        float side = Ui.Px(Shape == "mini" ? 30 : Shape == "bar" ? 36 : Shape == "big" ? 46 : 40);
        int radius = Shape == "tile" ? 9 : Shape == "mini" ? 15 : 23;
        Vector2 min = new(side, side);
        if (Shape == "tile")
        {
            float w = Label != null ? LabelFont.GetStringSize(Label, HorizontalAlignment.Left, -1, LabelSize).X : 0;
            min = new Vector2(Math.Max(Ui.Px(58), Mathf.Ceil(w) + Ui.Px(14)), Ui.Px(54));
        }
        string fk = Tone == "primary" ? "primary" : "plate";
        foreach (var (st, c) in new[] { ("normal", bg), ("hover", hover), ("pressed", down) })
        {
            var f = Tone == "bare" ? Ui.Box(c, border, radius, 1, 0, 0) : Ui.Frame(fk, c, border, radius, Ui.Grim && Shape != "tile" ? 2 : 1, 0, 0);
            if (st == "hover" && f is GrimFrame g) g.Glow = new Color(Tone == "primary" ? GrimUi.Cur.HotGlow : Ui.Lit, 0.2f);
            AddThemeStyleboxOverride(st, f);
        }
        AddThemeStyleboxOverride("disabled", Tone == "bare" ? Ui.Box(new Color(bg, bg.A * 0.45f), new Color(border, 0.45f), radius, 1, 0, 0) : Ui.Frame(fk, new Color(bg, bg.A * 0.45f), new Color(border, 0.45f), radius, 1, 0, 0));
        AddThemeStyleboxOverride("focus", new StyleBoxEmpty());
        CustomMinimumSize = min;
        QueueRedraw();
    }
    public override void _Draw()
    {
        var c = Disabled ? new Color(ink, 0.4f) : ink;
        float s = IconSize;
        var sh = new Vector2(0, Mathf.Max(1, s / 18)); var shade = new Color(0, 0, 0, Disabled ? 0.25f : 0.55f);
        if (Shape == "tile" && Label != null)
        {
            if (Ui.Grim) Icons.Draw(this, Glyph, new Vector2(Size.X / 2, Ui.Px(8) + s / 2) + sh, s, shade, true);
            Icons.Draw(this, Glyph, new Vector2(Size.X / 2, Ui.Px(8) + s / 2), s, c, true);
            float w = LabelFont.GetStringSize(Label, HorizontalAlignment.Left, -1, LabelSize).X;
            DrawString(LabelFont, new Vector2(Mathf.Round((Size.X - w) / 2), Size.Y - Ui.Px(9)), Label, HorizontalAlignment.Left, -1, LabelSize, c);
        }
        else { if (Ui.Grim) Icons.Draw(this, Glyph, Size / 2 + sh, s, shade, true); Icons.Draw(this, Glyph, Size / 2, s, c, true); }
        if (!string.IsNullOrEmpty(Badge))
        {
            var f = Ui.Font(700); int fs = Ui.Px(10.5);
            float w = f.GetStringSize(Badge, HorizontalAlignment.Left, -1, fs).X, r = Ui.Px(8.5f);
            var at = new Vector2(Size.X - r + Ui.Px(3), r - Ui.Px(2));
            bool lit = Tone is "on" or "armed";
            DrawCircle(at, r, Ui.Edge, true, -1, true);
            DrawCircle(at, r - 1.5f, lit ? Ui.LitInk : Ui.Lit, true, -1, true);
            DrawString(f, new Vector2(Mathf.Round(at.X - w / 2), at.Y + fs * 0.36f), Badge, HorizontalAlignment.Left, -1, fs, lit ? Ui.Lit : Ui.LitInk);
        }
    }
}

/// A bar filled part of the way: health, growth, what a city has built so far.
public partial class Bar : Control
{
    readonly double frac; readonly Color fill;
    public Bar(double frac, Color fill, double cssWidth = 0, double cssHeight = 6)
    {
        this.frac = double.IsFinite(frac) ? Math.Clamp(frac, 0, 1) : 0; this.fill = fill;
        CustomMinimumSize = new Vector2(Ui.Px(Math.Max(cssWidth, 8)), Ui.Px(cssHeight));
        MouseFilter = MouseFilterEnum.Ignore; SizeFlagsVertical = SizeFlags.ShrinkCenter;
        if (cssWidth <= 0) SizeFlagsHorizontal = SizeFlags.ExpandFill;
    }
    public Bar() : this(0.5, Colors.White) { }
    public override void _Draw()
    {
        var track = new StyleBoxFlat { BgColor = Ui.Well, AntiAliasing = true, BorderColor = new Color(Ui.Line, 0.8f) };
        track.SetBorderWidthAll(1); Ui.Round(track, 4);
        DrawStyleBox(track, new Rect2(Vector2.Zero, Size));
        float w = (float)((Size.X - 2) * frac);
        if (w < 1) return;
        var bar = new StyleBoxFlat { BgColor = fill, AntiAliasing = true };
        Ui.Round(bar, 3);
        DrawStyleBox(bar, new Rect2(1, 1, Math.Max(w, Math.Min(Size.Y - 2, Size.X - 2)), Size.Y - 2));
    }
}

/// The picture of the selected thing: its glyph on its realm's colour, in a frame of the theme's shape.
public partial class Portrait : Control
{
    readonly string glyph; readonly Color bg, ink; readonly float size;
    public Portrait(string glyph, Color bg, Color ink, double cssSize = 52)
    {
        this.glyph = glyph; this.bg = bg; this.ink = ink; size = Ui.Px(cssSize);
        CustomMinimumSize = new Vector2(size, size);
        MouseFilter = MouseFilterEnum.Ignore; SizeFlagsVertical = SizeFlags.ShrinkBegin;
    }
    public Portrait() : this("warrior", Colors.Gray, Colors.White) { }
    public override void _Draw()
    {
        var box = new StyleBoxFlat { BgColor = bg, AntiAliasing = true, BorderColor = Ui.Trim };
        box.SetBorderWidthAll(Math.Max(2, Ui.Look.Frame)); Ui.Round(box, size / Ui.K / 2);
        box.ShadowColor = new Color(0, 0, 0, 0.35f); box.ShadowSize = 3; box.ShadowOffset = new Vector2(0, 1);
        DrawStyleBox(box, new Rect2(Vector2.Zero, Size));
        Icons.Draw(this, glyph, Size / 2, size * 0.58f, ink, true);
    }
}

/// A rule under a heading with the theme's emblem let into its left end.
public partial class Ornament : Control
{
    public Ornament() { CustomMinimumSize = new Vector2(0, Ui.Px(12)); MouseFilter = MouseFilterEnum.Ignore; SizeFlagsHorizontal = SizeFlags.ExpandFill; }
    public override void _Draw()
    {
        float y = Mathf.Round(Size.Y / 2) + 0.5f, s = Ui.Px(12);
        if (Ui.Grim) { Forged(y, s); return; }
        Icons.Draw(this, Ui.Look.Emblem, new Vector2(s / 2, Size.Y / 2), s, Ui.Trim, true);
        DrawLine(new Vector2(s + Ui.Px(6), y), new Vector2(Size.X, y), new Color(Ui.Trim, 0.75f), Ui.Look.Frame);
        if (Ui.Look.Frame > 1) DrawLine(new Vector2(s + Ui.Px(6), y + 3), new Vector2(Size.X * 0.4f, y + 3), new Color(Ui.Trim, 0.4f), 1);
    }
    /// The grim dress's rule: a forged bar that tapers to points, the emblem on a small iron lozenge at its left, a dark groove under it.
    void Forged(float y, float s)
    {
        float x0 = s + Ui.Px(10), x1 = Size.X, h = 2.2f;
        var metal = Ui.Trim; var dark = new Color(0, 0, 0, 0.6f);
        DrawColoredPolygon(new[] { new Vector2(x0, y), new Vector2(x0 + 18, y - h), new Vector2(x1 - 40, y - h * 0.6f), new Vector2(x1, y), new Vector2(x1 - 40, y + h * 0.6f), new Vector2(x0 + 18, y + h) }, new Color(metal, 0.8f));
        DrawLine(new Vector2(x0 + 18, y + h + 1), new Vector2(x1 - 40, y + h * 0.6f + 1), dark, 1);
        DrawLine(new Vector2(x0 + 18, y - h + 0.5f), new Vector2(x1 - 60, y - h * 0.6f + 0.5f), new Color(metal.Lightened(0.35f), 0.5f), 1);
        float cx = s / 2 + 1, r = s * 0.78f;
        var lozenge = new[] { new Vector2(cx, y - r), new Vector2(cx + r, y), new Vector2(cx, y + r), new Vector2(cx - r, y) };
        DrawColoredPolygon(lozenge, Ui.Well);
        DrawPolyline(new[] { lozenge[0], lozenge[1], lozenge[2], lozenge[3], lozenge[0] }, metal, 1.5f, true);
        Icons.Draw(this, Ui.Look.Emblem, new Vector2(cx, Size.Y / 2), s * 0.85f, Ui.Lit, true);
    }
}

/// A map badge as a small picture, for the key to the map.
public partial class BadgeView : Control
{
    readonly string key, fill; readonly bool square;
    public BadgeView(string key, string fill, bool square = false)
    {
        this.key = key; this.fill = fill; this.square = square;
        CustomMinimumSize = new Vector2(Ui.Px(28), Ui.Px(28));
        MouseFilter = MouseFilterEnum.Ignore;
        SizeFlagsVertical = SizeFlags.ShrinkCenter;
    }
    public BadgeView() : this("ruin", "#6e3b22") { }
    public override void _Draw() => MapRender.DrawBadge(this, Size / 2, key, fill, "#fff", square, Ui.K);
}

/// A small filled circle: a realm's colour beside its name.
public partial class Dot : Control
{
    readonly Color color;
    public Dot(Color color) { this.color = color; CustomMinimumSize = new Vector2(Ui.Px(14), Ui.Px(14)); MouseFilter = MouseFilterEnum.Ignore; SizeFlagsVertical = SizeFlags.ShrinkCenter; }
    public Dot() : this(Colors.White) { }
    public override void _Draw()
    {
        float r = Size.X / 2;
        DrawCircle(Size / 2, r, new Color(1, 1, 1, 0.55f), true, -1, true);
        DrawCircle(Size / 2, r - 1.5f, color, true, -1, true);
    }
}

/// A scrolling area that is as tall as what it holds, up to a limit: the page's `max-height` with `overflow-y: auto`.
public partial class AutoScroll : ScrollContainer
{
    /// The most height it may take, in window units; asked every frame so that it follows the window.
    public Func<float>? MaxHeight;
    public readonly VBoxContainer Body;
    public AutoScroll(int gap = 4)
    {
        HorizontalScrollMode = ScrollMode.Disabled;
        SizeFlagsHorizontal = SizeFlags.ExpandFill;
        FollowFocus = false;
        Body = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill, MouseFilter = MouseFilterEnum.Pass };
        Body.AddThemeConstantOverride("separation", Ui.Px(gap));
        // room for the scroll bar, so text never sits under it
        var m = new MarginContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill, MouseFilter = MouseFilterEnum.Pass };
        m.AddThemeConstantOverride("margin_right", Ui.Px(10));
        m.AddChild(Body);
        AddChild(m);
    }
    public AutoScroll() : this(4) { }
    public override void _Process(double delta) => Fit();
    public void Fit()
    {
        if (MaxHeight == null) return;
        float want = Mathf.Ceil(Math.Min(Body.GetCombinedMinimumSize().Y, Math.Max(40, MaxHeight())));
        if (Math.Abs(CustomMinimumSize.Y - want) > 0.5f) CustomMinimumSize = new Vector2(CustomMinimumSize.X, want);
    }
}

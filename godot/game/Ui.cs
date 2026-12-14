// Shared look and small widgets of the interface: the colours of src/ui/style.css and stand-ins for its classes
// (button.act, button.option, .tag, .tip, .panel ...), built from Godot controls in code.
using System;
using System.Collections.Generic;
using Godot;

namespace Meridian.Game;

public static class Ui
{
    // ---- the palette (style.css :root) ----
    // (the first two lines take a tint from the world's mood, see ApplyMood; controls read them when they are built)
    public static Color Paper = C("#1b2627"), Paper2 = C("#141d1e"), Card = C("#26363a"), Card2 = C("#31464a"), Ink = C("#f2ead6"), Ink2 = C("#a3ada2"),
        Line = C("#3a4d50"), Edge = C("#0b1213"), Trim = C("#8f7a4c"), Lit = C("#e8bd58"), Accent = C("#c2452f"), Gold = C("#e2b24c");
    public static readonly Color LitInk = C("#2a1f08"), AccentInk = C("#fff3e0"), Good = C("#8cc46a"), Warn = C("#f08a6e"), Todo = C("#e2b64a"), Light = C("#e9e0c8"), LightInk = C("#1b2627");
    /// The face of an ordinary button: the middle of the page's gradient.
    public static Color Face = C("#2c3d40"), FaceHover = C("#35494c"), FaceDown = C("#223033"), PanelBg = C("#1d2a2b"), BarBg = C("#1c2827");
    /// The glow at the top of the menu pages, and the primary (red) button.
    public static Color Glow = C("#24393b"), Primary = C("#b9442d"), PrimaryHover = C("#cf5239"), PrimaryDown = C("#9a3220"), PrimaryEdge = C("#6b1f12");
    /// The interface's share of the world's mood: a slight tint of its dark grounds, its brass and its red. Text colours keep their contrast.
    public static void ApplyMood(Mood m)
    {
        Paper = m.UiPaper; Paper2 = m.UiPaper2; Card = m.UiCard; Card2 = m.UiCard2; Ink = m.UiInk; Ink2 = m.UiInk2; Line = m.UiLine; Edge = m.UiEdge;
        Trim = m.UiTrim; Lit = m.UiLit; Accent = m.UiAccent; Gold = m.UiGold;
        Face = m.UiFace; FaceHover = m.UiFaceHover; FaceDown = m.UiFaceDown; PanelBg = m.UiPanelBg; BarBg = m.UiBarBg;
        Glow = m.UiGlow; Primary = m.UiPrimary; PrimaryHover = m.UiPrimaryHover; PrimaryDown = m.UiPrimaryDown; PrimaryEdge = m.UiPrimaryEdge;
    }

    public static Color C(string css) => Canvas2D.ParseColor(css);

    /// CSS pixels of the page to units of the 1600 x 900 window.
    public const float K = 1.12f;
    public static int Px(double css) => Math.Max(1, (int)Math.Round(css * K));

    public static Font Font(int weight = 400, bool serif = false) => Canvas2D.FontFor(serif, weight);

    // ---- boxes ----
    public static StyleBoxFlat Box(Color bg, Color? border = null, int radius = 10, int borderWidth = 1, int padX = 14, int padY = 8)
    {
        var b = new StyleBoxFlat { BgColor = bg, AntiAliasing = true };
        b.SetCornerRadiusAll(Px(radius));
        if (border != null) { b.BorderColor = border.Value; b.SetBorderWidthAll(borderWidth); }
        b.ContentMarginLeft = b.ContentMarginRight = Px(padX);
        b.ContentMarginTop = b.ContentMarginBottom = Px(padY);
        return b;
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
        var t = new Theme { DefaultFont = Font(), DefaultFontSize = Px(15) };
        t.SetColor("font_color", "Label", Ink);
        t.SetConstant("line_spacing", "Label", 2);
        var tip = Box(C("#0d1415"), Trim, 8, 1, 10, 6);
        t.SetStylebox("panel", "TooltipPanel", tip);
        t.SetColor("font_color", "TooltipLabel", Ink);
        t.SetFontSize("font_size", "TooltipLabel", Px(13));
        t.SetFont("font", "TooltipLabel", Font());
        // thin scroll bars
        var track = new StyleBoxFlat { BgColor = new Color(0, 0, 0, 0.18f) }; track.SetCornerRadiusAll(4); track.ContentMarginLeft = track.ContentMarginRight = 4;
        var grab = new StyleBoxFlat { BgColor = C("#4a6165") }; grab.SetCornerRadiusAll(4);
        var grabHi = new StyleBoxFlat { BgColor = C("#6d8a8e") }; grabHi.SetCornerRadiusAll(4);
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
        l.AddThemeFontSizeOverride("font_size", Px(size));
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
    /// h4: a small spaced heading in brass.
    public static Control H4(string text, int top = 14)
    {
        var l = Text(text.ToUpperInvariant(), 12, Trim, 600, false, true);
        var m = new MarginContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        m.AddThemeConstantOverride("margin_top", Px(top)); m.AddThemeConstantOverride("margin_bottom", Px(2));
        m.AddChild(l);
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
            case "armed": bg = C("#e4b854"); hover = C("#efc866"); down = C("#d2a440"); ink = LitInk; break;
            case "light": case "lens-on": bg = Light; hover = C("#f5eedb"); down = C("#d6cbae"); ink = LightInk; break;
            case "realm": bg = C("#916220"); hover = C("#a8752c"); down = C("#7a4f16"); ink = C("#fff6e4"); break;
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
        b.AddThemeStyleboxOverride("normal", Box(bg, border, radius, 1, padX, padY));
        b.AddThemeStyleboxOverride("hover", Box(hover, border, radius, 1, padX, padY));
        b.AddThemeStyleboxOverride("pressed", Box(down, border, radius, 1, padX, padY));
        b.AddThemeStyleboxOverride("disabled", Box(new Color(bg, bg.A * 0.45f), new Color(border, 0.45f), radius, 1, padX, padY));
        b.AddThemeStyleboxOverride("focus", new StyleBoxEmpty());
        foreach (string c in new[] { "font_color", "font_hover_color", "font_pressed_color", "font_focus_color", "font_hover_pressed_color" }) b.AddThemeColorOverride(c, ink);
        b.AddThemeColorOverride("font_disabled_color", new Color(ink, 0.4f));
        b.AddThemeFontOverride("font", Font(weight));
        b.AddThemeFontSizeOverride("font_size", Px(size));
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
        normal = Ui.Box(bg, border, radius, borderWidth, padX, padY);
        hover = Ui.Box(hoverBg ?? bg.Lightened(0.07f), border, radius, borderWidth, padX, padY);
        down = Ui.Box(bg.Darkened(0.12f), border, radius, borderWidth, padX, padY);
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

/// A yield icon (food, production, gold, lore, culture, mana, fame) as a control: the page's icon().
public partial class IconView : Control
{
    readonly string kind; readonly float size;
    public IconView(string kind, double cssSize = 15)
    {
        this.kind = kind; size = Ui.Px(cssSize);
        CustomMinimumSize = new Vector2(size, size);
        MouseFilter = MouseFilterEnum.Ignore;
        SizeFlagsVertical = SizeFlags.ShrinkCenter;
    }
    public IconView() : this("gold") { }
    public override void _Draw() => Icons.DrawIcon(this, kind, Size / 2, size);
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

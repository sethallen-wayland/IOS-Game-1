// The screens of the deeper systems: the spell tree (four schools side by side, each a chain of five cards), the block in the realm
// panel that shows what a rival thinks of you, and the dread meter of the top bar with the panel that explains it.
// Everything shown comes from the records of DeepModels.cs; nothing here asks the rules directly.
using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Meridian.Core;

namespace Meridian.Game;

/// The lines of the spell tree, drawn behind its cards: straight down from each spell to the next of its school.
public partial class SpellLines : Control
{
    /// kind: "" | done | plan. `mastery`: the last step of a school, marked with a lozenge.
    public readonly List<(Vector2 a, Vector2 b, string kind, bool mastery)> Lines = new();
    public SpellLines() { MouseFilter = MouseFilterEnum.Ignore; }
    public override void _Draw()
    {
        foreach (var (a, b, kind, mastery) in Lines)
        {
            Color c = kind == "plan" ? Ui.Lit : kind == "done" ? Ui.Good.Lerp(Ui.PanelBg, 0.35f) : Ui.Edge.Lerp(Ui.Ink2, 0.25f);
            float w = kind == "plan" ? 2.5f : 1.6f;
            DrawLine(a, b, c, w, true);
            var mid = (a + b) / 2;
            if (mastery) { float r = Ui.Px(4.5); DrawColoredPolygon(new[] { mid + new Vector2(0, -r), mid + new Vector2(r, 0), mid + new Vector2(0, r), mid + new Vector2(-r, 0) }, c); }
            else DrawCircle(b, kind == "plan" ? 3.5f : 2.6f, c);
        }
    }
}

/// A meter with marks along it: opinion from -100 to 100 (filled from the middle), dread from 0 to 100 (filled from the left).
public partial class MarkedBar : Control
{
    readonly double lo, hi, value; readonly Color fill; readonly bool fromMiddle;
    /// Where the marks stand, and whether each has been passed (drawn bright).
    public readonly List<(double at, bool passed)> Marks = new();
    public MarkedBar(double lo, double hi, double value, Color fill, bool fromMiddle, double cssWidth = 0, double cssHeight = 8)
    {
        this.lo = lo; this.hi = hi; this.value = Math.Clamp(value, lo, hi); this.fill = fill; this.fromMiddle = fromMiddle;
        CustomMinimumSize = new Vector2(Ui.Px(Math.Max(cssWidth, 20)), Ui.Px(cssHeight + 4));
        MouseFilter = MouseFilterEnum.Ignore; SizeFlagsVertical = SizeFlags.ShrinkCenter;
        if (cssWidth <= 0) SizeFlagsHorizontal = SizeFlags.ExpandFill;
    }
    public MarkedBar() : this(0, 100, 50, Colors.White, false) { }
    float X(double v) => 1 + (float)((Size.X - 2) * (v - lo) / (hi - lo));
    public override void _Draw()
    {
        float pad = Ui.Px(2), h = Size.Y - 2 * pad;
        var track = new StyleBoxFlat { BgColor = Ui.Well, AntiAliasing = true, BorderColor = new Color(Ui.Line, 0.9f) };
        track.SetBorderWidthAll(1); Ui.Round(track, 4);
        DrawStyleBox(track, new Rect2(0, pad, Size.X, h));
        float from = fromMiddle ? X((lo + hi) / 2) : 1, to = X(value);
        if (Math.Abs(to - from) >= 1)
        {
            var bar = new StyleBoxFlat { BgColor = fill, AntiAliasing = true }; Ui.Round(bar, 3);
            DrawStyleBox(bar, new Rect2(Math.Min(from, to), pad + 1, Math.Abs(to - from), h - 2));
        }
        if (fromMiddle) DrawLine(new Vector2(from, 0), new Vector2(from, Size.Y), Ui.Ink2, 1.5f);
        foreach (var (at, passed) in Marks)
        {
            float x = Mathf.Round(X(at)) - (at >= hi ? 1 : 0);
            DrawLine(new Vector2(x, 0), new Vector2(x, Size.Y), passed ? Ui.Ink : new Color(Ui.Ink2, 0.75f), passed ? 2 : 1.2f);
        }
        if (fromMiddle)
        {
            // where the value stands, so that a small one can still be seen
            float x = to; DrawLine(new Vector2(x, pad - 1), new Vector2(x, Size.Y - pad + 1), Ui.Ink, 2.2f);
        }
    }
}

public partial class MatchScreen
{
    // ---------- colours of the four schools, and of moods and dread ----------
    /// A school's own colour, moved until it reads on the ground it is written on.
    static Color SchoolInk(string? school, Color ground) => UiTheme.Legible(Ui.SchoolColor(school), 4.6, ground);
    static Color MoodInk(string mood) => mood switch { "hostile" => Ui.Warn, "wary" => Ui.Todo, "warm" or "friendly" => Ui.Good, _ => Ui.Ink2 };
    static Color DreadInk(DreadModel d) => d.Fallen ? Ui.Ink2 : d.Value >= 75 ? Ui.Warn : d.Value >= 25 ? Ui.Todo : Ui.Ink2;
    Func<Act, bool> order => act;
    /// How much gold the gift button of each rival is set to.
    readonly Dictionary<int, int> giftPick = new();
    /// The spell on the whole realm whose button has been pressed once (the Spells panel asks twice).
    string? armedCast;

    // ---------- the spell tree ----------
    void openSpellTree() => openSpellTree(false);
    void openSpellTree(bool keep)
    {
        if (busy) return;
        casting = null;
        if (!keep) Sfx.tap();
        var m = DeepModels.Spells(s, ME, order);
        bool mine = myTurn();
        int rows = m.Schools.Max((c) => c.Spells.Count), cols = m.Schools.Count;

        // sized so that the whole tree fits the window: the cards take what height there is, and show as much of their text as fits
        float PAD = Ui.Px(10), GUT = Ui.Px(62), HEAD = Ui.Px(50), GAPX = Ui.Px(16), GAPY = Ui.Px(13), LAST = Ui.Px(7);
        float CW = Math.Clamp((Size.X - Ui.Px(14) * 2 - Ui.Px(16) * 2 - Ui.Px(22) - PAD - GUT) / cols, Ui.Px(236), Ui.Px(330));
        float RH = Math.Clamp((Size.Y - Ui.Px(14) * 2 - Ui.Px(m.Open ? 132 : 160) - HEAD - LAST) / rows, Ui.Px(78), Ui.Px(118));
        float nodeW = CW - GAPX, nodeH = RH - GAPY;
        Vector2 at(int col, int row) => new(GUT + PAD + col * CW, HEAD + row * RH + (row == rows - 1 ? LAST : 0));
        var treeSize = new Vector2(GUT + PAD + cols * CW - GAPX + PAD, HEAD + rows * RH + LAST - GAPY + Ui.Px(8));
        var tree = new Control { Name = "spelltree", CustomMinimumSize = treeSize, MouseFilter = MouseFilterEnum.Pass };
        var lines = new SpellLines { Size = treeSize };
        tree.AddChild(lines);
        int descLines = Math.Clamp((int)((nodeH - Ui.Px(58)) / Ui.Px(14.5)), 1, 3);

        // down the left: the tier of each row, and the study it takes
        var first = m.Schools[0].Spells;
        for (int r = 0; r < rows && r < first.Count; r++)
        {
            int tier = first[r].Tier; bool last = first[r].Mastery;
            bool open = tier <= m.TierOpen;
            double cost = tier - 1 < m.TierCosts.Count ? m.TierCosts[tier - 1] : 0;
            var label = Ui.Text((last ? T.deep.mastery : T.match.tier(tier)).ToUpperInvariant(), 10.5, last ? Ui.Lit : open ? Ui.Ink2 : new Color(Ui.Ink2, 0.75f), 700, false, false);
            var g = Ui.Col(2, label, Ui.Chip("study", N(cost), null, Ui.Ink2, 11, 11, true));
            if (!open) g.AddChild(new IconView("lock", 11, Ui.Ink2, true) { SizeFlagsHorizontal = SizeFlags.ShrinkBegin });
            g.Position = new Vector2(Ui.Px(4), at(0, r).Y + Ui.Px(4)); g.Name = $"tier-row-{r}";
            Ui.Tipped(g, T.deep.tierTip(tier, cost, last, open));
            g.MouseFilter = MouseFilterEnum.Stop;
            tree.AddChild(g);
        }

        for (int c = 0; c < cols; c++)
        {
            var sc = m.Schools[c];
            Color hue = SchoolInk(sc.Id, Ui.Paper2);
            // the head of the column: the school, how far along it is, and whether this race leans to it
            var name = Ui.Text(sc.Name, 16, hue, 700, true, false);
            var count = Ui.Text(T.deep.schoolCount(sc.Studied, sc.Spells.Count), 12, sc.Mastered ? Ui.Good : Ui.Ink2, 700, false, false); count.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            var top = Ui.Row(7, name);
            if (sc.Affinity)
            {
                var star = Ui.Row(3, new IconView("star", 11, Ui.Lit, true), Ui.Text(T.deep.affinityTag(m.AffinityCut), 11, Ui.Lit, 700, false, false));
                star.Name = $"affinity-{sc.Id}"; star.SizeFlagsVertical = SizeFlags.ShrinkCenter;
                top.AddChild(Ui.Tipped(star, T.deep.affinityTip(m.RaceName, sc.Name, m.AffinityCut)));
            }
            top.AddChild(Ui.Spacer()); top.AddChild(sc.Mastered ? Ui.Row(3, new IconView("star", 11, Ui.Good, true), count) : count);
            var words = Ui.Col(0, top, Ui.Clip(sc.Desc, 11.5, Ui.Ink2)); words.SizeFlagsHorizontal = SizeFlags.ExpandFill; words.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            var head = Ui.Row(8, new IconView(Icons.ForSchool(sc.Id), 26, hue, true), words);
            head.Name = $"school-{sc.Id}"; head.Position = new Vector2(at(c, 0).X, Ui.Px(4)); head.Size = new Vector2(nodeW, HEAD - Ui.Px(12));
            head.TooltipText = $"{sc.Name}: {sc.Desc}"; head.MouseFilter = MouseFilterEnum.Stop;
            tree.AddChild(head);

            for (int r = 0; r < sc.Spells.Count; r++)
            {
                var x = sc.Spells[r];
                var pos = at(c, r);
                if (r > 0)
                {
                    var prev = sc.Spells[r - 1];
                    string kind = x.State == "studied" ? "done" : x.State == "studying" && prev.State == "studied" ? "plan" : "";
                    lines.Lines.Add((at(c, r - 1) + new Vector2(nodeW / 2, nodeH), pos + new Vector2(nodeW / 2, 0), kind, x.Mastery));
                }
                tree.AddChild(SpellNode(m, sc, x, pos, new Vector2(nodeW, nodeH), descLines, mine));
            }
        }

        float keepH = 0, keepV = 0;
        if (shell?.Kind == "spelltree" && shell.Root.FindChild("spellscroll", true, false) is ScrollContainer old) { keepH = old.ScrollHorizontal; keepV = old.ScrollVertical; }
        var sh = MakeShell("spelltree", T.deep.treeTitle, CloseBtn("close-spelltree", closeOverlay), 900);
        // at the head: what is being studied and how fast, the crystal held, and the way to the spells that can be cast
        var cur = m.Find(m.Study);
        string status = !m.Open ? m.ClosedWhy ?? "" : cur != null ? T.deep.studying(cur.Name, m.StudyPts, m.StudyCost, m.TurnsLeft) : m.Idle ? T.deep.choose : T.deep.nothingOpen;
        var studyChip = Ui.Chip(cur != null ? Icons.ForSpell(cur.Id, cur.School) : "study", status, T.deep.rateTip(m.Rate), m.Idle ? Ui.Todo : Ui.Ink2, 14, 16, true);
        studyChip.Name = "study-status"; studyChip.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        sh.Head.AddChild(studyChip); sh.Head.MoveChild(studyChip, 1);
        var rate = Ui.Chip("study", T.deep.rate(m.Rate), T.deep.rateTip(m.Rate), Ui.Ink2, 13, 14, true); rate.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        var crystal = Ui.Chip("crystal", N(m.Crystal), T.deep.crystalTip(m.Crystal), Ui.Ink2, 13, 14, true); crystal.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        sh.Head.AddChild(rate); sh.Head.MoveChild(rate, 2); sh.Head.AddChild(crystal); sh.Head.MoveChild(crystal, 3);
        if (m.Schools.Any((c) => c.Studied > 0))
        {
            var cast = Ui.Btn(T.deep.toCast, "act", () => { if (!myTurn()) { toast(T.deep.notYourTurn); return; } openSpells(); }, "to-cast", T.deep.toCastTip);
            cast.CustomMinimumSize = new Vector2(0, Ui.Px(34)); cast.SizeFlagsVertical = SizeFlags.ShrinkCenter; cast.AddThemeFontSizeOverride("font_size", Ui.Fs(13));
            sh.Head.AddChild(cast); sh.Head.MoveChild(cast, 4);
        }
        if (!m.Open && Y(m.ClosedWhy)) sh.Top.AddChild(Ui.Tip(m.ClosedWhy!, true, "tree-closed"));
        // what the marks mean
        Control legend(Color bg, Color border, string text, int width = 1)
        {
            var sw = new Panel { CustomMinimumSize = new Vector2(Ui.Px(13), Ui.Px(13)), SizeFlagsVertical = SizeFlags.ShrinkCenter, MouseFilter = MouseFilterEnum.Ignore };
            sw.AddThemeStyleboxOverride("panel", Ui.Box(bg, border, 4, Math.Max(2, width), 0, 0));
            return Ui.Row(5, sw, Ui.Text(text, 12, Ui.Ink2, 400, false, false));
        }
        var note = Ui.Clip(Y(m.NextTier) ? $"{T.deep.treeInfo} {m.NextTier}." : T.deep.treeInfo, 12, Ui.Ink2); note.TooltipText = note.Text; note.MouseFilter = MouseFilterEnum.Stop;
        var key = Ui.Row(14, note,
            legend(Ui.Face.Lerp(Ui.Good, 0.16f), Ui.Good.Lerp(Ui.PanelBg, 0.45f), T.deep.studied),
            legend(Ui.Card2.Lerp(Ui.Lit, 0.14f), Ui.Lit, T.deep.studyingWord),
            legend(Ui.Card2, Ui.Trim, T.deep.open),
            legend(Ui.Well, Ui.Line, T.deep.locked),
            Ui.Row(5, new IconView("star", 13, Ui.Lit, true), Ui.Text(T.deep.mastery, 12, Ui.Ink2, 400, false, false)));
        key.Name = "spellkey";
        sh.Top.AddChild(key);
        var frame = new PanelContainer { SizeFlagsVertical = SizeFlags.ExpandFill };
        frame.AddThemeStyleboxOverride("panel", Ui.Box(Ui.Paper2, Ui.Line, 8, 1, 2, 2));
        var scroll = new ScrollContainer { Name = "spellscroll", SizeFlagsVertical = SizeFlags.ExpandFill, SizeFlagsHorizontal = SizeFlags.ExpandFill };
        scroll.AddChild(tree);
        frame.AddChild(scroll);
        // panels: the same search as the research tree
        { var sr = TreeSearch("spell", tree, "study-", (id) => Meridian.Core.Engine.SPELL_BY_ID.TryGetValue(id, out var sd) && sd != null ? $"{sd.name} {sd.desc} {sd.school}" : id, scroll, T.panels.tech.search); sh.Head.AddChild(sr); sh.Head.MoveChild(sr, 1); }
        var holder = sh.Scroll.GetParent();
        holder.RemoveChild(sh.Scroll); sh.Scroll.QueueFree();
        holder.AddChild(frame);
        ShowPanel(sh);
        var chrome = sh.Root.GetCombinedMinimumSize();
        sh.Wanted = new Vector2(treeSize.X + Ui.Px(16) * 2 + Ui.Px(2) * 2 + 2 + Ui.Px(12), treeSize.Y + chrome.Y + Ui.Px(2) * 2 + 2 + Ui.Px(12));
        PlacePanel();
        if (keepH != 0 || keepV != 0) { scroll.ScrollHorizontal = (int)keepH; scroll.ScrollVertical = (int)keepV; }
    }

    /// One card of the spell tree.
    Control SpellNode(SpellTreeModel m, SchoolColumn sc, SpellCard x, Vector2 pos, Vector2 size, int descLines, bool mine)
    {
        string cls = x.State;
        Color bg = cls switch { "studied" => Ui.Face.Lerp(Ui.Good, 0.16f), "studying" => Ui.Card2.Lerp(Ui.Lit, 0.14f), "available" => Ui.Card2, _ => Ui.Well };
        Color border = cls switch { "studied" => Ui.Good.Lerp(Ui.PanelBg, 0.45f), "studying" => Ui.Lit, "available" => Ui.Trim, _ => Ui.Line };
        if (x.Mastery)
        {
            // a mastery stands apart: tinted with its school, in a heavier frame of the accent
            bg = bg.Lerp(Ui.SchoolColor(sc.Id), cls == "locked" ? 0.07f : 0.13f);
            border = cls == "locked" ? Ui.Lit.Lerp(Ui.PanelBg, 0.55f) : cls == "studied" ? Ui.Good : Ui.Lit;
        }
        Color ink = cls == "locked" ? UiTheme.Legible(Ui.Ink2, 4.6, bg) : UiTheme.Legible(Ui.Ink, 7, bg), quiet = UiTheme.Legible(Ui.Ink2, 4.6, bg);
        Color mark = cls == "studied" ? UiTheme.Legible(Ui.Good, 4.6, bg) : cls == "locked" ? quiet : UiTheme.Legible(Ui.Lit, 4.6, bg);
        Color hue = cls == "locked" ? quiet : SchoolInk(sc.Id, bg);
        var node = new Tap(bg, border, 9, 8, 6, x.Mastery || cls == "studying" ? 2 : 1) { Name = $"study-{x.Id}", Position = pos, Size = size, ClipContents = true };

        // the picture, in a well of its own (a mastery's is larger, with a star at its corner)
        double wellPx = x.Mastery ? 40 : 34;
        var well = new PanelContainer { MouseFilter = MouseFilterEnum.Ignore, SizeFlagsVertical = SizeFlags.ShrinkBegin, CustomMinimumSize = new Vector2(Ui.Px(wellPx), Ui.Px(wellPx)) };
        Color wellBg = cls == "studied" ? Ui.Good.Lerp(Ui.PanelBg, 0.55f) : cls == "studying" ? Ui.Lit : Ui.PanelBg;
        well.AddThemeStyleboxOverride("panel", Ui.Box(wellBg, x.Mastery ? border : border, x.Mastery ? 20 : 9, x.Mastery ? 2 : 1, 0, 0));
        well.AddChild(new IconView(Icons.ForSpell(x.Id, x.School), x.Mastery ? 23 : 20, cls == "studying" ? Ui.LitInk : cls == "locked" ? quiet : cls == "studied" ? UiTheme.Legible(Ui.Ink, 7, wellBg) : hue, true) { SizeFlagsHorizontal = SizeFlags.ShrinkCenter, SizeFlagsVertical = SizeFlags.ShrinkCenter });

        // its name, and at the right its state: studied, being studied (turns left), or what study it takes and how long
        Control cost() => Ui.Row(3, sc.Affinity ? new IconView("star", 10, mark, true) : null, new IconView("study", 11, mark, true), Ui.Text(N(x.StudyCost), 11.5, mark, 700, false, false));
        Control turns(Color c) => Ui.Row(2, new IconView("hourglass", 11, c, true), Ui.Text(N(x.Turns), 11.5, c, 700, false, false));
        Control state = cls switch
        {
            "studied" => new IconView("check", 13, mark, true),
            "studying" => turns(mark),
            "locked" => Ui.Row(5, new IconView("lock", 11, quiet, true), cost()),
            _ => Ui.Row(6, cost(), turns(mark)),
        };
        state.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        var name = Ui.Clip(x.Name, 13.5, ink, 700); name.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        var title = Ui.Row(6, x.Mastery ? new IconView("star", 12, UiTheme.Legible(Ui.Lit, 4.6, bg), true) : null, name, state);
        var col = Ui.Col(1, title);
        col.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        // what a cast costs: mana, crystal, the dread it adds, and how long before it can be cast again
        var price = Ui.Row(8, Ui.Text(T.deep.cast.ToUpperInvariant(), 9.5, quiet, 700, false, false), Ui.Chip("mana", N(x.Mana), null, quiet, 11.5, 11, true));
        if (x.Crystal > 0) price.AddChild(Ui.Chip("crystal", N(x.Crystal), null, quiet, 11.5, 11, true));
        if (x.Dread > 0) price.AddChild(Ui.Chip("dread", $"+{N(x.Dread)}", null, cls == "locked" ? quiet : UiTheme.Legible(Ui.Warn, 4.6, bg), 11.5, 11, true));
        if (x.Cooldown > 0) price.AddChild(Ui.Chip("hourglass", N(x.Cooldown), null, quiet, 11.5, 10, true));
        foreach (var k in price.GetChildren().OfType<HBoxContainer>()) k.AddThemeConstantOverride("separation", Ui.Px(2));
        col.AddChild(price);
        // why it is locked takes the place of one line of what it does
        bool showWhy = cls == "locked" && Y(x.Why);
        int lines = Math.Max(showWhy ? descLines - 1 : descLines, showWhy ? 0 : 1);
        if (lines > 0)
        {
            var what = Ui.Text(x.Desc, 11.5, quiet); what.MaxLinesVisible = lines; what.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis; what.AddThemeConstantOverride("line_spacing", 0);
            what.CustomMinimumSize = new Vector2(Ui.Px(40), (float)Math.Ceiling(what.GetThemeFont("font").GetHeight(Ui.Px(11.5)) * lines));
            what.ClipText = true;
            col.AddChild(what);
        }
        if (showWhy) col.AddChild(Ui.Named(Ui.Row(4, new IconView("lock", 10, UiTheme.Legible(Ui.Todo, 4.6, bg), true), Ui.Clip(x.Why!, 11.5, UiTheme.Legible(Ui.Todo, 4.6, bg), 600)), "why"));
        var body = Ui.Row(9, well, col);
        if (cls == "studying")
        {
            var stack = Ui.Col(3, body, new Bar(x.Progress, Ui.Lit, 0, 4) { Name = "progress" });
            body.SizeFlagsVertical = SizeFlags.ExpandFill;
            node.AddChild(stack);
        }
        else node.AddChild(body);

        var tips = new List<string> { $"{x.Name} · {sc.Name} · {(x.Mastery ? T.deep.masteryOf(sc.Name) : T.match.tier(x.Tier))}" };
        tips.Add(cls switch { "studied" => T.deep.studied, "studying" => T.deep.studyingTip(x.Progress, x.Turns), "locked" => $"{T.deep.locked}: {x.Why}", _ => T.deep.openTip(x.Turns) });
        if (cls != "studied") tips.Add(sc.Affinity ? T.deep.studyCostAffinity(x.StudyCost, m.RaceName, m.AffinityCut) : T.deep.studyCost(x.StudyCost));
        tips.Add(T.deep.castCost(x.Mana, x.Crystal, x.Dread, x.Cooldown));
        tips.Add(x.Desc);
        if (cls == "studied" && Y(x.CastWhy)) tips.Add(T.deep.cannotCast(x.CastWhy!));
        node.TooltipText = string.Join("\n", tips);
        node.Pressed += () =>
        {
            if (cls == "studied") { toast(Y(x.CastWhy) ? T.deep.cannotCast(x.CastWhy!) : T.deep.studiedToast(x.Name)); return; }
            if (cls == "studying") { toast(T.deep.studyingTip(x.Progress, x.Turns)); return; }
            if (cls == "locked") { toast(x.Why ?? T.deep.locked); return; }
            if (!mine && DeepModels.Sample == null) { toast(T.deep.notYourTurn); return; }
            if (m.StudySpell(x.Id)) { Sfx.tap(); openSpellTree(true); refreshBars(); }
        };
        return node;
    }

    /// The way into the spell tree from the Spells panel: what is being studied, with how far along it is.
    Control StudyRow(SpellTreeModel m)
    {
        var cur = m.Find(m.Study);
        var t = new Tap(Ui.Face, m.Idle ? Ui.Lit : Ui.Edge, 8, 9, 7, m.Idle ? 2 : 1) { Name = "open-spelltree", SizeFlagsHorizontal = SizeFlags.ExpandFill, TooltipText = T.deep.treeTip };
        var words = Ui.Col(2, Ui.Text(T.deep.treeTitle, 13.5, Ui.Ink, 700),
            Ui.Text(!m.Open ? m.ClosedWhy ?? "" : cur != null ? T.deep.studying(cur.Name, m.StudyPts, m.StudyCost, m.TurnsLeft) : m.Idle ? T.deep.choose : T.deep.nothingOpen, 12, m.Idle ? Ui.Todo : Ui.Gold, 600));
        if (cur != null) words.AddChild(new Bar(cur.Progress, Ui.Lit, 0, 4));
        words.SizeFlagsHorizontal = SizeFlags.ExpandFill; words.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        t.AddChild(Ui.Row(10, IconTile(cur != null ? Icons.ForSpell(cur.Id, cur.School) : "study"), words, new IconView("moves", 16, Ui.Ink2, true)));
        t.Pressed += () => openSpellTree();
        return t;
    }

    // ---------- what a rival thinks of you (inside their block of the realm panel) ----------
    /// The opinion of one rival: a bar from -100 to 100 with its mood, the lines that make it up, a pact, and a gift of gold.
    /// `go` runs an order and draws the realm panel again.
    Control? OpinionBlock(OpinionModel? m, bool mine, Action<Func<bool>> go)
    {
        if (m == null) return null;
        Color ink = MoodInk(m.Mood);
        var kids = new List<Control?>();
        string moodTip = T.deep.moodTip(m.PactAt);
        var value = Ui.Text(T.signed(m.Opinion), 15, ink, 700, false, false);
        var mood = Ui.Text(m.MoodText, 12.5, ink, 600); mood.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        var head = Ui.Row(7, new IconView("opinion", 16, ink, true), Ui.Text(T.deep.opinionOf, 12.5, Ui.Ink2, 400, false, false), value, mood,
            m.Feared ? Ui.Tipped(Ui.Tag(T.deep.feared, new Color(Ui.Warn, 0.2f), Ui.Warn), T.deep.fearedTip) : null);
        head.Name = $"opinion-{m.Id}";
        kids.Add(Ui.Tipped(head, moodTip));
        var bar = new MarkedBar(-100, 100, m.Opinion, ink, true, 0, 9) { Name = $"opinion-bar-{m.Id}" };
        bar.Marks.Add((-m.PactAt, m.Opinion <= -m.PactAt)); bar.Marks.Add((m.PactAt, m.Opinion >= m.PactAt));
        var ends = Ui.Row(0, Ui.Text("−100", 10, Ui.Ink2, 400, false, false), Ui.Spacer(), Ui.Text(T.deep.scaleHostile(m.PactAt), 10, Ui.Ink2, 400, false, false), Ui.Spacer(), Ui.Text("0", 10, Ui.Ink2, 400, false, false), Ui.Spacer(),
            Ui.Text(T.deep.scaleFriendly(m.PactAt), 10, Ui.Ink2, 400, false, false), Ui.Spacer(), Ui.Text("+100", 10, Ui.Ink2, 400, false, false));
        kids.Add(Ui.Col(0, bar, ends));

        // the lines that make it up: what, how much, and how long it lasts
        // diplo: below access 2 what makes up their opinion is not known (Engine.accessTier)
        if (m.Lines.Count == 0 && DeepModels.Sample == null && Meridian.Core.Engine.accessTier(s, ME, m.Id) < 2) kids.Add(Ui.Named(Ui.Muted(T.diplo.linesHidden, 12.5), $"lines-hidden-{m.Id}"));
        else if (m.Lines.Count == 0) kids.Add(Ui.Muted(T.deep.noLines, 12.5));
        else
        {
            var grid = Ui.Grid(3); grid.Name = $"opinion-lines-{m.Id}";
            grid.AddThemeConstantOverride("h_separation", Ui.Px(12)); grid.AddThemeConstantOverride("v_separation", Ui.Px(1));
            foreach (var l in m.Lines)
            {
                var n = Ui.Text(T.signed(l.N), 12.5, l.N < 0 ? Ui.Warn : Ui.Good, 700, false, false); n.HorizontalAlignment = HorizontalAlignment.Right; n.CustomMinimumSize = new Vector2(Ui.Px(30), 0);
                grid.AddChild(n);
                grid.AddChild(Ui.Text(l.Label, 12.5, Ui.Ink, 400, false, false));
                grid.AddChild(Ui.Text(l.TurnsLeft is int t ? T.deep.fades(t) : T.deep.lasts, 12, Ui.Ink2, 400, false, false));
            }
            kids.Add(grid);
        }
        foreach (string line in m.Intel) kids.Add(Ui.Row(6, new IconView("school-sight", 13, SchoolInk("sight", Ui.Card), true), Ui.Text(line, 12.5, Ui.Ink2)));

        // a pact: in force, offered to you, or yours to offer
        var row = new List<Control?>();
        if (m.PactUntil != 0)
            kids.Add(Ui.Named(Ui.Row(7, new IconView("pact", 16, Ui.Good, true), Ui.Text(m.PactTurnsLeft > 100000 ? T.diplo.pactAllied : T.deep.pactHolds(m.PactTurnsLeft, m.PactUntil), 13, Ui.Good, 600)), $"pact-on-{m.Id}")); // diplo: allies' pacts last as long as the alliance
        else if (m.PactOffered)
        {
            kids.Add(Ui.Tip(T.deep.pactOffered(m.Name, m.PactTurns), true, $"pact-offer-{m.Id}"));
            row.Add(Ui.Btn(T.deep.pactAccept, "primary", () => { if (mine) go(() => m.AnswerPact(true)); }, $"pact-yes-{m.Id}"));
            row.Add(Ui.Btn(T.match.realm.decline, "act", () => { if (mine) go(() => m.AnswerPact(false)); }, $"pact-no-{m.Id}"));
        }
        else
            row.Add(Ui.Off(Ui.Btn(T.deep.pactOffer(m.PactTurns), "act", () => { if (!m.CanPact) { toast(m.PactWhy ?? ""); return; } if (mine) go(m.OfferPact); }, $"pact-{m.Id}", m.CanPact ? T.deep.pactTip(m.PactTurns) : m.PactWhy), !m.CanPact));

        // a gift of gold: how much (in steps, up to what is worth sending), and what it would buy
        int step = Math.Max(1, m.GiftStep);
        int gold = Math.Clamp(giftPick.TryGetValue(m.Id, out int had) ? had : Math.Max(step, Math.Min(m.GiftUseful, 5 * step)), step, m.GiftMax);
        giftPick[m.Id] = gold;
        void pick(int to) { giftPick[m.Id] = Math.Clamp(to, step, m.GiftMax); Sfx.tap(); openRealm(true); }
        var less = Ui.Icon("down", $"gift-less-{m.Id}", T.deep.giftLess(step), () => pick(gold - step), null, "mini");
        var more = Ui.Icon("up", $"gift-more-{m.Id}", T.deep.giftMore(step), () => pick(gold + step), null, "mini");
        var best = m.GiftUseful > 0 && m.GiftUseful != gold ? Ui.Btn(T.deep.giftBest(m.GiftUseful), "act", () => pick(m.GiftUseful), $"gift-best-{m.Id}", T.deep.giftBestTip) : null;
        double gain = m.GiftGain(gold);
        var send = Ui.Off(Ui.Btn(T.deep.giftSend(gold, gain), "act", () => { if (!m.CanGift) { toast(m.GiftWhy ?? ""); return; } if (mine) go(() => m.Gift(gold)); }, $"giftgold-{m.Id}", m.CanGift ? T.deep.giftTip : m.GiftWhy), !m.CanGift);
        foreach (var b in new Button?[] { less, more }) if (b != null) b.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        row.Add(Ui.Row(4, new IconView("giftgold", 16, Ui.Ink2, true), less, more, send, best));
        var acts = Ui.Flow(row.ToArray()); acts.Name = $"opinion-acts-{m.Id}";
        kids.Add(acts);
        var box = new PanelContainer { Name = $"opinion-box-{m.Id}" };
        box.AddThemeStyleboxOverride("panel", Ui.Box(Ui.PanelBg, Ui.Line, 7, 1, 9, 6));
        box.AddChild(Ui.Col(5, kids.ToArray()));
        return box;
    }

    // ---------- dread ----------
    /// The meter of the top bar: a picture, the bar with its four thresholds, the number, and the player's own taint.
    Control DreadMeter(DreadModel d)
    {
        Color ink = DreadInk(d);
        var bar = new MarkedBar(0, d.Max, d.Value, ink, false, 84, 7);
        foreach (var st in d.Steps) bar.Marks.Add((st.At, st.Reached));
        var row = Ui.Row(5, new IconView("dread", 17, ink, true), bar, Ui.Text(N(Math.Floor(d.Value)), 15.5, d.Value >= 25 ? ink : Ui.Ink, 700, false, false));
        if (d.Taint > 0) { row.AddChild(Ui.Spacer(false, 2)); row.AddChild(new IconView("taint", 13, d.MostTainted ? Ui.Warn : Ui.Ink2, true)); row.AddChild(Ui.Text(N(Math.Floor(d.Taint)), 12, d.MostTainted ? Ui.Warn : Ui.Ink2, 600, false, false)); }
        var tap = new Tap(new Color(0, 0, 0, 0), new Color(0, 0, 0, 0), 8, 5, 2, 0, new Color(Ui.Ink, 0.08f)) { Name = "dread", SizeFlagsVertical = SizeFlags.ShrinkCenter, Disabled = busy };
        tap.AddChild(row);
        var tip = new List<string> { T.deep.dreadTip(Math.Floor(d.Value), d.Max) };
        foreach (var st in d.Steps) tip.Add(Wrapped(T.deep.stepLine(st.At, st.Name, st.Effect, st.InForce, st.Reached)));
        tip.Add(Wrapped(T.deep.taintLine(d.Taint, d.TaintText)));
        tip.Add(T.deep.dreadMore);
        tap.TooltipText = string.Join("\n", tip);
        tap.Pressed += openDread;
        return tap;
    }

    /// A long line of a tooltip broken into lines of about `width` letters (tooltips do not wrap on their own); later lines are set in.
    static string Wrapped(string text, int width = 84)
    {
        var sb = new System.Text.StringBuilder(); int col = 0;
        foreach (string word in text.Split(' '))
        {
            if (col > 0 && col + word.Length + 1 > width) { sb.Append("\n      "); col = 6; }
            else if (col > 0) { sb.Append(' '); col++; }
            sb.Append(word); col += word.Length;
        }
        return sb.ToString();
    }

    /// What dread is, where it stands, what each threshold brings, the player's taint, and what feeds it.
    void openDread()
    {
        if (busy) return;
        casting = null;
        Sfx.tap();
        var d = DeepModels.Dread(s, ME);
        Color ink = DreadInk(d);
        var sh = MakeShell("dread", T.deep.dreadTitle, CloseBtn("close-dread", closeOverlay), 560);
        var kids = new List<Control?>();
        var big = new MarkedBar(0, d.Max, d.Value, ink, false, 0, 14) { Name = "dread-bar" };
        foreach (var st in d.Steps) big.Marks.Add((st.At, st.Reached));
        var num = Ui.Text($"{N(Math.Floor(d.Value))} / {N(d.Max)}", 20, d.Value >= 25 ? ink : Ui.Ink, 700, true, false);
        kids.Add(Ui.Row(10, new IconView("dread", 30, ink, true), Ui.Expand(Ui.Col(3, big, Ui.Text(d.Summary, 13, Ui.Ink2))), num));
        if (d.Fallen) kids.Add(Ui.Tip(T.deep.dreadFallen, false, "dread-fallen"));
        kids.Add(Ui.Muted(T.deep.dreadInfo(d.Every), 13));

        kids.Add(Ui.H4(T.deep.thresholds, 10, "dread"));
        var steps = Ui.Col(4); steps.Name = "dread-steps";
        foreach (var st in d.Steps)
        {
            Color c = st.InForce ? (st.At >= 75 ? Ui.Warn : Ui.Todo) : Ui.Ink2;
            var at = Ui.Text(N(st.At), 16, st.InForce || st.Reached ? c : Ui.Ink2, 700, true, false); at.CustomMinimumSize = new Vector2(Ui.Px(34), 0); at.HorizontalAlignment = HorizontalAlignment.Right; at.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            var state = Ui.Tag(st.InForce ? T.deep.inForce : st.Reached ? T.deep.reached : T.deep.notYet, st.InForce ? new Color(c, 0.2f) : Ui.Well, st.InForce ? c : Ui.Ink2);
            var words = Ui.Col(0, Ui.Row(8, Ui.Text(st.Name, 13.5, st.InForce ? Ui.Ink : Ui.Ink2, 700, false, false), state), Ui.Text(st.Effect, 12.5, Ui.Ink2));
            words.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            var line = new PanelContainer { Name = $"dread-step-{N(st.At)}" };
            line.AddThemeStyleboxOverride("panel", Ui.Box(st.InForce ? Ui.Card : Ui.PanelBg, st.InForce ? c.Lerp(Ui.PanelBg, 0.4f) : Ui.Line, 8, 1, 9, 5));
            line.AddChild(Ui.Row(10, at, new IconView(st.InForce ? "check" : "lock", 13, st.InForce ? c : Ui.Ink2, true), words));
            steps.AddChild(line);
        }
        kids.Add(steps);

        kids.Add(Ui.H4(T.deep.taintTitle, 12, "taint"));
        Color tc = d.MostTainted ? Ui.Warn : d.LeastTainted ? Ui.Good : Ui.Ink;
        var taint = Ui.Row(10, Ui.Text(N(Math.Floor(d.Taint)), 20, tc, 700, true, false),
            Ui.Expand(Ui.Col(3, new Bar(d.WorstTaint > 0 ? d.Taint / d.WorstTaint : 0, d.MostTainted ? Ui.Warn : Ui.Todo, 0, 6), Ui.Text(T.deep.taintOf(d.Taint, d.WorstTaint), 12, Ui.Ink2))));
        taint.Name = "taint";
        kids.Add(taint);
        kids.Add(Ui.Text(d.TaintText, 13, d.MostTainted ? Ui.Warn : d.LeastTainted ? Ui.Good : Ui.Ink2));
        kids.Add(Ui.Muted(T.deep.taintInfo, 12.5));

        kids.Add(Ui.H4(T.deep.causes, 12, "scales"));
        var grid = Ui.Grid(2); grid.Name = "dread-causes";
        grid.AddThemeConstantOverride("h_separation", Ui.Px(12)); grid.AddThemeConstantOverride("v_separation", Ui.Px(1));
        foreach (var l in d.Causes)
        {
            var n = Ui.Text(T.signed(l.N), 12.5, l.N > 0 ? Ui.Warn : Ui.Good, 700, false, false); n.HorizontalAlignment = HorizontalAlignment.Right; n.CustomMinimumSize = new Vector2(Ui.Px(30), 0);
            grid.AddChild(n); grid.AddChild(Ui.Text(l.Label, 12.5, Ui.Ink));
        }
        kids.Add(grid);
        if (d.Citadel && d.CitadelX is int cx && d.CitadelY is int cy && s.players[ME].explored[Meridian.Core.Engine.idx(s, cx, cy)] != 0)
            kids.Add(Ui.Margin(Ui.Flow(Ui.Btn(T.deep.showCitadel, "act", () => { closeOverlay(); centre(cx, cy); select(Sel.Tile(Meridian.Core.Engine.idx(s, cx, cy))); }, "show-citadel")), 0, 6));
        Ui.Fill(sh.Body, kids);
        ShowPanel(sh);
    }
}

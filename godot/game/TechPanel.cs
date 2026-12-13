// The research tree (match.ts openTech): five tiers of techs joined by lines, with what only this race gets marked on the tech that unlocks it.
using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Meridian.Core;
using static Meridian.Core.Engine;

namespace Meridian.Game;

/// The lines of the research tree, drawn behind its buttons (the page's svg.techlines).
public partial class TechLines : Control
{
    /// kind: "" | done | plan
    public readonly List<(Vector2 a, Vector2 b, string kind)> Lines = new();
    public TechLines() { MouseFilter = MouseFilterEnum.Ignore; }
    public override void _Draw()
    {
        float bend = Ui.Px(24);
        foreach (string pass in new[] { "", "done", "plan" }) // brighter lines over duller ones
            foreach (var (a, b, kind) in Lines)
            {
                if (kind != pass) continue;
                var pts = new Vector2[21];
                Vector2 c1 = a + new Vector2(bend, 0), c2 = b - new Vector2(bend, 0);
                for (int k = 0; k <= 20; k++) pts[k] = a.BezierInterpolate(c1, c2, b, k / 20f);
                DrawPolyline(pts, kind == "plan" ? Ui.Gold : kind == "done" ? Ui.Good : Ui.Line, kind == "plan" ? 2.5f : 1.5f, true);
            }
    }
}

public partial class MatchScreen
{
    void openTech()
    {
        if (busy) return;
        casting = null;
        Sfx.tap();
        var p = s.players[ME];
        var avail = new HashSet<string>(availableTechs(s, ME));
        double per = Math.Max(1, income(s, ME).lore);
        var plan = new[] { p.research }.Concat(p.path).Where((x) => Y(x)).Select((x) => x!).ToList();
        // the page's 168 x 112 cells, widened: on a desktop window the whole tree fits without scrolling
        float CW = Ui.Px(256), RH = Ui.Px(79), PAD = Ui.Px(8), TOP = Ui.Px(24), GAP = Ui.Px(20);
        // what this race gets that others do not, by the research that unlocks it
        var race = RACES[p.race];
        var own = new Dictionary<string, List<(string name, string note)>>();
        void mark(string? tech, string name, string note) { string key = tech ?? ""; if (!own.TryGetValue(key, out var l)) own[key] = l = new(); l.Add((name, note)); }
        foreach (var (k, o) in race.units) mark(UNITS[k].tech, o.name, o.note);
        mark(BUILDINGS[race.building.replaces].tech, race.building.name, T.match.techReplaces(BUILDINGS[race.building.replaces].name, race.building.desc));
        var pos = new Dictionary<string, Vector2>();
        int rows = 0;
        for (int tier = 1; tier <= 5; tier++)
        {
            var inTier = TECH_LIST.Where((t) => t.tier == tier).ToList();
            for (int row = 0; row < inTier.Count; row++) pos[inTier[row].id] = new Vector2((tier - 1) * CW + PAD, row * RH + TOP);
            rows = Math.Max(rows, inTier.Count);
        }
        var treeSize = new Vector2(5 * CW + PAD, rows * RH + TOP + Ui.Px(4));
        var tree = new Control { Name = "techtree", CustomMinimumSize = treeSize, MouseFilter = MouseFilterEnum.Pass };
        var lines = new TechLines { Size = treeSize };
        float nodeW = CW - GAP, nodeH = RH - Ui.Px(7);
        foreach (var t in TECH_LIST)
            foreach (string r in t.requires)
            {
                Vector2 a = pos[r], b = pos[t.id];
                lines.Lines.Add((new Vector2(a.X + nodeW, a.Y + nodeH / 2), new Vector2(b.X, b.Y + nodeH / 2),
                    plan.Contains(t.id) && (p.techs.Contains(r) || plan.Contains(r)) ? "plan" : p.techs.Contains(t.id) ? "done" : ""));
            }
        tree.AddChild(lines);
        for (int tier = 1; tier <= 5; tier++)
        {
            var l = Ui.Text(T.match.tier(tier).ToUpperInvariant(), 11, Ui.Ink2, 600, false, false);
            l.Position = new Vector2((tier - 1) * CW + PAD, Ui.Px(5));
            tree.AddChild(l);
        }
        foreach (var t in TECH_LIST)
        {
            bool known = p.techs.Contains(t.id), cur = p.research == t.id, can = avail.Contains(t.id);
            int q = plan.IndexOf(t.id);
            var path = known ? new List<string>() : techPath(s, ME, t.id);
            double total = path.Sum((id) => techCost(id)) - (path.Count > 0 && (path[0] == p.research || !Y(p.research)) ? p.lore : 0);
            if (path.Count == 0 && !Y(p.research)) total -= p.lore;
            string label = known ? T.match.known : cur ? $"{T.match.researching} · {T.match.turns(Math.Max(1, Math.Ceiling((techCost(t.id) - p.lore) / per)))}"
                : q > 0 ? T.match.queued(q) : $"{N(techCost(t.id))} · {T.match.turns(Math.Max(1, Math.Ceiling(total / per)))}";
            string cls = known ? "known" : cur ? "current" : q > 0 ? "queued" : can ? "open" : "locked";
            Color bg = cls switch { "known" => Ui.C("#2f4a33"), "current" => Ui.C("#e4b854"), "queued" => Ui.C("#5a4a22"), "open" => Ui.Card2, _ => Ui.Face };
            Color border = cls switch { "known" => Ui.C("#4f7f3a"), "open" => Ui.Lit, _ => Ui.Edge };
            Color ink = cls == "current" ? Ui.LitInk : Ui.Ink, quiet = cls == "current" ? Ui.C("#5a4718") : Ui.Ink2;
            var node = new Tap(bg, border, 8, 7, 4, cls == "open" ? 2 : 1) { Name = $"tech-{t.id}", Position = pos[t.id], Size = new Vector2(nodeW, nodeH), ClipContents = true };
            var col = Ui.Col(0, Ui.Clip(t.name, 13, ink, 700), Ui.Clip(t.unlocks, 11.5, quiet));
            var tips = new List<string> { t.unlocks };
            if (own.TryGetValue(t.id, out var mine))
                foreach (var o in mine)
                {
                    var star = Ui.Text($"★ {o.name}", 11, cls == "current" ? Ui.C("#4a3a12") : Ui.Todo, 700, false, false);
                    col.AddChild(Ui.Row(4, star, Ui.Clip(o.note, 11, quiet)));
                    tips.Add($"★ {o.name}: {o.note}");
                }
            col.AddChild(new Control { SizeFlagsVertical = SizeFlags.ExpandFill, MouseFilter = MouseFilterEnum.Ignore });
            col.AddChild(Ui.Clip(label, 11.5, cls == "known" ? Ui.Good : ink, 600));
            node.AddChild(col);
            node.TooltipText = string.Join("\n", tips);
            if (cls == "locked") node.Modulate = new Color(1, 1, 1, 0.55f);
            node.Pressed += () => { if (known) return; if (act(new Act { type = "research", tech = t.id })) { openTech(); refreshBars(); } };
            tree.AddChild(node);
        }

        float keepH = 0, keepV = 0;
        if (shell?.Kind == "tech" && shell.Root.FindChild("techscroll", true, false) is ScrollContainer old) { keepH = old.ScrollHorizontal; keepV = old.ScrollVertical; }
        var sh = MakeShell("tech", T.match.techTitle, Ui.Btn(T.match.close, "act", closeOverlay, "close-tech"), 900);
        var banked = Ui.Text(T.match.techProgress(p.lore, income(s, ME).lore), 15, Ui.Ink2, 400, false, false); banked.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        sh.Head.AddChild(banked); sh.Head.MoveChild(banked, 1);
        var raceLine = Ui.Row(5, Ui.Text($"★ {T.match.techOwn(race.name)}", 12, Ui.Todo, 700, false, false));
        raceLine.Name = "tech-race";
        if (own.TryGetValue("", out var start) && start.Count > 0) raceLine.AddChild(Ui.Text(T.match.techStart(start.Select((o) => $"{o.name} ({o.note})")), 12, Ui.Ink2));
        sh.Top.AddChild(raceLine);
        // the tree scrolls both ways inside its own frame when the window is too small for it
        var frame = new PanelContainer { SizeFlagsVertical = SizeFlags.ExpandFill };
        frame.AddThemeStyleboxOverride("panel", Ui.Box(Ui.Paper2, Ui.Line, 8, 1, 2, 2));
        var scroll = new ScrollContainer { Name = "techscroll", SizeFlagsVertical = SizeFlags.ExpandFill, SizeFlagsHorizontal = SizeFlags.ExpandFill };
        scroll.AddChild(tree);
        frame.AddChild(scroll);
        var holder = sh.Scroll.GetParent();
        holder.RemoveChild(sh.Scroll); sh.Scroll.QueueFree();
        holder.AddChild(frame);
        ShowPanel(sh);
        var chrome = sh.Root.GetCombinedMinimumSize();
        sh.Wanted = new Vector2(treeSize.X + Ui.Px(16) * 2 + Ui.Px(2) * 2 + 2 + Ui.Px(12), treeSize.Y + chrome.Y + Ui.Px(2) * 2 + 2 + Ui.Px(12));
        PlacePanel();
        if (keepH != 0 || keepV != 0) { scroll.ScrollHorizontal = (int)keepH; scroll.ScrollVertical = (int)keepV; }
    }
}

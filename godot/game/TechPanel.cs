// The two trees, research (paid with lore) and traditions (paid with culture): five tiers of cards in columns, joined by lines
// to what each needs; on the research tree, what only this race gets is marked on the tech that unlocks it.
using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Meridian.Core;
using static Meridian.Core.Engine;

namespace Meridian.Game;

/// The lines of the research tree, drawn behind its cards. Each is a run of points: curves across the gaps between columns, straight along the lanes between rows.
public partial class TechLines : Control
{
    /// kind: "" | done | plan
    public readonly List<(Vector2[] pts, string kind)> Lines = new();
    public TechLines() { MouseFilter = MouseFilterEnum.Ignore; }
    /// A line from `a` to `b` by way of `mid`: pairs of points, each pair a straight run the line must follow.
    public void Join(Vector2 a, Vector2 b, List<(Vector2 from, Vector2 to)> mid, string kind)
    {
        var pts = new List<Vector2>();
        void curve(Vector2 p, Vector2 q)
        {
            float bend = (q.X - p.X) * 0.5f;
            Vector2 c1 = p + new Vector2(bend, 0), c2 = q - new Vector2(bend, 0);
            for (int k = 0; k <= 14; k++) pts.Add(p.BezierInterpolate(c1, c2, q, k / 14f));
        }
        var at = a;
        foreach (var (from, to) in mid) { curve(at, from); at = to; }
        curve(at, b);
        Lines.Add((pts.ToArray(), kind));
    }
    public override void _Draw()
    {
        foreach (string pass in new[] { "", "done", "plan" }) // brighter lines over duller ones
            foreach (var (pts, kind) in Lines)
            {
                if (kind != pass) continue;
                Color c = kind == "plan" ? Ui.Lit : kind == "done" ? Ui.Good.Lerp(Ui.PanelBg, 0.35f) : Ui.Edge.Lerp(Ui.Ink2, 0.25f);
                DrawPolyline(pts, c, kind == "plan" ? 2.5f : 1.6f, true);
                DrawCircle(pts[^1], kind == "plan" ? 3.5f : 2.6f, c);
            }
    }
}

public partial class MatchScreen
{
    void openTech() => openTree(false);
    void openTraditions() => openTree(true);
    void openTree(bool trad)
    {
        if (busy) return;
        casting = null;
        Sfx.tap();
        var p = s.players[ME];
        // the two trees differ only in what they are made of
        var LIST = trad ? TRADITION_LIST : TECH_LIST;
        var BYID = trad ? TRADITIONS : TECHS;
        var COST = trad ? TRADITION_COST : TECH_COST;
        double costOf(string id) => trad ? traditionCostFor(s, ME, id) : techCostFor(s, ME, id);
        var knownList = trad ? p.traditions : p.techs;
        string? curId = trad ? p.tradition : p.research;
        double bank = trad ? p.culture : p.lore;
        string pool = trad ? "culture" : "lore", kind = trad ? "trad" : "tech";
        List<string> pathTo(string id) => trad ? traditionPath(s, ME, id) : techPath(s, ME, id);
        var avail = new HashSet<string>(trad ? availableTraditions(s, ME) : availableTechs(s, ME));
        double per = Math.Max(1, trad ? income(s, ME).culture : income(s, ME).lore);
        var plan = new[] { curId }.Concat(trad ? p.tradPath : p.path).Where((x) => Y(x)).Select((x) => x!).ToList();
        // what this race gets that others do not, by the research that unlocks it
        var race = RACES[p.race];
        var own = new Dictionary<string, List<(string name, string note)>>();
        void mark(string? tech, string name, string note) { string key = tech ?? ""; if (!own.TryGetValue(key, out var l)) own[key] = l = new(); l.Add((name, note)); }
        if (!trad)
        {
            foreach (var (k, o) in race.units) if (UNITS[k].spellTier == null) mark(UNITS[k].tech, o.name, o.note);
            mark(BUILDINGS[race.building.replaces].tech, race.building.name, T.match.techReplaces(BUILDINGS[race.building.replaces].name, race.building.desc));
        }

        // which row each card sits on: by the rows of what it needs and of what needs it, so the lines run as straight as they can
        const int TIERS = 5;
        var tiers = Enumerable.Range(1, TIERS).Select((n) => LIST.Where((t) => t.tier == n).ToList()).ToList();
        var rowOf = new Dictionary<string, double>();
        foreach (var list in tiers) for (int r = 0; r < list.Count; r++) rowOf[list[r].id] = r;
        var needed = LIST.ToDictionary((t) => t.id, (t) => LIST.Where((x) => x.requires.Contains(t.id)).Select((x) => x.id).ToList());
        void settle(int tier, Func<TechDef, List<string>> near)
        {
            var list = tiers[tier];
            var want = list.ToDictionary((t) => t.id, (t) => { var n = near(t); return n.Count > 0 ? n.Average((id) => rowOf[id]) : rowOf[t.id]; });
            var sorted = list.OrderBy((t) => want[t.id]).ThenBy((t) => rowOf[t.id]).ToList();
            for (int r = 0; r < sorted.Count; r++) rowOf[sorted[r].id] = r;
            tiers[tier] = sorted;
        }
        for (int sweep = 0; sweep < 3; sweep++)
        {
            for (int k = 1; k < TIERS; k++) settle(k, (t) => t.requires.ToList());
            for (int k = TIERS - 2; k >= 0; k--) settle(k, (t) => needed[t.id]);
        }
        for (int k = 1; k < TIERS; k++) settle(k, (t) => t.requires.ToList());
        int rows = tiers.Max((l) => l.Count);

        // the cards are sized so that the whole tree fits a desktop window; on a smaller one it scrolls
        float PAD = Ui.Px(10), TOP = Ui.Px(30), GAP = Ui.Px(26);
        float CW = Math.Clamp((Size.X - Ui.Px(14) * 2 - Ui.Px(16) * 2 - Ui.Px(22) - PAD) / TIERS, Ui.Px(232), Ui.Px(300));
        float RH = Math.Clamp((Size.Y - Ui.Px(14) * 2 - Ui.Px(150) - TOP) / rows, Ui.Px(68), Ui.Px(90));
        float nodeW = CW - GAP, nodeH = RH - Ui.Px(10);
        var pos = new Dictionary<string, Vector2>();
        foreach (var t in LIST) pos[t.id] = new Vector2((t.tier - 1) * CW + PAD, (float)rowOf[t.id] * RH + TOP);
        var treeSize = new Vector2(TIERS * CW + PAD - GAP + PAD, rows * RH + TOP + Ui.Px(2));
        var tree = new Control { Name = trad ? "tradtree" : "techtree", CustomMinimumSize = treeSize, MouseFilter = MouseFilterEnum.Pass };
        var lines = new TechLines { Size = treeSize };
        int lane = 0;
        foreach (var t in LIST)
            foreach (string r in t.requires)
            {
                Vector2 a = pos[r] + new Vector2(nodeW, nodeH / 2), b = pos[t.id] + new Vector2(0, nodeH / 2);
                // a line that skips a column runs along the lane between two rows of it
                var mid = new List<(Vector2, Vector2)>();
                int from = BYID[r].tier, to = t.tier;
                for (int m = from + 1; m < to; m++)
                {
                    float f = (m - from) / (float)(to - from), y = a.Y + (b.Y - a.Y) * f;
                    int gap = Math.Clamp((int)Math.Round((y - TOP + (RH - nodeH) / 2) / RH), 0, rows);
                    float ly = TOP + gap * RH - (RH - nodeH) / 2 + ((lane++ % 3) - 1) * 2.5f, x = (m - 1) * CW + PAD;
                    mid.Add((new Vector2(x - GAP * 0.2f, ly), new Vector2(x + nodeW + GAP * 0.2f, ly)));
                }
                lines.Join(a, b, mid, plan.Contains(t.id) && (knownList.Contains(r) || plan.Contains(r)) ? "plan" : knownList.Contains(r) && knownList.Contains(t.id) ? "done" : "");
            }
        tree.AddChild(lines);
        for (int tier = 1; tier <= TIERS; tier++)
        {
            var head = Ui.Row(6, Ui.Text(T.match.tier(tier).ToUpperInvariant(), 11, Ui.Ink2, 700, false, false),
                Ui.Chip(pool, N(COST[tier]), trad ? T.match.tradCostTip(COST[tier]) : T.match.techCostTip(COST[tier]), Ui.Ink2, 11, 11, true));
            head.Position = new Vector2((tier - 1) * CW + PAD + Ui.Px(2), Ui.Px(6));
            tree.AddChild(head);
        }
        foreach (var t in LIST)
        {
            bool known = knownList.Contains(t.id), cur = curId == t.id, can = avail.Contains(t.id);
            int q = plan.IndexOf(t.id);
            var path = known ? new List<string>() : pathTo(t.id);
            double total = path.Sum((id) => costOf(id)) - (path.Count > 0 && (path[0] == curId || !Y(curId)) ? bank : 0);
            if (path.Count == 0 && !Y(curId)) total -= bank;
            double turns = cur ? Math.Max(1, Math.Ceiling((costOf(t.id) - bank) / per)) : Math.Max(1, Math.Ceiling(total / per));
            string label = known ? (trad ? T.match.tradDone : T.match.known) : cur ? $"{(trad ? T.match.following : T.match.researching)} · {T.match.turns(turns)}"
                : q > 0 ? T.match.queued(q) : $"{N(costOf(t.id))} · {T.match.turns(turns)}";
            string cls = known ? "known" : cur ? "current" : q > 0 ? "queued" : can ? "open" : "locked";
            Color bg = cls switch { "known" => Ui.Face.Lerp(Ui.Good, 0.16f), "current" => Ui.Card2.Lerp(Ui.Lit, 0.14f), "queued" => Ui.Card2.Lerp(Ui.Lit, 0.06f), "open" => Ui.Card2, _ => Ui.Well };
            Color border = cls switch { "known" => Ui.Good.Lerp(Ui.PanelBg, 0.45f), "current" => Ui.Lit, "queued" => Ui.Lit.Lerp(Ui.PanelBg, 0.4f), "open" => Ui.Trim, _ => Ui.Line };
            Color ink = cls == "locked" ? UiTheme.Legible(Ui.Ink2, 4.6, bg) : UiTheme.Legible(Ui.Ink, 7, bg), quiet = UiTheme.Legible(Ui.Ink2, 4.6, bg);
            Color mark2 = cls == "known" ? UiTheme.Legible(Ui.Good, 4.6, bg) : cls == "locked" ? quiet : UiTheme.Legible(Ui.Lit, 4.6, bg);
            var node = new Tap(bg, border, 9, 8, 6, cls == "current" ? 2 : 1) { Name = $"{kind}-{t.id}", Position = pos[t.id], Size = new Vector2(nodeW, nodeH), ClipContents = true };
            // the picture, in a well of its own
            var well = new PanelContainer { MouseFilter = MouseFilterEnum.Ignore, SizeFlagsVertical = SizeFlags.ShrinkBegin, CustomMinimumSize = new Vector2(Ui.Px(34), Ui.Px(34)) };
            well.AddThemeStyleboxOverride("panel", Ui.Box(cls == "known" ? Ui.Good.Lerp(Ui.PanelBg, 0.55f) : cls == "current" ? Ui.Lit : Ui.PanelBg, border, 9, 1, 0, 0));
            well.AddChild(new IconView(trad ? Icons.TRADITION_ICON.GetValueOrDefault(t.id, "records") : Icons.TECH_ICON.GetValueOrDefault(t.id, "flask"), 20, cls == "current" ? Ui.LitInk : cls == "locked" ? quiet : Ui.Ink, true) { SizeFlagsHorizontal = SizeFlags.ShrinkCenter, SizeFlagsVertical = SizeFlags.ShrinkCenter });
            // its name, and at the right what state it is in
            Control state = cls switch
            {
                "known" => new IconView("check", 13, mark2, true),
                "current" => Ui.Row(3, new IconView("hourglass", 11, mark2, true), Ui.Text(N(turns), 11.5, mark2, 700, false, false)),
                "queued" => Ui.Text($"#{q}", 11.5, mark2, 700, false, false),
                "locked" => Ui.Row(3, new IconView("lock", 11, quiet, true), Ui.Text(N(turns), 11.5, quiet, 600, false, false)),
                _ => Ui.Row(3, new IconView("hourglass", 11, mark2, true), Ui.Text(N(turns), 11.5, mark2, 700, false, false)),
            };
            state.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            var name = Ui.Clip(t.name, 13.5, ink, 700); name.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            var col = Ui.Col(0, Ui.Row(6, name, state));
            col.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            var tips = new List<string> { t.name, label, T.match.techUnlocks(t.unlocks) };
            own.TryGetValue(t.id, out var mine);
            // the deed that boosts it, until it is known: lit once done
            bool boost = !known && BOOST_BY_ID.ContainsKey(t.id), done = boost && boosted(s, ME, t.id);
            var what = Ui.Text(t.unlocks, 11.5, quiet); what.MaxLinesVisible = boost ? 1 : 2; what.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis; what.AddThemeConstantOverride("line_spacing", 0);
            what.CustomMinimumSize = new Vector2(Ui.Px(40), (float)Math.Ceiling(what.GetThemeFont("font").GetHeight(Ui.Px(11.5)) * what.MaxLinesVisible));
            // what only this race gets stands in place of the unlocks line (which stays in the tooltip)
            if (mine == null || known) col.AddChild(what);
            if (mine != null && !known)
                foreach (var o in mine)
                {
                    var line = Ui.Row(4, new IconView("star", 11, mark2, true) { SizeFlagsVertical = SizeFlags.ShrinkCenter }, Ui.Text(o.name, 11.5, mark2, 700, false, false), Ui.Clip(o.note, 11.5, quiet));
                    line.GetChild<Control>(2).SizeFlagsHorizontal = SizeFlags.ExpandFill;
                    col.AddChild(line);
                    tips.Add($"{T.match.techOnly(race.name)} {o.name}: {o.note}");
                }
            if (boost)
            {
                Color bc = done ? UiTheme.Legible(Ui.Good, 4.6, bg) : quiet;
                var bl = Ui.Row(4, new IconView(done ? "check" : "bolt", 11, bc, true) { SizeFlagsVertical = SizeFlags.ShrinkCenter }, Ui.Clip(done ? T.match.boosted : BOOST_BY_ID[t.id].text, 11.5, bc));
                bl.Name = "boost"; bl.GetChild<Control>(1).SizeFlagsHorizontal = SizeFlags.ExpandFill;
                col.AddChild(bl);
                tips.Add(done ? T.match.boostedTip(trad) : T.match.boostTip(BOOST_BY_ID[t.id].text, trad));
            }
            if (t.requires.Count > 0) tips.Add(T.match.techNeeds(t.requires.Select((r) => BYID[r].name)));
            var body = Ui.Row(9, well, col);
            if (cur)
            {
                var stack = Ui.Col(3, body, new Bar(bank / Math.Max(1, costOf(t.id)), Ui.Lit, 0, 4) { Name = "progress" });
                body.SizeFlagsVertical = SizeFlags.ExpandFill;
                node.AddChild(stack);
            }
            else node.AddChild(body);
            node.TooltipText = string.Join("\n", tips);
            node.Pressed += () => { if (known) return; if (act(trad ? new Act { type = "tradition", tradition = t.id } : new Act { type = "research", tech = t.id })) { openTree(trad); refreshBars(); } };
            tree.AddChild(node);
        }

        float keepH = 0, keepV = 0;
        if (shell?.Kind == kind && shell.Root.FindChild($"{kind}scroll", true, false) is ScrollContainer old) { keepH = old.ScrollHorizontal; keepV = old.ScrollVertical; }
        var sh = MakeShell(kind, trad ? T.match.tradTitle : T.match.techTitle, CloseBtn($"close-{kind}", closeOverlay), 900);
        var banked = Ui.Chip(pool, trad ? T.match.tradProgress(p.culture, income(s, ME).culture) : T.match.techProgress(p.lore, income(s, ME).lore), null, Ui.Ink2, 14, 16); banked.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        sh.Head.AddChild(banked); sh.Head.MoveChild(banked, 1);
        // what the marks mean, and what this race alone gets
        Control legend(Color bg, Color border, string text)
        {
            var sw = new Panel { CustomMinimumSize = new Vector2(Ui.Px(13), Ui.Px(13)), SizeFlagsVertical = SizeFlags.ShrinkCenter, MouseFilter = MouseFilterEnum.Ignore };
            sw.AddThemeStyleboxOverride("panel", Ui.Box(bg, border, 4, 2, 0, 0));
            return Ui.Row(5, sw, Ui.Text(text, 12, Ui.Ink2, 400, false, false));
        }
        var raceLine = trad ? Ui.Row(5, Ui.Text(T.match.tradInfo, 12, Ui.Ink2, 400, false, false))
            : Ui.Row(5, new IconView("star", 13, Ui.Lit, true) { SizeFlagsVertical = SizeFlags.ShrinkCenter }, Ui.Text(T.match.techOwn(race.name), 12, Ui.Lit, 700, false, false));
        raceLine.Name = "tech-race";
        if (own.TryGetValue("", out var start) && start.Count > 0) { var st = Ui.Clip(T.match.techStart(start.Select((o) => $"{o.name} ({o.note})")), 12, Ui.Ink2); st.SizeFlagsHorizontal = SizeFlags.ExpandFill; st.TooltipText = st.Text; st.MouseFilter = MouseFilterEnum.Stop; raceLine.AddChild(st); }
        raceLine.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        var key = Ui.Row(14, raceLine,
            legend(Ui.Face.Lerp(Ui.Good, 0.16f), Ui.Good.Lerp(Ui.PanelBg, 0.45f), trad ? T.match.tradDone : T.match.known),
            legend(Ui.Card2.Lerp(Ui.Lit, 0.14f), Ui.Lit, trad ? T.match.following : T.match.researching),
            legend(Ui.Card2, Ui.Trim, trad ? T.match.tradOpen : T.match.techOpen),
            legend(Ui.Well, Ui.Line, trad ? T.match.tradLocked : T.match.techLocked));
        key.Name = $"{kind}key";
        sh.Top.AddChild(key);
        // the tree scrolls both ways inside its own frame when the window is too small for it
        var frame = new PanelContainer { SizeFlagsVertical = SizeFlags.ExpandFill };
        frame.AddThemeStyleboxOverride("panel", Ui.Box(Ui.Paper2, Ui.Line, 8, 1, 2, 2));
        var scroll = new ScrollContainer { Name = $"{kind}scroll", SizeFlagsVertical = SizeFlags.ExpandFill, SizeFlagsHorizontal = SizeFlags.ExpandFill };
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

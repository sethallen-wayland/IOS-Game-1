// The two trees, research (paid with lore) and traditions (paid with culture): tiers as bands running left to right, each a few columns of cards, joined by lines
// to what each needs; on the research tree, what only this race gets is marked on the tech that unlocks it.
using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Meridian.Core;
using static Meridian.Core.Engine;

namespace Meridian.Game;

/// The lines of the research tree, drawn behind its cards: each a run of straight legs at right angles, its corners rounded.
public partial class TechLines : Control
{
    /// kind: "" | done | plan
    public readonly List<(Vector2[] pts, string kind)> Lines = new();
    public TechLines() { MouseFilter = MouseFilterEnum.Ignore; }
    /// A line through these corners, in order.
    public void Join(IList<Vector2> corners, string kind)
    {
        var c = new List<Vector2>();
        foreach (var q in corners) if (c.Count == 0 || c[^1].DistanceTo(q) > 0.5f) c.Add(q);
        // drop the corners that do not turn
        for (int i = c.Count - 2; i >= 1; i--)
        {
            Vector2 u = c[i] - c[i - 1], v = c[i + 1] - c[i];
            if (Math.Abs(u.Cross(v)) < 0.01f && u.Dot(v) > 0) c.RemoveAt(i);
        }
        var pts = new List<Vector2> { c[0] };
        float round = Ui.Px(9);
        for (int i = 1; i < c.Count - 1; i++)
        {
            Vector2 a = c[i - 1], p = c[i], b = c[i + 1];
            float r = Math.Min(round, Math.Min(p.DistanceTo(a), p.DistanceTo(b)) / 2);
            Vector2 s0 = p + (a - p).Normalized() * r, s1 = p + (b - p).Normalized() * r;
            for (int k = 0; k <= 6; k++)
            {
                float f = k / 6f;
                pts.Add(s0.Lerp(p, f).Lerp(p.Lerp(s1, f), f));
            }
        }
        if (c.Count > 1) pts.Add(c[^1]);
        if (pts.Count >= 2) Lines.Add((pts.ToArray(), kind));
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

/// The ground of a tree: dragging it scrolls the tree, and the wheel scrolls it sideways when it does not scroll up and down.
public partial class TechCanvas : Control
{
    bool dragging;
    ScrollContainer? Scroll => GetParent() as ScrollContainer;
    public TechCanvas() { MouseFilter = MouseFilterEnum.Pass; MouseDefaultCursorShape = CursorShape.Drag; }
    public override void _GuiInput(InputEvent e)
    {
        if (e is InputEventMouseButton mb && mb.ButtonIndex == MouseButton.Left) { dragging = mb.Pressed; AcceptEvent(); }
        else if (e is InputEventMouseMotion mm && dragging && Scroll is { } sc)
        {
            sc.ScrollHorizontal -= (int)Math.Round(mm.Relative.X); sc.ScrollVertical -= (int)Math.Round(mm.Relative.Y);
            AcceptEvent();
        }
    }
    public override void _Input(InputEvent e)
    {
        if (e is not InputEventMouseButton { Pressed: true } mb || mb.ShiftPressed || !IsVisibleInTree() || Scroll is not { } sc) return;
        if (mb.ButtonIndex is not (MouseButton.WheelUp or MouseButton.WheelDown)) return;
        if (sc.GetVScrollBar().Visible || !sc.GetGlobalRect().HasPoint(mb.GlobalPosition)) return;
        sc.ScrollHorizontal += (mb.ButtonIndex == MouseButton.WheelDown ? 1 : -1) * Ui.Px(110);
        GetViewport().SetInputAsHandled();
    }
}

public partial class MatchScreen
{
    void openTech() => openCircles();
    void openTraditions() => openSpellTree(); // the traditions are gone: the key and the notices that led there open the spells

    /// Traditions completed since the person last looked, waiting to be shown: each opens policy cards, a government or a slot.
    readonly List<string> civicsWaiting = new();
    /// Notes the traditions the news says were completed, to bring the person to the tree once nothing else is showing.
    void NoteNewCivics(List<LogEntry> news)
    {
        foreach (var l in news)
        {
            if (!l.text.StartsWith("Tradition completed: ")) continue;
            var t = TRADITION_LIST.FirstOrDefault((x) => l.text.StartsWith($"Tradition completed: {x.name}."));
            if (t != null && !civicsWaiting.Contains(t.id)) civicsWaiting.Add(t.id);
        }
    }
    /// A new tradition brings the person to the traditions tree, with what it opened at the top, as soon as no other sheet
    /// (news, a first contact) is up. Called at the start of a turn and after every refresh, so it follows those sheets.
    void ShowNewCivics()
    {
        if (civicsWaiting.Count == 0 || Autoplay) { civicsWaiting.Clear(); return; }
        if (shell != null || overlay.Visible || busy || !myTurn() || s.over) return;
        var fresh = civicsWaiting.Where((id) => s.players[ME].traditions.Contains(id)).ToList();
        civicsWaiting.Clear();
        if (fresh.Count > 0) openTree(true, fresh);
    }

    void openTree(bool trad, List<string>? fresh = null)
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
            // the race's own special unit, on the tech that unlocks it
            foreach (var (k, d) in UNITS) if (d.special && d.onlyRace == p.race) mark(d.tech, d.name, T.match.specialUnit(d.note ?? ""));
            mark(BUILDINGS[race.building.replaces].tech, race.building.name, T.match.techReplaces(BUILDINGS[race.building.replaces].name, race.building.desc));
        }

        // the frame first, without the tree, so the tree can be laid out to fill the height it leaves
        bool reopen = false; float keepH = 0, keepV = 0;
        if (shell?.Kind == kind && shell.Root.FindChild($"{kind}scroll", true, false) is ScrollContainer old) { reopen = true; keepH = old.ScrollHorizontal; keepV = old.ScrollVertical; }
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
        // brought here by a tradition just completed: what it opened, and the way to put it to use
        if (trad && fresh != null && fresh.Count > 0)
        {
            var newLines = Ui.Col(2, fresh.Select((id) => (Control?)Ui.Text(T.match.civicNew(BYID[id].name, BYID[id].unlocks), 13.5, Ui.Ink, 600)).ToArray());
            newLines.SizeFlagsHorizontal = SizeFlags.ExpandFill; newLines.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            var go = Ui.Btn(T.match.civicGo, "primary", () => openRealm(false, "government"), "civic-go");
            go.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            var band = new PanelContainer { Name = "civic-new" };
            band.AddThemeStyleboxOverride("panel", Ui.Box(Ui.Card2.Lerp(Ui.Gold, 0.12f), Ui.Gold, 8, 1, 10, 6));
            band.AddChild(Ui.Row(10, new IconView("government", 20, Ui.Gold, true) { SizeFlagsVertical = SizeFlags.ShrinkCenter }, newLines, go));
            sh.Top.AddChild(band);
        }
        sh.Top.AddChild(key);
        // the tree scrolls sideways inside its own frame, age after age, like a long scroll unrolled
        var frame = new PanelContainer { SizeFlagsVertical = SizeFlags.ExpandFill };
        frame.AddThemeStyleboxOverride("panel", Ui.Box(Ui.Paper2, Ui.Line, 8, 1, 2, 2));
        var scroll = new ScrollContainer { Name = $"{kind}scroll", SizeFlagsVertical = SizeFlags.ExpandFill, SizeFlagsHorizontal = SizeFlags.ExpandFill };
        frame.AddChild(scroll);
        var holder = sh.Scroll.GetParent();
        holder.RemoveChild(sh.Scroll); sh.Scroll.QueueFree();
        holder.AddChild(frame);
        ShowPanel(sh);
        var chrome = sh.Root.GetCombinedMinimumSize();
        float BAR = Ui.Px(14); // the sideways scroll bar under the tree
        float availH = Size.Y - Ui.Px(14) * 2 - chrome.Y - BAR - 4;

        // the tiers run left to right as bands; a band is as many columns wide as it needs so that no column is crowded
        int TIERS = Math.Max(1, LIST.Max((t) => t.tier));
        var tiers = Enumerable.Range(1, TIERS).Select((n) => LIST.Where((t) => t.tier == n).ToList()).ToList();
        var needed = LIST.ToDictionary((t) => t.id, (t) => LIST.Where((x) => x.requires.Contains(t.id)).Select((x) => x.id).ToList());
        var reqs = LIST.ToDictionary((t) => t.id, (t) => t.requires.Where((r) => BYID.ContainsKey(r) && BYID[r].tier <= t.tier && r != t.id).ToList());
        // how deep in a chain within its own tier a card is, from the front and from the back
        var depthMemo = new Dictionary<string, int>(); var heightMemo = new Dictionary<string, int>();
        int depth(string id, int guard = 0) => depthMemo.TryGetValue(id, out int d) ? d : depthMemo[id] = guard > 40 ? 0
            : reqs[id].Where((r) => BYID[r].tier == BYID[id].tier).Select((r) => depth(r, guard + 1) + 1).DefaultIfEmpty(0).Max();
        int height(string id, int guard = 0) => heightMemo.TryGetValue(id, out int h) ? h : heightMemo[id] = guard > 40 ? 0
            : needed[id].Where((x) => BYID[x].tier == BYID[id].tier && reqs[x].Contains(id)).Select((x) => height(x, guard + 1) + 1).DefaultIfEmpty(0).Max();

        const float TOPCSS = 44;
        float TOP = Ui.Px(TOPCSS), minPitch = Ui.Px(78), maxPitch = Ui.Px(118);
        int biggest = tiers.Max((l) => l.Count);
        int R = Math.Clamp((int)Math.Floor((availH - TOP - Ui.Px(8) + Ui.Px(18)) / minPitch), 3, 7);
        R = Math.Max(1, Math.Min(R, biggest));
        var colOf = new Dictionary<string, int>();
        var tierFrom = new int[TIERS + 1]; var tierCols = new int[TIERS + 1];
        int NC = 0;
        for (int k = 0; k < TIERS; k++)
        {
            var list = tiers[k];
            tierFrom[k + 1] = NC;
            if (list.Count == 0) { tierCols[k + 1] = 0; continue; }
            int deepest = list.Max((t) => depth(t.id));
            int C = Math.Max(deepest + 1, (int)Math.Ceiling(list.Count / (double)R));
            int cap = Math.Min(R, (int)Math.Ceiling(list.Count / (double)C));
            var fill = new int[C];
            // a card leans later the more there is that needs it (its lines out shorten) and earlier the more it needs
            foreach (var t in list.OrderBy((t) => depth(t.id)).ThenBy((t) => C - 1 - height(t.id) - depth(t.id))
                         .ThenBy((t) => needed[t.id].Count(x => BYID[x].tier > t.tier) - reqs[t.id].Count).ThenBy((t) => LIST.IndexOf(t)))
            {
                int lo = depth(t.id), hi = Math.Max(lo, C - 1 - height(t.id));
                foreach (string r in reqs[t.id]) if (BYID[r].tier == t.tier && colOf.TryGetValue(r, out int rc)) lo = Math.Max(lo, rc - NC + 1);
                lo = Math.Min(lo, C - 1); hi = Math.Clamp(hi, lo, C - 1);
                int at = -1;
                for (int c = lo; c <= hi && at < 0; c++) if (fill[c] < cap) at = c;
                for (int c = lo; c <= hi && at < 0; c++) if (fill[c] < R) at = c;
                if (at < 0) at = lo;
                fill[at]++;
                colOf[t.id] = NC + at;
            }
            tierCols[k + 1] = C;
            NC += C;
        }
        // then trade places within each tier while that shortens the lines that skip columns
        var links = LIST.SelectMany((t) => reqs[t.id].Select((r) => (from: r, to: t.id))).ToList();
        int skipped() => links.Sum((e) => Math.Max(0, colOf[e.to] - colOf[e.from] - 1) * 2 + Math.Abs(colOf[e.to] - colOf[e.from] - 1));
        bool fits(string id, int c) => c >= tierFrom[BYID[id].tier] && c < tierFrom[BYID[id].tier] + tierCols[BYID[id].tier]
            && reqs[id].All((r) => BYID[r].tier != BYID[id].tier || colOf[r] < c) && needed[id].All((x) => BYID[x].tier != BYID[id].tier || !reqs[x].Contains(id) || colOf[x] > c);
        int was = skipped();
        for (int pass = 0; pass < 6; pass++)
        {
            bool better = false;
            foreach (var list in tiers)
            {
                int capOf(int tierNo) => Math.Min(R, (int)Math.Ceiling(list.Count / (double)Math.Max(1, tierCols[tierNo])));
                for (int i = 0; i < list.Count; i++)
                {
                    string a = list[i].id;
                    // a move to a column with room
                    for (int c = tierFrom[list[i].tier]; c < tierFrom[list[i].tier] + tierCols[list[i].tier]; c++)
                    {
                        int ca = colOf[a];
                        if (c == ca || list.Count((t) => colOf[t.id] == c) >= capOf(list[i].tier)) continue;
                        colOf[a] = c;
                        if (fits(a, c) && skipped() is int n && n < was) { was = n; better = true; } else colOf[a] = ca;
                    }
                    for (int j = i + 1; j < list.Count; j++)
                    {
                        string b = list[j].id;
                        int ca = colOf[a], cb = colOf[b];
                        if (ca == cb) continue;
                        colOf[a] = cb; colOf[b] = ca;
                        if (fits(a, cb) && fits(b, ca) && skipped() is int n && n < was) { was = n; better = true; }
                        else { colOf[a] = ca; colOf[b] = cb; }
                    }
                }
            }
            if (!better) break;
        }
        var cols = Enumerable.Range(0, NC).Select((c) => LIST.Where((t) => colOf[t.id] == c).Select((t) => t.id).ToList()).ToList();
        R = Math.Max(R, cols.Max((l) => l.Count));

        // which row each card sits on: by the rows of what it needs and of what needs it, so the lines run as straight as they can
        var rowOf = new Dictionary<string, int>();
        foreach (var l in cols) for (int i = 0; i < l.Count; i++) rowOf[l[i]] = (int)Math.Round((i + 0.5) * R / l.Count - 0.5);
        var edges = LIST.SelectMany((t) => reqs[t.id].Where((r) => colOf[r] < colOf[t.id]).Select((r) => (from: r, to: t.id))).ToList();
        void settle(int c, Func<string, IEnumerable<string>> near)
        {
            var list = cols[c];
            var want = list.ToDictionary((id) => id, (id) => { var n = near(id).ToList(); return n.Count > 0 ? n.Average((x) => (double)rowOf[x]) : rowOf[id]; });
            var sorted = list.OrderBy((id) => want[id]).ThenBy((id) => rowOf[id]).ToList();
            var slot = new int[sorted.Count];
            for (int i = 0; i < sorted.Count; i++) slot[i] = Math.Max(i > 0 ? slot[i - 1] + 1 : 0, Math.Clamp((int)Math.Round(want[sorted[i]]), 0, R - 1));
            for (int i = sorted.Count - 1; i >= 0; i--) slot[i] = Math.Min(slot[i], i == sorted.Count - 1 ? R - 1 : slot[i + 1] - 1);
            for (int i = 0; i < sorted.Count; i++) rowOf[sorted[i]] = slot[i];
            cols[c] = sorted;
        }
        // how many lines cross, taking each as straight from card to card
        int crossings()
        {
            int n = 0;
            for (int i = 0; i < edges.Count; i++)
                for (int j = i + 1; j < edges.Count; j++)
                {
                    var (a, b) = (edges[i], edges[j]);
                    if (a.from == b.from || a.to == b.to) continue;
                    double x0 = Math.Max(colOf[a.from], colOf[b.from]), x1 = Math.Min(colOf[a.to], colOf[b.to]);
                    if (x1 <= x0) continue;
                    double yAt((string from, string to) e, double x) => rowOf[e.from] + (rowOf[e.to] - rowOf[e.from]) * (x - colOf[e.from]) / (colOf[e.to] - colOf[e.from]);
                    double d0 = yAt(a, x0) - yAt(b, x0), d1 = yAt(a, x1) - yAt(b, x1);
                    if (d0 * d1 < 0) n++;
                }
            return n;
        }
        var best = new Dictionary<string, int>(rowOf); int bestX = crossings();
        void keepBest() { int x = crossings(); if (x < bestX) { bestX = x; best = new Dictionary<string, int>(rowOf); } }
        for (int sweep = 0; sweep < 6; sweep++)
        {
            for (int c = 1; c < NC; c++) settle(c, (id) => reqs[id].Where((r) => colOf[r] < colOf[id]));
            keepBest();
            for (int c = NC - 2; c >= 0; c--) settle(c, (id) => needed[id].Where((x) => colOf[x] > colOf[id]));
            keepBest();
            for (int c = 0; c < NC; c++) settle(c, (id) => reqs[id].Where((r) => colOf[r] < colOf[id]).Concat(needed[id].Where((x) => colOf[x] > colOf[id])));
            keepBest();
        }
        rowOf = best;
        // rows left empty in every column are dropped, so the cards share out the height
        var used = rowOf.Values.Distinct().OrderBy((r) => r).ToList();
        if (used.Count < R && used.Count >= cols.Max((l) => l.Count))
        {
            var squeeze = used.Select((r, i) => (r, i)).ToDictionary((x) => x.r, (x) => x.i);
            foreach (var id in rowOf.Keys.ToList()) rowOf[id] = squeeze[rowOf[id]];
            R = used.Count;
        }

        // sizes: the rows share the height the window leaves; the cards keep a readable size and the rest is room for the lines
        float pitch = Math.Clamp((availH - TOP - Ui.Px(8) + Ui.Px(18)) / R, minPitch, maxPitch);
        float nodeH = Math.Clamp(pitch - Ui.Px(24), Ui.Px(58), Ui.Px(74)), rowGap = pitch - nodeH;
        // each gap between columns is as wide as the trunks that run down it need
        float nodeW = Ui.Px(214), colPitch = nodeW + Ui.Px(66), PADL = Ui.Px(22);
        var gapW = new float[NC + 1];
        for (int g = 0; g <= NC; g++)
        {
            int n = edges.Where((e) => colOf[e.from] == g).Select((e) => e.from).Distinct().Count()
                + edges.Where((e) => colOf[e.to] == g + 1 && colOf[e.from] < g).Select((e) => e.to).Distinct().Count();
            gapW[g] = Math.Clamp(Ui.Px(34) + n * Ui.Px(8), Ui.Px(60), Ui.Px(112));
        }
        var colLeft = new float[NC + 1];
        for (int c = 0; c <= NC; c++) colLeft[c] = c == 0 ? PADL : colLeft[c - 1] + nodeW + gapW[c - 1];
        float colX(int c) => colLeft[Math.Clamp(c, 0, NC)];
        float rowY(int r) => TOP + r * pitch;
        var pos = new Dictionary<string, Vector2>();
        foreach (var t in LIST) pos[t.id] = new Vector2(colX(colOf[t.id]), rowY(rowOf[t.id]));
        var treeSize = new Vector2(colX(NC) - gapW[NC - 1] + PADL, Math.Max(rowY(R) - rowGap / 2 + Ui.Px(6), availH));
        var tree = new TechCanvas { Name = trad ? "tradtree" : "techtree", CustomMinimumSize = treeSize, SizeFlagsVertical = SizeFlags.ExpandFill };

        // the bands of the tiers, each named for its age, with what a card in it costs
        for (int tier = 1; tier <= TIERS; tier++)
        {
            if (tierCols[tier] == 0) continue;
            int c0 = tierFrom[tier], c1 = tierFrom[tier] + tierCols[tier];
            float left = c0 == 0 ? 0 : colX(c0) - gapW[c0 - 1] / 2, right = c1 >= NC ? treeSize.X : colX(c1) - gapW[c1 - 1] / 2;
            var band = new Panel { AnchorBottom = 1, OffsetLeft = left, OffsetRight = right, OffsetTop = 0, OffsetBottom = 0, MouseFilter = MouseFilterEnum.Ignore };
            var bandBox = Ui.Box(tier % 2 == 0 ? Ui.Paper2.Lerp(Ui.Ink, 0.035f) : new Color(Ui.Paper2, 0), Ui.Line, 0, 0, 0, 0);
            if (tier > 1) bandBox.BorderWidthLeft = 1;
            band.AddThemeStyleboxOverride("panel", bandBox);
            tree.AddChild(band);
            string age = tier - 1 < AGES.Length ? AGES[tier - 1] : T.match.tier(tier);
            var head = Ui.Row(8, Ui.Text(age.ToUpperInvariant(), 13, Ui.Ink, 700, false, false),
                Ui.Text(T.match.tier(tier), 11.5, Ui.Ink2, 400, false, false),
                Ui.Chip(pool, N(COST.GetValueOrDefault(tier)), trad ? T.match.tradCostTip(COST.GetValueOrDefault(tier)) : T.match.techCostTip(COST.GetValueOrDefault(tier)), Ui.Ink2, 11, 11, true));
            foreach (var kid in head.GetChildren()) if (kid is Control k) k.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            head.Position = new Vector2(colX(tierFrom[tier]), Ui.Px(10));
            tree.AddChild(head);
            var rule = new ColorRect { Color = new Color(Ui.Line, 0.8f), Position = new Vector2(colX(tierFrom[tier]), TOP - Ui.Px(12)), Size = new Vector2(colX(c1 - 1) + nodeW - colX(c0), 1), MouseFilter = MouseFilterEnum.Ignore };
            tree.AddChild(rule);
        }

        // the lines: out of the right of what is needed, along a trunk in the gap, into the left of what needs it;
        // a line that skips columns runs along a free lane between (or through empty) rows
        var lines = new TechLines { Size = treeSize };
        float midY(string id) => pos[id].Y + nodeH / 2;
        var laneUse = new Dictionary<(int, int), int>();
        // the trunks of each gap: what comes in from the left and what goes out to the right
        var trunks = new Dictionary<(int gap, string key), (List<float> ins, List<float> outs)>();
        void trunk(int gap, string k, float yin, float yout)
        {
            if (!trunks.TryGetValue((gap, k), out var tr)) trunks[(gap, k)] = tr = (new List<float>(), new List<float>());
            if (!tr.ins.Contains(yin)) tr.ins.Add(yin);
            if (!tr.outs.Contains(yout)) tr.outs.Add(yout);
        }
        var routes = new List<(string from, string to, float y0, float lane, float y1, bool longRun)>();
        foreach (var (from, to) in edges)
        {
            int cp = colOf[from], ct = colOf[to];
            float y0 = midY(from), y1 = midY(to);
            if (ct == cp + 1) { trunk(cp, "s:" + from, y0, y1); routes.Add((from, to, y0, y0, y1, false)); continue; }
            // a lane free all the way: the middle of a row empty in every column between, or the gap between two rows
            var cands = new List<float>();
            for (int r = 0; r < R; r++)
                if (Enumerable.Range(cp + 1, ct - cp - 1).All((c) => !cols[c].Any((id) => rowOf[id] == r))) cands.Add(rowY(r) + nodeH / 2);
            for (int r = 1; r < R; r++) cands.Add(rowY(r) - rowGap / 2);
            cands.Add(rowY(R) - rowGap / 2);
            float lane = cands.OrderBy((y) => Math.Abs(y - y0) + Math.Abs(y - y1) + (Math.Abs(y - y0) < 1 ? 0 : Ui.Px(4))).ThenBy((y) => Math.Abs(y - y0)).First();
            int laneKey = (int)Math.Round(lane);
            int busy = Enumerable.Range(cp + 1, ct - cp - 1).Max((c) => laneUse.GetValueOrDefault((laneKey, c)));
            for (int c = cp + 1; c < ct; c++) laneUse[(laneKey, c)] = busy + 1;
            lane += (busy % 2 == 0 ? 1 : -1) * ((busy + 1) / 2) * Ui.Px(4);
            trunk(cp, "s:" + from, y0, lane);
            trunk(ct - 1, "t:" + to, lane, y1);
            routes.Add((from, to, y0, lane, y1, true));
        }
        // in each gap, the trunks side by side, ordered so that a line crosses as few others as it can and never runs along one
        var trunkX = new Dictionary<(int, string), float>();
        foreach (var g in trunks.Keys.Select((k) => k.gap).Distinct())
        {
            var ks = trunks.Keys.Where((k) => k.gap == g).OrderBy((k) => trunks[k].ins.Concat(trunks[k].outs).Average()).ToList();
            int cost((int, string) a, (int, string) b) // a to the left of b
            {
                var (A, B) = (trunks[a], trunks[b]);
                float aLo = A.ins.Concat(A.outs).Min(), aHi = A.ins.Concat(A.outs).Max(), bLo = B.ins.Concat(B.outs).Min(), bHi = B.ins.Concat(B.outs).Max();
                int n = 0;
                foreach (float y in B.ins) { if (A.outs.Any((o) => Math.Abs(o - y) < 1)) n += 20; else if (y > aLo + 0.5f && y < aHi - 0.5f) n++; }
                foreach (float y in A.outs) { if (B.ins.Any((o) => Math.Abs(o - y) < 1)) n += 20; else if (y > bLo + 0.5f && y < bHi - 0.5f) n++; }
                return n;
            }
            for (bool moved = true; moved;)
            {
                moved = false;
                for (int i = 0; i + 1 < ks.Count; i++)
                    if (cost(ks[i + 1], ks[i]) < cost(ks[i], ks[i + 1])) { (ks[i], ks[i + 1]) = (ks[i + 1], ks[i]); moved = true; }
            }
            float gx = colX(g) + nodeW, step = Math.Min(Ui.Px(9), gapW[g] * 0.7f / Math.Max(1, ks.Count));
            for (int i = 0; i < ks.Count; i++) trunkX[ks[i]] = gx + gapW[g] / 2 + (i - (ks.Count - 1) / 2f) * step;
        }
        foreach (var (from, to, y0, lane, y1, longRun) in routes)
        {
            int cp = colOf[from], ct = colOf[to];
            float x0 = pos[from].X + nodeW, x1 = pos[to].X, xs = trunkX[(cp, "s:" + from)];
            var pts = new List<Vector2> { new(x0, y0), new(xs, y0), new(xs, lane) };
            if (longRun) { float xe = trunkX[(ct - 1, "t:" + to)]; pts.Add(new(xe, lane)); pts.Add(new(xe, y1)); }
            else pts.Add(new(xs, y1));
            pts.Add(new(x1, y1));
            lines.Join(pts, plan.Contains(to) && (knownList.Contains(from) || plan.Contains(from)) ? "plan" : knownList.Contains(from) && knownList.Contains(to) ? "done" : "");
        }
        tree.AddChild(lines);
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
            bool isNew = fresh != null && fresh.Contains(t.id);
            if (isNew) border = Ui.Gold;
            Color ink = cls == "locked" ? UiTheme.Legible(Ui.Ink2, 4.6, bg) : UiTheme.Legible(Ui.Ink, 7, bg), quiet = UiTheme.Legible(Ui.Ink2, 4.6, bg);
            Color mark2 = cls == "known" ? UiTheme.Legible(Ui.Good, 4.6, bg) : cls == "locked" ? quiet : UiTheme.Legible(Ui.Lit, 4.6, bg);
            var node = new Tap(bg, border, 9, 8, 6, cls == "current" || isNew ? 2 : 1) { Name = $"{kind}-{t.id}", Position = pos[t.id], Size = new Vector2(nodeW, nodeH), ClipContents = true };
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
            var what = Ui.Text(t.unlocks, 11.5, quiet); what.MaxLinesVisible = boost || mine != null ? 1 : 2; what.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis; what.AddThemeConstantOverride("line_spacing", 0);
            what.CustomMinimumSize = new Vector2(Ui.Px(40), (float)Math.Ceiling(what.GetThemeFont("font").GetHeight(Ui.Px(11.5)) * what.MaxLinesVisible));
            // what only this race gets stands under the unlocks line, known or not
            col.AddChild(what);
            if (mine != null)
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
            // panels: the hover card with every unlock, the goal's flag, and the page on a right-click (PanelsTech.cs)
            { var tt = t; string lab = label; var extra = tips.Skip(3).ToList(); RichTips.Attach(node, () => TechCard(tt, trad, lab, extra, known, cur)); }
            PediaLink(node, trad ? $"trad:{t.id}" : $"tech:{t.id}");
            if (TechGoal(trad) == t.id) { var flag = GoalFlag(); flag.Position = pos[t.id] + new Vector2(nodeW - Ui.Px(58), -Ui.Px(9)); flag.ZIndex = 2; tree.AddChild(flag); }
            node.Pressed += () => { if (known) return; if (act(trad ? new Act { type = "tradition", tradition = t.id } : new Act { type = "research", tech = t.id })) { openTree(trad, fresh); refreshBars(); } };
            tree.AddChild(node);
        }

        scroll.AddChild(tree);
        // panels: the search box and the goal, in the head
        { var gc = GoalChip(trad); if (gc != null) { sh.Head.AddChild(gc); sh.Head.MoveChild(gc, 2); } }
        var searchRow = TreeSearch(kind, tree, $"{kind}-", (id) => TechHay(id, trad), scroll, trad ? T.panels.tech.searchTrad : T.panels.tech.search);
        sh.Head.AddChild(searchRow); sh.Head.MoveChild(searchRow, 1);
        sh.Wanted = new Vector2(treeSize.X + Ui.Px(16) * 2 + Ui.Px(2) * 2 + 2 + Ui.Px(4), treeSize.Y + chrome.Y + Ui.Px(2) * 2 + 2 + BAR + 2);
        PlacePanel();
        // opened afresh, it shows what is being researched (or the first thing that could be), a little in from the left
        string? focus = fresh?.LastOrDefault() ?? curId ?? plan.FirstOrDefault() ?? LIST.Where((t) => avail.Contains(t.id)).OrderBy((t) => colOf[t.id]).Select((t) => t.id).FirstOrDefault()
            ?? LIST.Where((t) => !knownList.Contains(t.id)).OrderBy((t) => colOf[t.id]).Select((t) => t.id).FirstOrDefault();
        float wantH = reopen ? keepH : focus != null && pos.ContainsKey(focus) ? pos[focus].X - colPitch * 1.15f : 0;
        void place() { scroll.ScrollHorizontal = (int)Math.Max(0, wantH); if (reopen) scroll.ScrollVertical = (int)keepV; }
        place();
        void later() { GetTree().ProcessFrame -= later; if (IsInstanceValid(scroll)) place(); }
        GetTree().ProcessFrame += later;
    }
}

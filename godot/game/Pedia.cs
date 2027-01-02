// The encyclopedia panel (openPedia) and the small page cards of the rich tooltips; the pages themselves are made in PediaData.cs.
using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Meridian.Core;
using static Meridian.Core.Engine;

namespace Meridian.Game;

public static partial class Pedia
{

    /// The small card of a page, for a word's tooltip: picture, name and kind, what it is, and its first facts.
    public static Control? TipFor(string id)
    {
        var e = Get(id);
        if (e == null) return null;
        float w = Ui.Px(330);
        var head = Ui.Row(7, new IconView(e.Icon, 20, e.Mono ? Ui.Lit : null, e.Mono), Ui.Text(e.Title, 14, Ui.Lit, 700, true, false),
            Ui.Text(T.panels.pedia.cat1.GetValueOrDefault(e.Cat, e.Cat), 11.5, Ui.Ink2, 400, false, false));
        var col = Ui.Col(4, head);
        if (e.Summary != "") col.AddChild(RichTips.Para(e.Summary, 12.5, Ui.Ink, 400, e.Id, w));
        var facts = e.Facts.Take(6).ToList();
        if (facts.Count > 0) col.AddChild(FactGrid(facts, e.Id, w, 12));
        col.AddChild(Ui.Text(T.panels.pedia.tipFoot, 11, Ui.Ink2, 400, false, false));
        return col;
    }
    /// Facts as two columns: the name quiet, the value linked.
    public static Control FactGrid(List<(string label, string value)> facts, string self, float width, double size = 13)
    {
        var grid = new GridContainer { Columns = 2, MouseFilter = Control.MouseFilterEnum.Ignore };
        grid.AddThemeConstantOverride("h_separation", Ui.Px(12)); grid.AddThemeConstantOverride("v_separation", Ui.Px(2));
        float lw = Ui.Px(size * 7.5);
        foreach (var (label, value) in facts)
        {
            var l = Ui.Text(label, size, Ui.Ink2, 600, false, false); l.CustomMinimumSize = new Vector2(lw, 0); l.SizeFlagsVertical = Control.SizeFlags.ShrinkBegin;
            grid.AddChild(l);
            grid.AddChild(RichTips.Para(value, size, Ui.Ink, 400, self, width - lw - Ui.Px(12)));
        }
        return grid;
    }
}

public partial class MatchScreen
{
    // ---------- the encyclopedia panel ----------
    string? pediaAt;
    string pediaQuery = "";
    readonly List<string> pediaBack = new();
    RichTipLayer? richTips;

    /// Right-clicking the control opens the page `id` (the shared way every icon and card leads to its entry).
    TC PediaLink<TC>(TC c, string id) where TC : Control
    {
        if (c.MouseFilter == MouseFilterEnum.Ignore) c.MouseFilter = MouseFilterEnum.Pass;
        c.GuiInput += (e) =>
        {
            if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Right } && Pedia.Get(id) != null) { c.AcceptEvent(); richTips?.CloseAll(); openPedia(id); }
        };
        c.SetMeta("pedia", id);
        return c;
    }
    /// The page of something a city makes.
    static string PediaOfItem(string kind, string id) => kind switch { "unit" => $"unit:{id}", "building" => $"building:{id}", "quarter" or "repair" => $"quarter:{id}", "wonder" => $"wonder:{id}", _ => "" };

    void openPedia(string? id = null)
    {
        Pedia.Build(s, ME, shell?.Kind != "pedia");
        Sfx.tap();
        if (id != null && pediaAt != null && id != pediaAt && shell?.Kind == "pedia") pediaBack.Add(pediaAt);
        if (id != null) pediaAt = id;
        pediaAt ??= "concept:combat";
        var back = Ui.Icon("back", "pedia-back", T.panels.pedia.back, () => { if (pediaBack.Count == 0) return; pediaAt = pediaBack[^1]; pediaBack.RemoveAt(pediaBack.Count - 1); openPedia(); }, null, "bar");
        back.Disabled = pediaBack.Count == 0;
        var sh = MakeShell("pedia", T.panels.pedia.title, Ui.Row(8, back, CloseBtn("close-pedia", () => { closeOverlay(); refresh(); })), 1040);
        var search = new LineEdit { Name = "pedia-search", PlaceholderText = T.panels.pedia.search, Text = pediaQuery, CustomMinimumSize = new Vector2(Ui.Px(260), Ui.Px(32)), ClearButtonEnabled = true };
        search.AddThemeFontSizeOverride("font_size", Ui.Fs(13.5));
        sh.Head.AddChild(search); sh.Head.MoveChild(search, 1);
        // the list at the left, the page at the right, each scrolling on its own
        var list = Ui.Col(1); list.Name = "pedia-list";
        var listScroll = new ScrollContainer { Name = "pedia-listscroll", CustomMinimumSize = new Vector2(Ui.Px(270), 0), SizeFlagsVertical = SizeFlags.ExpandFill, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        listScroll.AddChild(list); list.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        var page = Ui.Col(8); page.Name = "pedia-article"; page.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        var pageScroll = new ScrollContainer { Name = "pedia-pagescroll", SizeFlagsVertical = SizeFlags.ExpandFill, SizeFlagsHorizontal = SizeFlags.ExpandFill, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        pageScroll.AddChild(Ui.Margin(page, Ui.Px(14), 4, Ui.Px(10), 10));
        ((Control)pageScroll.GetChild(0)).SizeFlagsHorizontal = SizeFlags.ExpandFill;
        var well = new PanelContainer { SizeFlagsVertical = SizeFlags.ExpandFill };
        well.AddThemeStyleboxOverride("panel", Ui.Box(Ui.Paper2, Ui.Line, 8, 1, 6, 6));
        well.AddChild(listScroll);
        var split = Ui.Row(10, well, pageScroll); split.SizeFlagsVertical = SizeFlags.ExpandFill;
        var holder = sh.Scroll.GetParent();
        holder.RemoveChild(sh.Scroll); sh.Scroll.QueueFree();
        holder.AddChild(split);
        sh.Top.AddChild(Ui.Text(T.panels.pedia.rightClick, 12, Ui.Ink2, 400, false, false));
        ShowPanel(sh);
        sh.Wanted = new Vector2(Ui.Px(1040), Size.Y - Ui.Px(40));
        PlacePanel();
        void fillList()
        {
            Ui.Clear(list);
            var found = Pedia.Search(pediaQuery);
            string? cat = null;
            list.AddChild(Ui.Named(Ui.Text(pediaQuery.Trim() == "" ? "" : found.Count == 0 ? T.panels.pedia.noMatch : T.panels.pedia.results(found.Count), 12, Ui.Ink2, 400, false, false), "pedia-count"));
            foreach (var e in pediaQuery.Trim() == "" ? found.OrderBy((x) => Array.IndexOf(T.panels.pedia.cats.Keys.ToArray(), x.Cat)).ToList() : found)
            {
                if (pediaQuery.Trim() == "" && e.Cat != cat) { cat = e.Cat; list.AddChild(Ui.H4(T.panels.pedia.cats.GetValueOrDefault(cat, cat), 10)); }
                bool on = e.Id == pediaAt;
                var row = new Tap(on ? Ui.Card2.Lerp(Ui.Lit, 0.16f) : new Color(0, 0, 0, 0), on ? Ui.Lit : new Color(0, 0, 0, 0), 6, 6, 3, on ? 1 : 0, new Color(Ui.Ink, 0.07f)) { Name = $"pe-{e.Id.Replace(':', '-')}" };
                row.AddChild(Ui.Row(7, new IconView(e.Icon, 15, e.Mono ? (on ? Ui.Lit : Ui.Ink2) : null, e.Mono), Ui.Clip(e.Title, 13, on ? Ui.Ink : Ui.Ink2, on ? 700 : 400)));
                string eid = e.Id;
                row.Pressed += () => { if (pediaAt != eid) { pediaBack.Add(pediaAt!); pediaAt = eid; } fillPage(); fillList(); };
                list.AddChild(row);
            }
        }
        void fillPage()
        {
            back.Disabled = pediaBack.Count == 0;
            Ui.Clear(page);
            var e = Pedia.Get(pediaAt!) ?? Pedia.Order[0];
            float w = Math.Max(Ui.Px(360), sh.Wanted!.Value.X - Ui.Px(270) - Ui.Px(90));
            var title = Ui.Text(e.Title, 24, Ui.Lit, 700, true, false); title.Name = "pedia-title";
            page.AddChild(Ui.Row(12, IconTile(e.Icon, 52, e.Mono ? Ui.Lit : null), Ui.Col(2, title, Ui.Text(T.panels.pedia.cat1.GetValueOrDefault(e.Cat, e.Cat), 13, Ui.Ink2, 600, false, false))));
            page.AddChild(new Ornament());
            Control para(string text, double size = 14, Color? ink = null) { var p = RichTips.Para(text, size, ink ?? Ui.Ink, 400, e.Id, w); richTips?.Hook(p); return p; }
            if (e.Summary != "") page.AddChild(para(e.Summary, 15));
            if (e.Facts.Count > 0)
            {
                var g = Pedia.FactGrid(e.Facts, e.Id, w, 13.5);
                foreach (var l in g.FindChildren("*", "RichTextLabel", true, false).OfType<RichTextLabel>()) richTips?.Hook(l);
                var box = new PanelContainer(); box.AddThemeStyleboxOverride("panel", Ui.Box(Ui.Card, Ui.Line, 8, 1, 12, 8));
                box.AddChild(g);
                page.AddChild(box);
            }
            foreach (var t in e.Text) page.AddChild(para(t, 13.5, Ui.Ink2));
            if (e.Related.Count > 0)
            {
                page.AddChild(Ui.H4(T.panels.pedia.seeAlso, 10));
                var flow = Ui.Flow(); flow.Name = "pedia-related";
                foreach (var r in e.Related)
                {
                    var re = Pedia.Get(r)!;
                    var chip = new Tap(Ui.Face, Ui.Edge, 8, 8, 4) { Name = $"pl-{r.Replace(':', '-')}", TooltipText = T.panels.pedia.cat1.GetValueOrDefault(re.Cat, re.Cat) };
                    chip.AddChild(Ui.Row(5, new IconView(re.Icon, 14, re.Mono ? Ui.Ink2 : null, re.Mono), Ui.Text(re.Title, 12.5, Ui.Ink, 600, false, false)));
                    string rid = r;
                    chip.Pressed += () => { pediaBack.Add(pediaAt!); pediaAt = rid; fillPage(); fillList(); };
                    flow.AddChild(chip);
                }
                page.AddChild(flow);
            }
            pageScroll.ScrollVertical = 0;
        }
        pediaFill = () => { fillPage(); fillList(); };
        search.TextChanged += (t) => { pediaQuery = t; fillList(); var first = Pedia.Search(t).FirstOrDefault(); listScroll.ScrollVertical = 0; };
        search.TextSubmitted += (t) => { var first = Pedia.Search(t).FirstOrDefault(); if (first != null) { if (pediaAt != first.Id) pediaBack.Add(pediaAt!); pediaAt = first.Id; fillPage(); fillList(); } };
        fillPage(); fillList();
        // the chosen entry in view in the list
        void later() { GetTree().ProcessFrame -= later; if (!IsInstanceValid(list)) return; var at = list.FindChild($"pe-{pediaAt!.Replace(':', '-')}", false, false) as Control; if (at != null) listScroll.ScrollVertical = (int)Math.Max(0, at.Position.Y - Ui.Px(120)); }
        GetTree().ProcessFrame += later;
    }
    Action? pediaFill;
    /// For tests: the page shown and the entries listed.
    public string PediaState() => shell?.Kind != "pedia" ? "pedia not open" : $"page {pediaAt} \"{Pedia.Get(pediaAt ?? "")?.Title}\"; listed {(FindChild("pedia-list", true, false) as Node)?.GetChildren().OfType<Tap>().Count()}; query \"{pediaQuery}\"";
    /// For tests: follows the first link in the page's text (or the link to `id`), as a click on it would.
    public string PediaFollow(string? id)
    {
        if (shell?.Kind != "pedia") return "pedia not open";
        var page = FindChild("pedia-article", true, false);
        var links = page?.FindChildren("*", "RichTextLabel", true, false).OfType<RichTextLabel>().SelectMany((l) => RichTipLayer.Links(l.Text)).Distinct().ToList() ?? new();
        if (links.Count == 0) return "no links on the page";
        string to = id is { Length: > 0 } ? links.FirstOrDefault((l) => l == id) ?? "" : links[0];
        if (to == "") return $"no link to {id}; links: {string.Join(" ", links)}";
        string from = pediaAt ?? "";
        pediaBack.Add(from); pediaAt = to; pediaFill?.Invoke();
        return $"followed {from} -> {to} \"{Pedia.Get(to)?.Title}\" (links on the page: {links.Count})";
    }
}

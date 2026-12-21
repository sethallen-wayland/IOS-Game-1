// The research and tradition trees' additions (the panels group): a search box that dims the cards that do not match and brings the
// first that does into view; a hover card with everything a tech brings, each with its picture and page; and the goal, the far end
// of the research plan, marked on its card and named in the head with a way to clear it. The spell tree gets the same search.
using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Meridian.Core;
using static Meridian.Core.Engine;

namespace Meridian.Game;

public partial class MatchScreen
{
    /// What was last searched in each tree (tech, trad, spell), kept while the tree is opened again.
    readonly Dictionary<string, string> treeQuery = new();

    /// A search box for a tree: as it is typed, cards whose words do not hold it are dimmed and the first that does is scrolled
    /// into view. `prefix` is the start of the cards' names; `hay` gives the words of a card by its id.
    Control TreeSearch(string kind, Control tree, string prefix, Func<string, string> hay, ScrollContainer scroll, string placeholder)
    {
        var box = new LineEdit { Name = $"{kind}-search", PlaceholderText = placeholder, Text = treeQuery.GetValueOrDefault(kind, ""), CustomMinimumSize = new Vector2(Ui.Px(230), Ui.Px(30)), ClearButtonEnabled = true, SizeFlagsVertical = SizeFlags.ShrinkCenter };
        box.AddThemeFontSizeOverride("font_size", Ui.Fs(13));
        var count = Ui.Text("", 12, Ui.Ink2, 600, false, false); count.Name = $"{kind}-search-count"; count.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        void apply(bool scrollTo)
        {
            string q = box.Text.Trim();
            treeQuery[kind] = q;
            Control? first = null; int n = 0;
            foreach (var c in tree.GetChildren().OfType<Control>())
            {
                string name = c.Name.ToString();
                if (!name.StartsWith(prefix, StringComparison.Ordinal)) continue;
                bool hit = q == "" || q.Split(' ', StringSplitOptions.RemoveEmptyEntries).All((w) => hay(name[prefix.Length..]).Contains(w, StringComparison.OrdinalIgnoreCase));
                c.SelfModulate = hit ? Colors.White : new Color(1, 1, 1, 0.22f);
                foreach (var k in c.GetChildren().OfType<CanvasItem>()) k.Modulate = hit ? Colors.White : new Color(1, 1, 1, 0.3f);
                c.SetMeta("search_hit", hit);
                if (hit && q != "") { n++; if (first == null || c.Position.X < first.Position.X || (c.Position.X == first.Position.X && c.Position.Y < first.Position.Y)) first = c; }
            }
            count.Text = q == "" ? "" : n == 0 ? T.panels.tech.none : T.panels.tech.found(n);
            count.AddThemeColorOverride("font_color", q != "" && n == 0 ? Ui.Warn : Ui.Ink2);
            if (scrollTo && first != null)
            {
                var target = first;
                void go() { if (!IsInstanceValid(scroll) || !IsInstanceValid(target)) return; scroll.ScrollHorizontal = (int)Math.Max(0, target.Position.X - scroll.Size.X / 2 + target.Size.X / 2); scroll.ScrollVertical = (int)Math.Max(0, target.Position.Y - scroll.Size.Y / 2 + target.Size.Y / 2); }
                go();
                void later() { GetTree().ProcessFrame -= later; go(); }
                GetTree().ProcessFrame += later;
            }
        }
        box.TextChanged += (_) => apply(true);
        // what was searched stays when the tree is opened again (after a choice), without moving the view
        if (box.Text != "") { void later() { GetTree().ProcessFrame -= later; if (IsInstanceValid(box)) apply(false); } GetTree().ProcessFrame += later; }
        var row = Ui.Row(6, new IconView("lens-yields", 14, Ui.Ink2, true), box, count);
        row.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        return row;
    }

    /// The words a research card is found by: its name, what it unlocks (as written and by name), and what only this race gets there.
    string TechHay(string id, bool trad)
    {
        var p = s.players[ME];
        if (trad)
        {
            var t = TRADITIONS[id];
            return $"{t.name} {t.unlocks} {string.Join(" ", POLICIES.Where((x) => x.tradition == id).Select((x) => x.name + " " + x.desc))} {string.Join(" ", GOVERNMENTS.Where((g) => g.tradition == id).Select((g) => g.name))}";
        }
        var d = TECHS[id];
        return $"{d.name} {d.unlocks} {string.Join(" ", Pedia.Unlocks(p.race, id).Select((u) => u.name))}";
    }

    /// The end of the research plan: the tech it leads to (what is studied now if there is no plan beyond it).
    string? TechGoal(bool trad)
    {
        var p = s.players[ME];
        var path = trad ? p.tradPath : p.path;
        return path.Count > 0 ? path[^1] : null;
    }
    /// Makes a tech (or tradition) the goal: the plan becomes the shortest way to it, as pressing a far card does.
    void SetGoal(string id, bool trad)
    {
        if (act(trad ? new Act { type = "tradition", tradition = id } : new Act { type = "research", tech = id })) { richTips?.CloseAll(); openTree(trad); refreshBars(); }
    }
    /// The head's mark of the goal, with a button that clears it (keeping what is studied now).
    Control? GoalChip(bool trad)
    {
        string? goal = TechGoal(trad);
        if (goal == null) return null;
        var p = s.players[ME];
        string name = trad ? TRADITIONS[goal].name : TECHS[goal].name;
        string? cur = trad ? p.tradition : p.research;
        var chip = Ui.Row(5, new IconView("target", 14, Ui.Lit, true), Ui.Text(T.panels.tech.goalChip(name), 12.5, Ui.Lit, 700, false, false));
        var clear = Ui.Icon("close", trad ? "trad-goal-clear" : "tech-goal-clear", T.panels.tech.clearGoal, () => { if (cur != null) SetGoal(cur, trad); }, null, "mini");
        chip.AddChild(clear);
        chip.Name = trad ? "trad-goal" : "tech-goal";
        chip.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        Ui.Tipped(chip, T.panels.tech.goalTip(name, (trad ? p.tradPath : p.path).Count + (cur != null ? 1 : 0)));
        return chip;
    }
    /// The goal's flag at the corner of its card.
    static Control GoalFlag()
    {
        var f = new PanelContainer { Name = "goal-flag", MouseFilter = MouseFilterEnum.Ignore };
        f.AddThemeStyleboxOverride("panel", Ui.Box(Ui.Lit, Ui.Lit, 6, 1, 5, 1));
        f.AddChild(Ui.Row(3, new IconView("target", 11, Ui.LitInk, true), Ui.Text(T.panels.tech.goal.ToUpperInvariant(), 9.5, Ui.LitInk, 700, false, false)));
        return f;
    }

    /// The hover card of a research card: its state, then everything it brings with pictures (each linked to its page), what only
    /// this race gets, its insight, what it needs and leads to, and a button that makes it the goal.
    Control TechCard(TechDef t, bool trad, string stateLabel, List<string> extra, bool known, bool cur)
    {
        float w = Ui.Px(360);
        var p = s.players[ME];
        var col = Ui.Col(4);
        col.AddChild(Ui.Row(7, new IconView(trad ? Icons.TRADITION_ICON.GetValueOrDefault(t.id, "records") : Icons.TECH_ICON.GetValueOrDefault(t.id, "flask"), 20, Ui.Lit, true),
            Ui.Text(t.name, 15, Ui.Lit, 700, true, false), Ui.Text(stateLabel, 12, Ui.Ink2, 600, false, false)));
        var items = new List<(string name, string icon, string? id, bool mono)>();
        if (!trad) items.AddRange(Pedia.Unlocks(p.race, t.id));
        else
        {
            foreach (var g in GOVERNMENTS.Where((g) => g.tradition == t.id)) items.Add((g.name, "government", $"gov:{g.id}", true));
            foreach (var x in POLICIES.Where((x) => x.tradition == t.id)) items.Add((x.name, "policy", $"policy:{x.id}", true));
        }
        if (items.Count > 0)
        {
            col.AddChild(Ui.Text((trad ? T.panels.tech.opens : T.panels.tech.unlocks).ToUpperInvariant(), 10.5, Ui.Trim, 700, false, false));
            var grid = new GridContainer { Columns = 2, MouseFilter = MouseFilterEnum.Ignore, Name = "unlock-list" };
            grid.AddThemeConstantOverride("h_separation", Ui.Px(10)); grid.AddThemeConstantOverride("v_separation", Ui.Px(3));
            foreach (var it in items)
            {
                var row = Ui.Row(5, new IconView(it.icon, 15, it.mono ? Ui.Ink : null, it.mono), RichTips.Para(it.name, 12.5, Ui.Ink, 600, null, w / 2 - Ui.Px(30)));
                grid.AddChild(row);
            }
            col.AddChild(grid);
        }
        col.AddChild(RichTips.Para(t.unlocks, 12.5, Ui.Ink2, 400, trad ? $"trad:{t.id}" : $"tech:{t.id}", w));
        foreach (var x in extra) col.AddChild(RichTips.Para(x, 12, Ui.Ink2, 400, null, w));
        var next = (trad ? TRADITION_LIST : TECH_LIST).Where((x) => x.requires.Contains(t.id)).Select((x) => x.name).ToList();
        if (next.Count > 0) col.AddChild(RichTips.Para($"{T.panels.tech.leadsTo}: {string.Join(", ", next)}", 12, Ui.Ink2, 400, null, w));
        if (!known && !cur && TechGoal(trad) != t.id)
        {
            var b = Ui.Btn(T.panels.tech.setGoal, "mini", () => SetGoal(t.id, trad), $"goal-{t.id}");
            b.SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
            col.AddChild(Ui.Margin(b, 0, 3, 0, 0));
        }
        col.AddChild(Ui.Text(T.panels.tech.goalHint, 11, Ui.Ink2, 400));
        col.CustomMinimumSize = new Vector2(w, 0);
        return col;
    }

    /// For tests: which cards of an open tree the search leaves lit.
    public string TreeSearchState(string kind)
    {
        if (shell == null) return "no panel";
        var tree = shell.Root.FindChild(kind switch { "tech" => "techtree", "trad" => "tradtree", _ => "spelltree" }, true, false);
        if (tree == null) return "no tree";
        string prefix = kind == "spell" ? "study-" : $"{kind}-";
        var cards = tree.GetChildren().OfType<Control>().Where((c) => c.Name.ToString().StartsWith(prefix) && c.HasMeta("search_hit")).ToList();
        var lit = cards.Where((c) => (bool)c.GetMeta("search_hit")).Select((c) => c.Name.ToString()[prefix.Length..]).ToList();
        var sc = shell.Root.FindChild(kind == "spell" ? "spellscroll" : $"{kind}scroll", true, false) as ScrollContainer;
        return $"query \"{treeQuery.GetValueOrDefault(kind, "")}\": {lit.Count} of {cards.Count} cards lit ({string.Join(",", lit.Take(8))}); scrolled to {sc?.ScrollHorizontal},{sc?.ScrollVertical}; goal {TechGoal(kind == "trad") ?? "none"}";
    }
}

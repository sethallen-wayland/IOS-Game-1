// The notification stack down the right edge of the screen, after Civilization VI's: one round button for each kind of thing
// that happened this turn (and one for each decision still waiting), in the kind's picture and colour. Pressing one goes to the
// place or opens the panel it concerns; when a kind gathered several notices it lists them. Right-click (or long-press) puts
// a notification away for this turn; the small × at the foot puts them all away.
using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Meridian.Core;
using static Meridian.Core.Engine;

namespace Meridian.Game;

public partial class MatchScreen
{
    VBoxContainer elNotices = null!;
    /// The standing-threat notice the rules repeat every turn while enemies stay near a city (Notices.cs noticeRound).
    static readonly System.Text.RegularExpressions.Regex RepeatThreat = new("^Enemies near ", System.Text.RegularExpressions.RegexOptions.Compiled);
    /// Notification kinds put away this turn (and the turn they were put away on).
    readonly HashSet<string> noticesAway = new();
    int noticesAwayTurn = -1;

    /// Each kind of notice: its picture, its colour, and what pressing it opens.
    static readonly Dictionary<string, (string icon, string color)> NOTICE_LOOK = new()
    {
        ["research"] = ("flask", "#5fb4ff"), ["boost"] = ("bolt", "#ffd166"), ["tradition"] = ("records", "#e37fc0"), ["government"] = ("government", "#e37fc0"),
        ["spell"] = ("spells", "#b48cff"), ["magic"] = ("spells", "#9b6bff"), ["dread"] = ("dread", "#c0392b"), ["production"] = ("production", "#f0a04b"),
        ["growth"] = ("people", "#6cc070"), ["city"] = ("city", "#cfd8dc"), ["loyalty"] = ("loyalty", "#f39c5a"), ["wonder"] = ("wonder", "#f2c94c"),
        ["war"] = ("attack", "#e74c3c"), ["combat"] = ("strength", "#e05a4a"), ["threat"] = ("target", "#ff6b5a"), ["diplomacy"] = ("opinion", "#6fa8ff"),
        ["trade"] = ("route", "#e8b04a"), ["citystate"] = ("city", "#4fc3c7"), ["era"] = ("star", "#f2c94c"), ["discovery"] = ("compass", "#7ed6a0"),
        ["victory"] = ("fame", "#ffd700"), ["supply"] = ("supply", "#d9a066"), ["disaster"] = ("turmoil", "#ff8c42"), ["unit"] = ("promote", "#cfd8dc"),
        ["emergency"] = ("target", "#ff4757"), ["news"] = ("bell", "#cfd8dc"), ["contact"] = ("people", "#7ee0c8"),
        ["gossip"] = ("opinion", "#b9a6e8"), // diplo: what rivals do to each other
    };

    void BuildNoticeHolder()
    {
        elNotices = new VBoxContainer { Name = "notices" };
        elNotices.AddThemeConstantOverride("separation", Ui.Px(6));
        AddChild(elNotices);
    }

    /// One round notification button: the kind's picture on its colour, a count when several are gathered, a ring when it waits
    /// for a decision.
    Tap NoticeButton(string id, string kind, int count, bool waits, string tip, Action press, Action? putAway)
    {
        var (icon, col) = NOTICE_LOOK.TryGetValue(kind, out var look) ? look : NOTICE_LOOK["news"];
        Color c = Ui.C(Palette.Notice(kind, col)); // access: the colour-blind-safe colour where the colour means something
        var b = new Tap(c.Darkened(0.55f), waits ? Ui.Gold : c, 24, 8, 8, waits ? 3 : 2) { Name = id, TooltipText = tip, CustomMinimumSize = new Vector2(Ui.Px(46), Ui.Px(46)) };
        var face = new CenterContainer { MouseFilter = MouseFilterEnum.Ignore };
        face.AddChild(new IconView(icon, 22, c.Lightened(0.25f), true));
        b.AddChild(face);
        if (count > 1)
        {
            var layer = new Control { MouseFilter = MouseFilterEnum.Ignore };
            var num = new PanelContainer { MouseFilter = MouseFilterEnum.Ignore };
            num.AddThemeStyleboxOverride("panel", Ui.Box(Ui.Gold, Ui.Gold.Darkened(0.4f), 8, 1, 4, 0));
            num.AddChild(Ui.Text(count.ToString(), 10.5, Ui.C("#1a1408"), 800, false, false));
            num.SetAnchorsPreset(LayoutPreset.TopRight);
            num.Position = new Vector2(Ui.Px(22), Ui.Px(-12));
            layer.AddChild(num);
            b.AddChild(layer);
        }
        b.Pressed += () => { Sfx.tap(); press(); };
        if (putAway != null)
            b.GuiInput += (ev) =>
            {
                if (ev is InputEventMouseButton mb && mb.Pressed && mb.ButtonIndex == MouseButton.Right) { putAway(); AcceptEvent(); }
            };
        return b;
    }

    /// The stack, rebuilt whenever the bars are: decisions waiting first, then this turn's notices by kind, newest kind first.
    void RefreshNotices(List<Note> waiting)
    {
        if (elNotices == null) return;
        Ui.Clear(elNotices);
        if (!myTurn() || s.over) return;
        if (noticesAwayTurn != s.turn) { noticesAway.Clear(); noticesAwayTurn = s.turn; }
        var items = new List<Control>();
        // decisions that hold the turn: research, a tradition, production, promotions, an empty card slot...
        // what happened this turn, gathered by kind. A city that has had enemies near it since last turn is not told again every
        // turn: the notice comes back only when the enemies near it change (the history keeps every turn's line).
        var lastTurn = s.log.Where((l) => l.player == ME && l.turn == s.turn - 1 && RepeatThreat.IsMatch(l.text)).Select((l) => l.text).ToHashSet();
        var now = s.log.Where((l) => l.player == ME && l.turn == s.turn && !(RepeatThreat.IsMatch(l.text) && lastTurn.Contains(l.text))).ToList();
        var groups = now.GroupBy((l) => l.kind ?? "news").Reverse().ToList();
        int k = 0;
        var folded = new HashSet<string>();
        foreach (var n in waiting.Where((n) => n.blocking))
        {
            string kind = n.need == T.match.need.research ? "research" : n.need == T.match.need.tradition ? "tradition" : n.need == T.match.need.queue ? "production"
                : n.need == T.match.need.promo ? "unit" : n.need == T.match.need.policy ? "government" : n.need == T.match.need.strike ? "threat" : n.need == T.deep.needStudy ? "spell" : "news";
            if (noticesAway.Contains("need:" + n.text)) continue;
            var note = n;
            // this turn's notices of the same kind ("Researched Bronze" beside "Choose what to research") ride on the decision's
            // button, in its tooltip, rather than standing beside it as a second button with the same picture
            string tip = note.text;
            var same = kind != "news" && !folded.Contains(kind) ? groups.FirstOrDefault((g) => g.Key == kind) : null;
            if (same != null) { folded.Add(kind); tip += "\n" + string.Join("\n", same.Take(6).Select((l) => "• " + l.text)); }
            items.Add(NoticeButton($"notice-need-{k++}", kind, 1, true, tip, () => note.go(), null));
        }
        foreach (var g in groups)
        {
            if (folded.Contains(g.Key)) continue;
            if (noticesAway.Contains(g.Key)) continue;
            if (Access.Muted.Contains(Access.KindOf(g.Key))) continue; // access: muted kinds stay in the history only
            var list = g.ToList();
            string kind = g.Key;
            string tip = list.Count == 1 ? list[0].text : string.Join("\n", list.Take(6).Select((l) => "• " + l.text)) + (list.Count > 6 ? $"\n{T.match.noticesMore(list.Count - 6)}" : "");
            items.Add(NoticeButton($"notice-{kind}", kind, list.Count, false, tip + "\n" + T.match.noticeHint, () => OpenNotice(kind, list), () => { noticesAway.Add(kind); refreshBars(); }));
        }
        // access: enemies the sentry saw come into view since the turn was last ended (MatchAccess.cs)
        if (sentryStack.Count > 0 && !noticesAway.Contains("sentry") && !Access.Muted.Contains("war"))
        {
            var seen = sentryStack.ToList();
            string tip = string.Join("\n", seen.TakeLast(6).Select((l) => "• " + l.text));
            items.Insert(0, NoticeButton("notice-sentry", "threat", seen.Count, false, $"{T.access.sentryTip}\n{tip}\n{T.match.noticeHint}",
                () => { var l = seen[^1]; closeOverlay(); centre(l.x!.Value, l.y!.Value); select(Sel.Tile(idx(s, l.x.Value, l.y.Value))); }, () => { noticesAway.Add("sentry"); refreshBars(); }));
        }
        // (access: as many as fit above the bottom-right panel, whatever the interface's size)
        float foot = sheetTab != null && sheetTab.Position.Y > 0 ? sheetTab.Position.Y : bottom != null ? bottom.Position.Y : 0;
        float room = foot > 0 ? foot - elNotices.Position.Y - Ui.Px(64) : Size.Y - Ui.Px(360);
        int max = Math.Max(2, (int)(room / Ui.Px(52)));
        foreach (var it in items.Take(max)) elNotices.AddChild(it);
        if (items.Count > max) elNotices.AddChild(Ui.Text(T.match.noticesMore(items.Count - max), 11.5, Ui.Ink2, 600, false, false));
        if (items.Count > 0)
        {
            var clear = Ui.Icon("close", "notices-clear", T.match.noticesClear, () =>
            {
                foreach (var l in now) noticesAway.Add(l.kind ?? "news");
                foreach (var n in waiting.Where((n) => n.blocking)) noticesAway.Add("need:" + n.text);
                Sfx.tap(); refreshBars();
            }, null, "mini");
            clear.SizeFlagsHorizontal = SizeFlags.ShrinkCenter;
            elNotices.AddChild(clear);
        }
    }

    /// What a notification opens: the place a single notice points at, or the panel its kind concerns; several of a kind are listed.
    void OpenNotice(string kind, List<LogEntry> list)
    {
        // first contact opens the introduction to the people met (the first of them, when several were met at once)
        if (kind == "contact")
        {
            var met = s.players[ME].metOn.Where((kv) => kv.Value == list[0].turn).Select((kv) => int.Parse(kv.Key)).OrderBy((x) => x).ToList();
            var fresh = freshContacts();
            int next = fresh.Count > 0 ? fresh[0] : met.Count > 0 ? met[0] : -1;
            if (next >= 0) { closeOverlay(); openIntro(next); return; }
        }
        if (list.Count > 1) { openNews(list); return; }
        var l = list[0];
        switch (kind)
        {
            case "research": case "boost": openTech(); return;
            case "tradition": openTraditions(); return;
            case "government": openRealm(false, "government"); return;
            case "era": case "victory": case "supply": openRealm(false, "overview"); return;
            case "diplomacy": case "war": case "citystate": case "emergency": case "gossip": openRealm(false, "diplomacy"); return;
            case "trade": openRealm(false, "trade"); return;
            case "spell": openSpellTree(); return;
            case "dread": openDread(); return;
        }
        if (l.x != null && l.y != null)
        {
            var c = s.cities.FirstOrDefault((x) => x.x == l.x && x.y == l.y && x.owner == ME);
            if (c != null && (kind == "production" || kind == "growth" || kind == "loyalty")) { centre(c.x, c.y); openCity(c.id); return; }
            closeOverlay(); centre(l.x.Value, l.y.Value); select(Sel.Tile(idx(s, l.x.Value, l.y.Value)));
            return;
        }
        openNews(list);
    }
}

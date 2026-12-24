// The match screen's part of access: what the keys do (registered into the key table, Keys.cs), the key overlay (F1), how big
// moments are shown (a sheet, a brief message, or only the notification), the sentry that tells of enemies coming into view,
// and the filters of the bell's history.
using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Meridian.Core;
using static Meridian.Core.Engine;

namespace Meridian.Game;

public partial class MatchScreen
{
    // ---------- keys ----------
    /// Registers what this screen's keys do. Features built elsewhere register their own actions (minimap, pin, search, lenses 4-7).
    void RegisterKeys()
    {
        Keys.On("back", () => backKey());
        Keys.On("end-turn", () => endTurn(false));
        Keys.On("end-anyway", () => endTurn(true));
        Keys.On("next-unit", () => { selectNext(true, true); });
        Keys.On("skip-unit", () =>
        {
            var u = sel?.kind == "unit" ? unitById(s, sel.id) : null;
            if (u == null || u.owner != ME || !canAct(u)) return false;
            hold(u); selectNext(true); return true;
        });
        Keys.On("fortify", () =>
        {
            var u = sel?.kind == "unit" ? unitById(s, sel.id) : null;
            if (u == null || u.owner != ME || u.asleep) return false;
            sleepUnit(u, !isCivilian(u)); return true;
        });
        Keys.On("centre", () =>
        {
            int? at = SelectedTile();
            if (at == null) return false;
            centre(at.Value % s.w, at.Value / s.w); return true;
        });
        Keys.On("next-city", () => cycleCity(1));
        Keys.On("prev-city", () => cycleCity(-1));
        Keys.On("research", () => openTech());
        Keys.On("traditions", () => openTraditions());
        Keys.On("realm", () => openRealm());
        Keys.On("diplomacy", () => openRealm(false, "diplomacy"));
        Keys.On("notes", () => openNotes());
        Keys.On("key-overlay", () => { if (shell?.Kind == "keys") { closeOverlay(); refresh(); } else openKeysOverlay(); });
        // the lenses: 1-3 the three of the tray, 4-7 the context lenses (Lenses.cs)
        for (int n = 1; n <= 7; n++)
        {
            int k = n;
            Keys.On($"lens-{k}", () => { if (overlay.Visible) return false; PressLens(k switch { 1 => "yields", 2 => "borders", 3 => "resources", _ => Lenses.MODES[k - 4] }); return true; });
        }
        Keys.On("minimap", () => { FoldMinimap(!minimapFolded); return true; });
        Keys.On("pin", () => { TogglePins(); return true; });
        // the encyclopedia, its search, and the reports (Pedia.cs, Reports.cs)
        Keys.On("pedia", () => { if (shell?.Kind == "pedia" && overlay.Visible) { closeOverlay(); refresh(); } else openPedia(); });
        Keys.On("search", () => { if (shell?.Kind != "pedia" || !overlay.Visible) openPedia(); (FindChild("pedia-search", true, false) as LineEdit)?.GrabFocus(); });
        Keys.On("reports", () => { if (overlay.Visible && shell?.Kind != "reports") return false; if (overlay.Visible) { closeOverlay(); refresh(); } else openReports(); return true; });
    }
    /// Esc: stops aiming a spell or placing, closes a panel, or lets go of the selection.
    void backKey()
    {
        if (FateOpen) return; // a captured city's fate must be chosen (Fate.cs)
        if (ribbonOpen) ToggleRibbon(false); // the rivals dropdown closes first
        else if (lensMenuOpen) ToggleLensMenu(false); // and the lenses
        else if (pinPlacing != null) { pinPlacing = null; if (pinsPanel?.Visible == true) RenderPins(); }
        else if (casting != null) { casting = null; refresh(); }
        else if (placing != null) { int id = placing.Value.city; placing = null; openCity(id); }
        else if (overlay.Visible) { closeOverlay(); refresh(); }
        else select(null);
    }
    /// The tile of what is selected, or null.
    int? SelectedTile()
    {
        if (sel == null) return null;
        if (sel.kind == "tile") return sel.id;
        if (sel.kind == "unit") { var u = unitById(s, sel.id); return u != null ? idx(s, u.x, u.y) : null; }
        var c = cityById(s, sel.id); return c != null ? idx(s, c.x, c.y) : null;
    }
    /// Selects the next (or previous) of the person's cities, in founding order, and looks at it; the city panel, if open, follows.
    bool cycleCity(int step)
    {
        var mine = s.cities.Where((c) => c.owner == ME).ToList();
        if (mine.Count == 0) return false;
        int cur = panelCity is int pc ? mine.FindIndex((c) => c.id == pc) : sel?.kind == "city" ? mine.FindIndex((c) => c.id == sel.id) : -1;
        var next = mine[((cur < 0 ? (step > 0 ? -1 : 0) : cur) + step + mine.Count) % mine.Count];
        centre(next.x, next.y);
        if (panelCity != null) openCity(next.id); else select(Sel.City(next.id));
        return true;
    }

    /// A pressed key, as a chord ("Ctrl+F", "Shift+Enter", "N"), through the key table. Returns false for keys the screen does not use.
    public bool PressChord(string chord)
    {
        if (!alive) return false;
        chord = Keys.Norm(chord);
        string? id = Keys.ActionFor(chord);
        // Shift with a key that has no Shift action of its own does what the key alone does
        if (id == null && chord.Contains("Shift+")) id = Keys.ActionFor(chord.Replace("Shift+", ""));
        if (id == null) return false;
        var a = Keys.Find(id)!;
        if (overlay.Visible && !a.AnyTime) return false;
        return Keys.Run(id);
    }

    // ---------- the key overlay (F1) ----------
    /// Every key in force, grouped, in a panel of the mood's dress.
    void openKeysOverlay()
    {
        Sfx.tap();
        var sh = MakeShell("keys", T.keys.overlayTitle, CloseBtn("close-keys", () => { closeOverlay(); refresh(); }), 640);
        // two columns: the turn, units, cities and panels at the left, the map's keys at the right
        var left = Ui.Col(6); var right = Ui.Col(6);
        left.SizeFlagsHorizontal = right.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        var grid = Ui.Row(24, left, right); grid.Name = "keys-grid";
        foreach (string g in Keys.GROUPS)
        {
            var col = Ui.Col(3, Ui.H4(T.keys.group(g), 4));
            foreach (var a in Keys.TABLE.Where((x) => x.Group == g))
            {
                bool works = Keys.Has(a.Id) || a.Id == "back";
                var key = Ui.Tag(Keys.ShowAll(a.Id), Ui.Well, works ? Ui.Lit : Ui.Ink2);
                var name = Ui.Text(a.Label, 13, works ? Ui.Ink : Ui.Ink2, 400, false, false); name.SizeFlagsHorizontal = SizeFlags.ExpandFill;
                col.AddChild(Ui.Named(Ui.Row(8, name, key), $"keyrow-{a.Id}"));
            }
            (g == "map" ? right : left).AddChild(col);
        }
        sh.Body.AddChild(grid);
        sh.Body.AddChild(Ui.Margin(Ui.Muted(T.keys.overlayNote, 12.5), 0, 8));
        ShowPanel(sh);
    }
    /// What the key overlay lists, one line an action: for tests.
    public string KeyOverlayText() => string.Join("; ", Keys.TABLE.Select((a) => $"{a.Label} = {Keys.ShowAll(a.Id)}"));

    // ---------- big moments ----------
    /// News that has to be seen, as the setting "Big moments" says: a sheet, a brief message, or only the notification.
    void ShowAlerts(List<LogEntry> alerts)
    {
        if (alerts.Count == 0 || Autoplay) return;
        if (Access.Moments == "full") { openNews(alerts); return; }
        if (Access.Moments == "brief") toast(string.Join(" · ", alerts.TakeLast(2).Select((l) => l.text)));
    }
    /// First contacts waiting, told briefly (or not at all) instead of one introduction after another: every realm met is
    /// marked as greeted at once, so a load with several contacts queued does not stack them. Returns true if it dealt with them.
    bool BriefContacts(List<int> fresh)
    {
        if (Access.Moments == "full" || fresh.Count == 0) return false;
        var p = s.players[ME]; p.greeted ??= new();
        foreach (int id in fresh) if (!p.greeted.Contains(id)) p.greeted.Add(id);
        if (Access.Moments == "brief") toast(T.access.met(fresh.Select((id) => RACES[s.players[id].race].name)));
        return true;
    }

    // ---------- the sentry ----------
    /// Enemies sighted near the person's cities or units, newest last (kept here, not in the match: the log is the rules').
    readonly List<LogEntry> sentryLog = new();
    /// Enemies in view at the last look, and those already told of this turn.
    HashSet<int>? sentryInView;
    readonly HashSet<int> sentryTold = new();
    int sentryTurn = -1;
    /// What the sentry has told, for tests.
    public IEnumerable<string> SentryTexts() => sentryLog.Select((l) => $"t{l.turn} @{l.x},{l.y}: {l.text}");

    /// Looks for enemies (realms at war with the person, raiders and lair units) that have come into view within three tiles of a
    /// city of the person's or two of a unit; each is told of once a turn, with a notification and a short message.
    void Sentry()
    {
        if (s.over || vis.Length != s.w * s.h) return;
        if (sentryTurn != s.turn) { sentryTurn = s.turn; sentryTold.Clear(); }
        var cities = s.cities.Where((c) => c.owner == ME).ToList();
        var units = s.units.Where((u) => u.owner == ME).ToList();
        var now = new HashSet<int>();
        var fresh = new List<(Unit u, string near)>();
        foreach (var e in s.units)
        {
            if (e.owner == ME || !(hostile(s, e.owner, ME) || e.roams != null) || vis[idx(s, e.x, e.y)] == 0) continue;
            now.Add(e.id);
            if (sentryInView == null || sentryInView.Contains(e.id) || sentryTold.Contains(e.id)) continue;
            var city = cities.FirstOrDefault((c) => dist(s, c.x, c.y, e.x, e.y) <= 3);
            var unit = city == null ? units.FirstOrDefault((u) => dist(s, u.x, u.y, e.x, e.y) <= 2) : null;
            if (city == null && unit == null) continue;
            fresh.Add((e, city != null ? city.name : T.access.nearUnit(unitDef(s, unit!).name.ToLowerInvariant())));
        }
        sentryInView = now;
        if (fresh.Count == 0) return;
        foreach (var (e, near) in fresh)
        {
            sentryTold.Add(e.id);
            var note = new LogEntry { turn = s.turn, player = ME, kind = "threat", alert = false, x = e.x, y = e.y, text = T.access.sentry(unitSide(e), unitDef(s, e).name, near) };
            sentryLog.Add(note); sentryStack.Add(note);
        }
        if (sentryLog.Count > 60) sentryLog.RemoveRange(0, sentryLog.Count - 60);
        if (!Autoplay && !Access.Muted.Contains("war"))
        {
            Sfx.notify();
            toast(sentryLog[^1].text + (fresh.Count > 1 ? $" (+{fresh.Count - 1})" : ""));
        }
    }
    /// The sentry's notices since the person's last turn ended, for the stack (emptied when the turn is ended).
    readonly List<LogEntry> sentryStack = new();

    // ---------- the bell's history: filters ----------
    /// The kind the history is filtered to (Access.KINDS), or null for all.
    string? historyFilter;
    Control HistoryFilters(List<LogEntry> past)
    {
        var row = Ui.Flow(); row.Name = "hist-filters";
        void chip(string? kind, string label, int count)
        {
            bool on = historyFilter == kind;
            var t = new Tap(on ? Ui.Well : Ui.Face, on ? Ui.Lit : Ui.Edge, 14, 9, 3, on ? 2 : 1, Ui.FaceHover) { Name = $"hist-filter-{kind ?? "all"}", TooltipText = T.access.filterTip };
            t.AddChild(Ui.Text($"{label} {count}", 12.5, on ? Ui.Lit : Ui.Ink, 600, false, false));
            Ui.Off(t, count == 0 && kind != null);
            t.Pressed += () => { historyFilter = kind; openNotes(); };
            row.AddChild(t);
        }
        chip(null, T.access.all, past.Count);
        foreach (string k in Access.KINDS) chip(k, T.access.kindName(k), past.Count((l) => Access.KindOf(l.kind) == k));
        return row;
    }
    /// The history lines shown at the last opening of the bell's panel.
    List<LogEntry> historyShown = new();
    /// The history as shown, for tests: the filter, the number of lines and their kinds.
    public string HistoryState() => $"filter {historyFilter ?? "all"}: {historyShown.Count} lines, kinds [{string.Join(",", historyShown.Select((l) => Access.KindOf(l.kind)).Distinct())}], first {(historyShown.Count > 0 ? historyShown[0].text : "none")}";
    /// What tapping a history line does: the place it happened (selected and looked at), or the panel its kind concerns.
    void HistoryGo(LogEntry l)
    {
        if (l.x != null && l.y != null) { closeOverlay(); centre(l.x.Value, l.y.Value); select(Sel.Tile(idx(s, l.x.Value, l.y.Value))); return; }
        closeOverlay();
        OpenNotice(l.kind ?? "news", new List<LogEntry> { l });
        if (shell == null) refresh();
    }
}

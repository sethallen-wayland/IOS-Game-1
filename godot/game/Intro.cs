// First contact: when your realm meets another people, a notice joins the stack and a short introduction opens, as in
// Civilization: their emblem and name, who they are, the rule they break, their own units and building, and on a True Start
// map their homeland.
using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Meridian.Core;
using static Meridian.Core.Engine;

namespace Meridian.Game;

public partial class MatchScreen
{
    /// Realms this player has met and not yet been introduced to (kept in the save, so none is missed: an introduction that
    /// could not open when they were met, because a panel was open or it was not this player's turn, opens at the next chance).
    List<int> freshContacts()
    {
        var p = s.players[ME];
        p.greeted ??= new();
        return (p.metRealms ?? new()).Where((id) => id != ME && id >= 0 && id < s.players.Count && s.players[id].alive && !p.greeted.Contains(id))
            .Distinct().OrderBy((id) => p.metOn.TryGetValue(Js.Str(id), out var on) ? on : 0).ThenBy((id) => id).ToList();
    }

    /// Opens the first introduction waiting, if no other panel is open and it is this player's turn.
    void IntroduceContacts()
    {
        if (shell != null || !myTurn() || s.over) return;
        var fresh = freshContacts();
        if (BriefContacts(fresh)) return; // access: "Big moments" brief or off: no sheets, all marked greeted at once (MatchAccess.cs)
        if (fresh.Count > 0) openIntro(fresh[0]);
    }

    void openIntro(int realm)
    {
        s.players[ME].greeted ??= new();
        if (!s.players[ME].greeted.Contains(realm)) s.players[ME].greeted.Add(realm);
        var o = s.players[realm]; var d = RACES[o.race];
        Sfx.tap();
        var sh = MakeShell("intro", T.match.intro.title, CloseBtn("close-intro", () => { closeOverlay(); refresh(); IntroduceContacts(); }), 560);
        var head = Ui.Row(12, new TokenView(global::Meridian.Game.Shell.emblem(o.race), Palette.Player(o.race), Palette.Ink(o.race), 52) { SizeFlagsVertical = SizeFlags.ShrinkCenter },
            Ui.Expand(Ui.Col(2, Ui.Text(T.match.intro.heading(d.name), 19, Ui.Lit, 700, true, false),
                Ui.Muted(s.players[ME].metOn.TryGetValue(Js.Str(realm), out var on) ? $"{T.match.intro.met} {N(on)}" : "", 12.5))));
        sh.Body.AddChild(head);
        sh.Body.AddChild(Ui.Margin(Ui.Text(T.match.intro.who.GetValueOrDefault(o.race, ""), 14.5, Ui.Ink), 0, 8, 0, 4));
        foreach (var c in global::Meridian.Game.Shell.raceInfo(o.race, 13.5)) sh.Body.AddChild(c);
        if (s.map == "truestart" && T.match.intro.home.TryGetValue(o.race, out var home))
            sh.Body.AddChild(Ui.Margin(Ui.Row(6, new IconView("compass", 14, Ui.Gold, true), Ui.Text($"{T.match.intro.homeland}: {home}", 13.5, Ui.Ink2)), 0, 6));
        sh.Body.AddChild(Ui.Margin(Ui.Muted(T.match.intro.rival, 12.5), 0, 6));
        var cap = s.cities.FirstOrDefault((c) => c.owner == realm && c.capital);
        bool seen = cap != null && s.players[ME].explored[idx(s, cap.x, cap.y)] == 1;
        var greet = Ui.Btn(T.match.intro.greet, "primary", () => { closeOverlay(); refresh(); IntroduceContacts(); }, "intro-ok");
        var show = seen ? Ui.Btn(T.match.intro.seeCapital, "act", () => { closeOverlay(); centre(cap!.x, cap.y); select(Sel.Tile(idx(s, cap.x, cap.y))); }, "intro-show") : null;
        sh.Body.AddChild(Ui.Margin(Ui.Row(8, greet, show), 0, 10));
        ShowPanel(sh);
    }
}

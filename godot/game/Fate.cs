// The fate of a captured city: when your soldiers take a city, a sheet asks what becomes of it (keep, sack, burn, or give it
// back to its founders), as in Total War. The choice is made there and then: the sheet has no close button or "later", Esc does
// not close it, and if another panel was opened over it, it comes back as soon as that one closes. The rules are in Siege.cs.
using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Meridian.Core;
using static Meridian.Core.Engine;

namespace Meridian.Game;

public partial class MatchScreen
{
    /// Opens the fate sheet for a city just taken whenever no other panel is open on this player's turn, until its fate is decided.
    void AskFates()
    {
        if (Autoplay || shell != null || overlay.Visible || busy || !myTurn() || s.over) return;
        var c = s.cities.FirstOrDefault((k) => k.fateFor == ME);
        if (c != null) openFate(c);
    }
    /// True while the fate sheet is up: it cannot be closed without a choice.
    bool FateOpen => overlay.Visible && shell?.Kind == "fate";

    void openFate(City c)
    {
        Sfx.tap();
        var sh = MakeShell("fate", T.siege.title, null, 560);
        string? fromName = c.takenFrom is int f && f != NEUTRAL ? knownName(s, ME, f) : null;
        sh.Body.AddChild(Ui.Text(T.siege.heading(c.name), 19, Ui.Lit, 700, true, false));
        sh.Body.AddChild(Ui.Muted(fromName != null ? T.siege.from(fromName, c.size) : T.siege.fromRaiders, 12.5));
        sh.Body.AddChild(Ui.Margin(Ui.Text(T.siege.ask, 14, Ui.Ink), 0, 8, 0, 6));
        int? back = returnTo(s, c, ME);
        var rows = new (string fate, string label, string what, string kind)[]
        {
            ("keep", T.siege.keep, T.siege.keepWhat, "primary"),
            ("sack", T.siege.sack, T.siege.sackWhat(sackGold(s, c), Math.Max(1, c.size / 2)), "act"),
            ("burn", T.siege.burn, T.siege.burnWhat(burnGold(s, c)), "act"),
            ("return", back != null ? T.siege.giveBack(knownName(s, ME, back.Value)) : T.siege.giveBackNone, T.siege.giveBackWhat(FREED_FAME), "act"),
        };
        foreach (var (fate, label, what, kind) in rows)
        {
            string? why = fateBlock(s, ME, c, fate);
            var btn = Ui.Btn(label, kind, () => { closeOverlay(); if (act(new Act { type = "fate", city = c.id, fate = fate })) Sfx.build(); refresh(); }, "fate-" + fate);
            btn.CustomMinimumSize = new Vector2(Ui.Px(190), 0);
            Ui.Off(btn, why != null); btn.Disabled = why != null;
            var line = Ui.Muted(why ?? what, 13);
            line.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            sh.Body.AddChild(Ui.Margin(Ui.Row(12, btn, line), 0, 4));
        }
        ShowPanel(sh);
    }
}

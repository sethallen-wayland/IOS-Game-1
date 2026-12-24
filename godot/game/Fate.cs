// The fate of a captured city: when your soldiers take a city, a sheet asks what becomes of it (keep, sack, burn, or give it
// back to its founders), as in Total War. Leaving it undecided keeps it when the turn ends. The rules are in Siege.cs.
using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Meridian.Core;
using static Meridian.Core.Engine;

namespace Meridian.Game;

public partial class MatchScreen
{
    /// Captured cities whose sheet has already opened once (it does not open again by itself; the end-turn button leads back).
    readonly HashSet<int> fateAsked = new();

    /// Opens the fate sheet for a city just taken, once, if no other panel is open and it is this player's turn.
    void AskFates()
    {
        if (Autoplay || shell != null || overlay.Visible || busy || !myTurn() || s.over) return;
        var c = s.cities.FirstOrDefault((k) => k.fateFor == ME && !fateAsked.Contains(k.id));
        if (c != null) openFate(c);
    }

    void openFate(City c)
    {
        fateAsked.Add(c.id);
        Sfx.tap();
        void later() { closeOverlay(); refresh(); }
        var sh = MakeShell("fate", T.siege.title, CloseBtn("close-fate", later), 560);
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
        var wait = Ui.Btn(T.siege.later, "act", later, "fate-later");
        sh.Body.AddChild(Ui.Margin(Ui.Row(0, wait), 0, 10, 0, 0));
        ShowPanel(sh);
    }
}

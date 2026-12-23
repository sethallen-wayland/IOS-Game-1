// A warning in the top bar when a rival the player has met is close to winning: most matches end in a victory the player only
// hears of one step before it (the rules' own warning, Victory.cs). From four fifths of the way, the closest such rival is named
// in a red pill with their figures; a click opens the ways to win.
using System;
using System.Linq;
using Godot;
using Meridian.Core;
using static Meridian.Core.Engine;

namespace Meridian.Game;

public partial class MatchScreen
{
    /// How far along a victory must be before the pill shows.
    const double RIVAL_NEAR_SHARE = 0.8;

    Control? RivalNearWin()
    {
        if (s.over) return null;
        (int id, string kind, Progress p, double share)? best = null;
        foreach (var o in s.players)
        {
            if (o.id == ME || !o.alive || !hasMet(s, ME, o.id)) continue;
            var pr = victoryProgress(s, o.id);
            foreach (var kind in EARLY_VICTORIES)
            {
                var p = pr[kind];
                if (!p.open || p.need <= 0 || (kind == "conquest" && p.have < 2)) continue;
                double share = (double)p.have / p.need;
                if (share >= RIVAL_NEAR_SHARE && (best == null || share > best.Value.share)) best = (o.id, kind, p, share);
            }
        }
        if (best is not var (id, k, prog, _)) return null;
        int mine = victoryProgress(s, ME)[k].have;
        string who = raceName(id), name = VICTORY_NAME[k];
        var tap = new Tap(new Color(Ui.Warn, 0.16f), Ui.Warn, 12, 8, 2) { Name = "rival-near", SizeFlagsVertical = SizeFlags.ShrinkCenter, TooltipText = T.rivalNear.tip(who, name, prog.have, prog.need, mine) };
        tap.AddChild(Ui.Row(5, new IconView("target", 14, Ui.Warn, true), Ui.Text(T.rivalNear.pill(who, name, prog.have, prog.need), 12.5, Ui.Warn, 700, false, false)));
        tap.Pressed += () => { Sfx.tap(); openRealm(false, "overview"); };
        return tap;
    }
}

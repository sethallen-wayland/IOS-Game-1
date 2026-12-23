// The map lenses behind one button. The tray at the top right had eleven round buttons, eight of them lenses; now one "Lenses"
// button stands for all eight and drops them as a grid of labelled tiles under the tray (each tile keeps its old name, lens-<k>,
// and the keys 1-7 still work without opening it). The button lights while a context lens or the pins are on.
using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Meridian.Core;
using static Meridian.Core.Engine;

namespace Meridian.Game;

public partial class MatchScreen
{
    PanelContainer lensMenuBox = null!;
    GridContainer elLensMenu = null!;
    /// True while the lens grid is open.
    bool lensMenuOpen;

    void BuildLensMenu()
    {
        lensMenuBox = new PanelContainer { Name = "lensmenu", Visible = false };
        lensMenuBox.AddThemeStyleboxOverride("panel", Ui.Grim ? Ui.Frame("panel", new Color(Ui.PanelBg, 0.96f), Ui.Trim, 10, 1, 8, 6, 5) : Shadowed(Ui.Box(new Color(Ui.PanelBg, 0.94f), new Color(Ui.Trim, 0.7f), 14, 1, 8, 6), 5));
        elLensMenu = new GridContainer { Name = "lensmenu-grid", Columns = 4 };
        lensMenuBox.AddChild(elLensMenu);
        AddChild(lensMenuBox);
    }

    /// Which lenses are on: the three overlays, the one context lens, and the pins list.
    List<string> LensesOn()
    {
        var on = new List<string>();
        if (lens.yields) on.Add("yields");
        if (lens.borders) on.Add("borders");
        if (lens.resources) on.Add("resources");
        if (lens.mode != null) on.Add(lens.mode);
        if (pinsPanel?.Visible == true) on.Add("pins");
        return on;
    }

    /// The tray's one lens button.
    Control LensMenuButton()
    {
        var on = LensesOn();
        string names = on.Count == 0 ? T.lensMenu.none : string.Join(", ", on.Select(LensLabel));
        // lit while a lens beyond the everyday overlays (borders, resources, yields) is on, so it is not forgotten
        bool special = lens.mode != null || pinsPanel?.Visible == true;
        return Ui.Icon("lens-yields", "lens-menu", T.lensMenu.tip(names, lensMenuOpen), () => ToggleLensMenu(), T.lensMenu.label, "round", special || lensMenuOpen ? "on" : "quiet");
    }

    static string LensLabel(string k) => T.match.lens.TryGetValue(k, out var a) ? a : T.mapx.lens.TryGetValue(k, out var b) ? b : k;

    void ToggleLensMenu(bool? open = null)
    {
        bool want = open ?? !lensMenuOpen;
        if (want == lensMenuOpen) return;
        lensMenuOpen = want; Sfx.tap(); refreshBars();
    }

    /// Fills the grid (when open): the three overlays, which add to each other, then the four context lenses, of which one is
    /// on at a time, then the pins. Each tile says its key.
    void RefreshLensMenu()
    {
        if (elLensMenu == null) return;
        lensMenuBox.Visible = lensMenuOpen && !s.over;
        if (!lensMenuBox.Visible) { Ui.Clear(elLensMenu); return; }
        var kids = new List<Control?>();
        int key = 1;
        foreach (var (k, label) in T.match.lens)
        {
            bool on = k == "yields" ? lens.yields : k == "borders" ? lens.borders : lens.resources;
            kids.Add(Ui.Icon($"lens-{k}", $"lens-{k}", $"{T.match.lensTip.lens(label, T.match.lensTip.what[k], on)} · {T.lensMenu.key(key++)}", () => PressLens(k), label, "tile", on ? "on" : "quiet"));
        }
        foreach (string k in Lenses.MODES)
        {
            bool on = lens.mode == k;
            string what = T.mapx.lensWhat[k];
            if (k == "dread") what += $" · {T.mapx.dreadNow(Math.Floor(s.dark.dread))}";
            kids.Add(Ui.Icon(Lenses.ICON[k], $"lens-{k}", T.mapx.lensTip(T.mapx.lens[k], what, on, key++), () => SetLensMode(k), T.mapx.lens[k], "tile", on ? "on" : "quiet"));
        }
        bool pins = pinsPanel?.Visible == true;
        kids.Add(Ui.Icon("target", "lens-pins", T.mapx.lensTip(T.mapx.lens["pins"], T.mapx.lensWhat["pins"], pins, 8).Replace(" (8)", ""), () => TogglePins(), T.mapx.lens["pins"], "tile", pins ? "on" : "quiet"));
        Ui.Fill(elLensMenu, kids);
    }

    /// Puts the open grid under the tray, at its right edge. Returns the grid's foot (or `top` when closed), for the notices.
    float PlaceLensMenu(float W, float m, float top)
    {
        if (lensMenuBox == null || !lensMenuBox.Visible) return top;
        var sz = lensMenuBox.GetCombinedMinimumSize();
        lensMenuBox.Size = sz; lensMenuBox.Position = new Vector2(W - sz.X - m, top);
        return top + sz.Y;
    }
}

// The panels group's touches to the city panel (previous and next city, what it last built, its range lit on the map), the
// lens tray's buttons for Reports and the encyclopedia, and the keys that go with them.
using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Meridian.Core;
using static Meridian.Core.Engine;

namespace Meridian.Game;

public partial class MatchScreen
{
    /// The person's cities in the order the arrows go through them: the capital first, then by when they were founded.
    List<City> MyCities() => s.cities.Where((c) => c.owner == ME).OrderBy((c) => c.capital ? 0 : 1).ThenBy((c) => c.id).ToList();

    /// The city panel's heading buttons: the previous city, the next, then the close button.
    Control CityHeadButtons(City c, Control close)
    {
        var list = MyCities();
        var prev = Ui.Icon("back", "city-prev", T.panels.city.prev, () => CycleCity(-1), null, "bar");
        var next = Ui.Icon("play", "city-next", T.panels.city.next, () => CycleCity(1), null, "bar");
        prev.Disabled = next.Disabled = list.Count < 2;
        return Ui.Row(6, prev, next, close);
    }
    /// Opens the city before or after the one on the city panel, and looks at it.
    void CycleCity(int step)
    {
        var list = MyCities();
        if (panelCity == null || list.Count < 2) return;
        int at = list.FindIndex((c) => c.id == panelCity.Value);
        var c = list[((at < 0 ? 0 : at) + step + list.Count) % list.Count];
        Sfx.tap();
        centre(c.x, c.y);
        openCity(c.id);
    }

    /// "Last built: X (turn N)", from the realm's news (the log keeps "<city> completed <thing>").
    Control LastBuiltLine(City c)
    {
        string head = $"{c.name} completed ";
        var l = s.log.LastOrDefault((e) => e.player == ME && e.x == c.x && e.y == c.y && e.text.StartsWith(head, StringComparison.Ordinal));
        var text = l != null ? T.panels.city.lastBuilt(l.text[head.Length..], l.turn) : T.panels.city.nothingBuilt;
        var row = Ui.Row(6, new IconView("hourglass", 13, Ui.Ink2, true), Ui.Text(text, 12.5, Ui.Ink2, 400, false, false));
        row.Name = "last-built";
        return row;
    }

    /// The tiles a city holds, to be lit on the map while its panel is open (as the tiles a unit can reach are lit).
    Dictionary<int, double> CityRange(City c)
    {
        var d = new Dictionary<int, double>();
        foreach (int i in cityTiles(s, c)) d[i] = 0;
        return d;
    }

    /// The lens tray's buttons for the Reports panel and the encyclopedia.
    IEnumerable<Control?> PanelsLensButtons()
    {
        yield return Ui.Icon("reports", "reports", T.panels.reports.button, () => openReports(), null, "round", "quiet");
        yield return Ui.Icon("pedia", "pedia", T.panels.pedia.button, () => openPedia(), null, "round", "quiet");
    }

    /// keys: panels. Comma and full stop go through the cities while the city panel is open; O opens Reports; F1 the encyclopedia.
    bool PanelsKey(Key key)
    {
        bool open = overlay.Visible;
        if (open && shell?.Kind == "city" && key is Godot.Key.Comma or Godot.Key.Period) { CycleCity(key == Godot.Key.Comma ? -1 : 1); return true; }
        if (key == Godot.Key.F1) { if (shell?.Kind == "pedia" && open) { closeOverlay(); refresh(); } else openPedia(); return true; }
        if (key == Godot.Key.O && (!open || shell?.Kind == "reports")) { if (open) { closeOverlay(); refresh(); } else openReports(); return true; }
        return false;
    }

    /// For tests: the city on the city panel, how many tiles are lit as its range and worked, and its last-built line.
    public string CityPanelState()
    {
        if (shell?.Kind != "city" || panelCity == null) return "city panel not open";
        var c = cityById(s, panelCity.Value)!;
        var v = Map.View;
        return $"city {c.name} (#{c.id}, {MyCities().FindIndex((x) => x.id == c.id) + 1} of {MyCities().Count}); range lit {v.moves?.Count ?? 0} of {cityTiles(s, c).Count}; worked lit {v.worked?.Count ?? 0}; {(FindChild("last-built", true, false) is Node lb ? string.Join(" ", lb.GetChildren().OfType<Label>().Select((l) => l.Text)) : "no last-built line")}";
    }
}

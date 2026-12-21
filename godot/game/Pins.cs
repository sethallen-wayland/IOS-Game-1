// Map pins (ui-map): the person's own marks on the map, each a small picture and a short label, shown on the map and the minimap
// and listed in the pins panel (jump to, rename, delete). They are kept in the profile, per match, never in the match itself.
using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Meridian.Core;
using static Meridian.Core.Engine;

namespace Meridian.Game;

/// One map pin: a tile, a picture (one of MapPins.ICONS) and a short label.
public sealed class MapPin { public int x; public int y; public string icon = "star"; public string label = ""; }

public static class MapPins
{
    /// The pictures a pin may wear.
    public static readonly string[] ICONS = { "star", "target", "found", "attack", "compass" };
    public const int MAX_LABEL = 24;

    /// Draws a pin standing on a point of the map: a stem, a round head with its picture, and its label on a plate below.
    public static void Draw(Canvas2D ctx, MapPin p, double x, double y)
    {
        ctx.lineWidth = 1.5; ctx.strokeStyle = "#10191b";
        ctx.fillStyle = "#10191b";
        ctx.beginPath(); ctx.moveTo(x, y); ctx.lineTo(x - 4, y - 14); ctx.lineTo(x + 4, y - 14); ctx.closePath(); ctx.fill();
        ctx.fillStyle = "#f3e2b0";
        ctx.beginPath(); ctx.arc(x, y - 22, 11, 0, Math.PI * 2); ctx.fill(); ctx.stroke();
        Icons.drawMono(ctx, Icons.Has(p.icon) ? p.icon : "star", x, y - 22, 14, "#3a2a14");
        if (string.IsNullOrEmpty(p.label)) return;
        ctx.font = "700 11px Georgia, serif"; ctx.textAlign = "center"; ctx.textBaseline = "middle";
        double w = ctx.measureText(p.label).width + 12;
        ctx.fillStyle = "rgba(16,25,27,0.86)";
        ctx.beginPath(); ctx.roundRect(x - w / 2, y + 3, w, 16, 7); ctx.fill();
        ctx.fillStyle = "#f6edd2"; ctx.fillText(p.label, x, y + 11);
    }
}

public partial class MatchScreen
{
    PanelContainer? pinsPanel; VBoxContainer pinsBody = null!;
    LineEdit? pinLabelEdit;
    string pinIcon = "star";
    /// The label of a pin waiting for a click on the map ("Pin here" was pressed), or null.
    string? pinPlacing;
    int renamingPin = -1;
    List<MapPin>? localPins;

    /// The key of this match's pins in the profile: its seed, size, kind of world and the person's race.
    public string PinKey => $"{s.seed}|{s.size}|{s.map}|{s.players[ME].race}";
    Profile? PinProfile => host is Main m ? m.Shell?.profile : null;
    /// This match's pins (made on first use).
    public List<MapPin> Pins
    {
        get
        {
            var p = PinProfile;
            if (p == null) return localPins ??= new List<MapPin>();
            p.pins ??= new();
            if (!p.pins.TryGetValue(PinKey, out var l) || l == null) p.pins[PinKey] = l = new List<MapPin>();
            return l;
        }
    }
    void SavePins() { host.SaveProfile(); Map.View.pins = Pins; Map.Repaint(); MinimapDirty(); if (pinsPanel?.Visible == true) RenderPins(); }

    public MapPin AddPin(int x, int y, string? label, string? icon = null)
    {
        int i = idx(s, x, y);
        var pin = new MapPin { x = i % s.w, y = i / s.w, icon = icon != null && MapPins.ICONS.Contains(icon) ? icon : pinIcon, label = Clean(label) };
        if (pin.label == "") pin.label = $"{T.mapx.pinDefault} {Pins.Count + 1}";
        Pins.Add(pin);
        SavePins();
        return pin;
    }
    public bool RemovePin(int k) { if (k < 0 || k >= Pins.Count) return false; Pins.RemoveAt(k); renamingPin = -1; SavePins(); return true; }
    public bool RenamePin(int k, string label) { if (k < 0 || k >= Pins.Count) return false; Pins[k].label = Clean(label); if (Pins[k].label == "") Pins[k].label = T.mapx.pinDefault; renamingPin = -1; SavePins(); return true; }
    static string Clean(string? label) { var t = (label ?? "").Replace(";", " ").Replace("\n", " ").Trim(); return t.Length > MapPins.MAX_LABEL ? t[..MapPins.MAX_LABEL] : t; }
    public string PinsText() => string.Join("; ", Pins.Select((p, k) => $"{k}: {p.icon} {T.mapx.pinAt(p.label, p.x, p.y)}"));

    void BuildPinsPanel()
    {
        pinsPanel = new PanelContainer { Name = "pins", Visible = false };
        pinsPanel.AddThemeStyleboxOverride("panel", Ui.Grim ? Ui.Frame("panel", new Color(Ui.PanelBg, 0.97f), Ui.Trim, 10, 1, 10, 8, 8) : Shadowed(Ui.Box(new Color(Ui.PanelBg, 0.96f), Ui.Trim, 10, 1, 10, 8), 8));
        pinsBody = Ui.Col(5); pinsBody.CustomMinimumSize = new Vector2(Ui.Px(250), 0);
        pinsPanel.AddChild(pinsBody);
        AddChild(pinsPanel);
        Map.View.pins = Pins;
    }
    void TogglePins()
    {
        if (pinsPanel == null) return;
        pinsPanel.Visible = !pinsPanel.Visible;
        if (!pinsPanel.Visible) { pinPlacing = null; renamingPin = -1; }
        else RenderPins();
        Sfx.tap(); refreshBars();
    }
    public bool PinsOpen => pinsPanel?.Visible == true;

    /// The pins panel: a row to make a pin (picture, label, Pin here), then the pins with Jump to, Rename and Delete.
    void RenderPins()
    {
        var kids = new List<Control?>();
        var title = Ui.Text(T.mapx.pinsTitle, 14.5, Ui.Ink, 700, true, false); title.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        kids.Add(Ui.Row(6, new IconView("target", 15, Ui.Lit, true), title, Ui.Icon("close", "pins-close", T.mapx.close, () => TogglePins(), null, "mini", "bare")));
        var icons = Ui.Row(4);
        foreach (var k in MapPins.ICONS)
            icons.AddChild(Ui.Icon(k, $"pin-icon-{k}", T.mapx.pinIcon[k], () => { pinIcon = k; RenderPins(); }, null, "mini", pinIcon == k ? "on" : "quiet"));
        kids.Add(icons);
        string keep = pinLabelEdit?.Text ?? "";
        pinLabelEdit = new LineEdit { Name = "pin-label", PlaceholderText = T.mapx.pinLabel, Text = keep, MaxLength = MapPins.MAX_LABEL, SizeFlagsHorizontal = SizeFlags.ExpandFill };
        pinLabelEdit.AddThemeFontSizeOverride("font_size", Ui.Fs(13));
        var add = Ui.Btn(T.mapx.pinHere, pinPlacing != null ? "armed" : "act", () => { pinPlacing = pinLabelEdit?.Text ?? ""; GetViewport().GuiReleaseFocus(); RenderPins(); }, "pin-add");
        kids.Add(Ui.Row(6, pinLabelEdit, add));
        if (pinPlacing != null) kids.Add(Ui.Text(T.mapx.pinPlace, 12, Ui.Lit, 600));
        if (Pins.Count == 0) kids.Add(Ui.Muted(T.mapx.noPins, 12.5));
        for (int k = 0; k < Pins.Count; k++)
        {
            int at = k; var p = Pins[k];
            Control name;
            if (renamingPin == k)
            {
                var ed = new LineEdit { Name = $"pin-edit-{k}", Text = p.label, MaxLength = MapPins.MAX_LABEL, SizeFlagsHorizontal = SizeFlags.ExpandFill };
                ed.TextSubmitted += (txt) => RenamePin(at, txt);
                name = ed;
                Callable.From(() => { if (IsInstanceValid(ed)) ed.GrabFocus(); }).CallDeferred();
            }
            else { var l = Ui.Clip(T.mapx.pinAt(p.label, p.x, p.y), 12.5, Ui.Ink, 600); l.Name = $"pin-name-{k}"; l.SizeFlagsHorizontal = SizeFlags.ExpandFill; name = l; }
            kids.Add(Ui.Row(4, new IconView(p.icon, 15, null, false), name,
                Ui.Icon("moves", $"pin-jump-{k}", T.mapx.jump, () => { centre(p.x, p.y); Sfx.tap(); }, null, "mini", "quiet"),
                Ui.Icon("swap", $"pin-rename-{k}", T.mapx.rename, () => { if (renamingPin == at && pinsBody.FindChild($"pin-edit-{at}", true, false) is LineEdit e) RenamePin(at, e.Text); else { renamingPin = at; RenderPins(); } }, null, "mini", renamingPin == k ? "on" : "quiet"),
                Ui.Icon("close", $"pin-del-{k}", T.mapx.delete, () => RemovePin(at), null, "mini", "quiet")));
        }
        Ui.Fill(pinsBody, kids);
    }

    /// A tap on the map while a pin waits for its tile: the pin goes there. True when the tap was used.
    bool PinTap(int tx, int ty)
    {
        if (pinPlacing == null) return false;
        string label = pinPlacing; pinPlacing = null;
        AddPin(tx, ty, label);
        if (pinLabelEdit != null) pinLabelEdit.Text = "";
        RenderPins();
        Sfx.tap();
        return true;
    }
}

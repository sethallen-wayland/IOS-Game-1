// The settings page's part for access (the size of the interface and its letters, tooltips, the hover card, lenses, colours,
// big moments, the camera, muted notifications) and the Keys page, where every action's key can be changed by pressing a new one.
using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Meridian.Game;

public partial class Shell
{
    /// The action whose new key is awaited on the Keys page, or null.
    string? capturing;
    /// The last change of key on the Keys page (for tests): "next-unit = J (swapped with ...)".
    public string? LastBind { get; private set; }

    /// The settings and the window take the profile's access settings again; the page on screen is built again where it was scrolled to.
    void applyAccess()
    {
        Access.Apply(profile.settings, GetWindow());
        var scroll = pageHost.GetChildCount() > 0 ? pageHost.GetChild(0) as ScrollContainer : null;
        int at = scroll?.ScrollVertical ?? 0;
        Restyle();
        var again = pageHost.GetChildCount() > 0 ? pageHost.GetChild(pageHost.GetChildCount() - 1) as ScrollContainer : null;
        if (again != null && at > 0) Callable.From(() => { if (IsInstanceValid(again)) again.ScrollVertical = at; }).CallDeferred();
    }

    /// The access rows of the settings page. `line` makes a row that shows a value and does something when pressed (Shell.settings).
    Control accessRows(Func<string, string, Func<string>, Func<bool>, Action, Tap> line)
    {
        var set = profile.settings;
        Tap toggle(string id, string label, Func<bool> get, Action<bool> put) => line(id, label, () => get() ? T.settings.on : T.settings.off, get, () => put(!get()));
        static T2 next<T2>(T2[] all, T2 now) => all[(Math.Max(0, Array.IndexOf(all, now)) + 1) % all.Length];

        // the interface's size: a slider of six steps, put in force when it is let go (the page is laid out again at the new size)
        var box = new PanelContainer { Name = "set-uiscale", CustomMinimumSize = new Vector2(0, Ui.Px(44)) };
        box.AddThemeStyleboxOverride("panel", Ui.Frame("plate", Ui.Face, Ui.Edge, 10, 1, 14, 6));
        var l = Ui.Text(T.access.uiScale, 15, Ui.Ink, 400, false, false); l.SizeFlagsVertical = SizeFlags.ShrinkCenter; l.CustomMinimumSize = new Vector2(Ui.Px(128), 0);
        var v = Ui.Text($"{set.uiScale}%", 15, Ui.Ink, 700, false, false); v.Name = "value"; v.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        v.CustomMinimumSize = new Vector2(Ui.Px(52), 0); v.HorizontalAlignment = HorizontalAlignment.Right;
        var sl = new HSlider { Name = "slider", MinValue = 0, MaxValue = Access.SCALES.Length - 1, Step = 1, TickCount = Access.SCALES.Length, TicksOnBorders = true,
            Value = Math.Max(0, Array.IndexOf(Access.SCALES, set.uiScale)), SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ShrinkCenter, FocusMode = FocusModeEnum.All };
        sl.AddThemeStyleboxOverride("slider", Ui.Box(Ui.Well, Ui.Edge, 4, 1, 0, 3));
        var fill = Ui.Box(Ui.Good, Ui.Good, 4, 1, 0, 3);
        sl.AddThemeStyleboxOverride("grabber_area", fill); sl.AddThemeStyleboxOverride("grabber_area_highlight", fill);
        bool dragging = false;
        void commit()
        {
            int want = Access.SCALES[Math.Clamp((int)sl.Value, 0, Access.SCALES.Length - 1)];
            if (want == set.uiScale) return;
            set.uiScale = want; persist(); Sfx.tap(); applyAccess();
        }
        sl.DragStarted += () => dragging = true;
        sl.ValueChanged += (x) => { v.Text = $"{Access.SCALES[Math.Clamp((int)x, 0, Access.SCALES.Length - 1)]}%"; if (!dragging) commit(); };
        sl.DragEnded += (changed) => { dragging = false; commit(); };
        box.AddChild(Ui.Row(10, l, sl, v));
        box.TooltipText = T.access.uiScaleTip;

        // the kinds of notification kept out of the stack: a chip for each, lit when muted
        var chips = Ui.Flow();
        chips.Name = "set-muted";
        foreach (string kind in Access.KINDS)
        {
            bool on = set.muted.Contains(kind);
            var chip = new Tap(on ? Ui.Well : Ui.Face, on ? Ui.Warn : Ui.Edge, 14, 10, 4, on ? 2 : 1, Ui.FaceHover) { Name = $"mute-{kind}", TooltipText = T.access.muteTip(T.access.kindName(kind), on) };
            chip.AddChild(Ui.Row(5, new IconView(on ? "close" : "bell", 13, on ? Ui.Warn : Ui.Ink2, true), Ui.Text(T.access.kindName(kind), 13.5, on ? Ui.Warn : Ui.Ink, 600, false, false)));
            chip.Pressed += () =>
            {
                if (!set.muted.Remove(kind)) set.muted.Add(kind);
                persist(); Sfx.tap(); applyAccess();
            };
            chips.AddChild(chip);
        }
        var mutedRow = new PanelContainer { Name = "set-muted-row" };
        mutedRow.AddThemeStyleboxOverride("panel", Ui.Frame("plate", Ui.Face, Ui.Edge, 10, 1, 14, 8));
        mutedRow.AddChild(Ui.Col(6, Ui.Text(T.access.muted, 15, Ui.Ink, 400, false, false), Ui.Text(T.access.mutedNote, 12.5, Ui.Ink2), chips));

        var keys = Ui.Btn(T.access.keysPage, "wide", () => { Sfx.tap(); keysPage(); }, "set-keys");
        return Ui.Col(10,
            Ui.H4(T.access.heading, 8),
            box,
            line("set-textsize", T.access.textSize, () => T.access.textSizeName(set.textSize), () => set.textSize != "normal", () => { set.textSize = next(Access.TEXT_SIZES, set.textSize); persist(); applyAccess(); }),
            line("set-tipdelay", T.access.tipDelay, () => T.access.delayName(set.tipDelay), () => false, () => { set.tipDelay = next(Access.TIP_DELAYS, set.tipDelay); Access.Apply(set, GetWindow()); }),
            line("set-hoverdelay", T.access.hoverDelay, () => T.access.ms(set.hoverDelay), () => false, () => { set.hoverDelay = next(Access.HOVER_DELAYS, set.hoverDelay); Access.Apply(set, GetWindow()); }),
            toggle("set-lensauto", T.access.lensAuto, () => set.lensAuto, (x) => { set.lensAuto = x; Access.Apply(set, GetWindow()); }),
            line("set-colours", T.access.colours, () => T.access.coloursName(set.colours), () => set.colours == "safe", () => { set.colours = set.colours == "safe" ? "standard" : "safe"; persist(); applyAccess(); }),
            Ui.H4(T.access.interruptions, 8),
            line("set-moments", T.access.moments, () => T.access.momentsName(set.moments), () => false, () => { set.moments = next(Access.MOMENTS, set.moments); Access.Apply(set, GetWindow()); }),
            toggle("set-follow", T.access.follow, () => set.followUnit, (x) => { set.followUnit = x; Access.Apply(set, GetWindow()); }),
            mutedRow,
            keys);
    }

    // ---------- the Keys page ----------
    /// Every action with its keys. Pressing a row waits for a new key (Esc cancels); a key another action had is swapped.
    public void keysPage()
    {
        wear(null);
        var col = new List<Control?> { header(T.keys.title, settings), Ui.Margin(Ui.Muted(capturing != null ? T.keys.pressNow(Keys.Find(capturing)!.Label) : T.keys.intro, 13), 0, 0, 0, 6) };
        foreach (string g in Keys.GROUPS)
        {
            col.Add(Ui.H4(T.keys.group(g), 10));
            foreach (var a in Keys.TABLE.Where((x) => x.Group == g))
            {
                bool waiting = capturing == a.Id;
                var t = new Tap(waiting ? Ui.Well : Ui.Face, waiting ? Ui.Lit : Ui.Edge, 10, 14, 5, waiting ? 2 : 1, Ui.FaceHover) { Name = $"bind-{a.Id}", CustomMinimumSize = new Vector2(0, Ui.Px(38)) };
                var name = Ui.Text(a.Label, 14.5, Ui.Ink, 400, false, false); name.SizeFlagsHorizontal = SizeFlags.ExpandFill; name.SizeFlagsVertical = SizeFlags.ShrinkCenter;
                var key = Ui.Text(waiting ? T.keys.waiting : Keys.ShowAll(a.Id), 14.5, waiting ? Ui.Lit : a.Fixed ? Ui.Ink2 : Ui.Good, 700, false, false);
                key.Name = "value"; key.SizeFlagsVertical = SizeFlags.ShrinkCenter;
                t.AddChild(Ui.Row(8, name, key));
                if (a.Fixed) { t.Disabled = true; t.TooltipText = T.keys.fixedTip; }
                else
                {
                    t.TooltipText = T.keys.bindTip;
                    var id = a.Id;
                    t.Pressed += () => { Sfx.tap(); capturing = capturing == id ? null : id; keysPage(); };
                }
                col.Add(t);
            }
        }
        var reset = Ui.Btn(T.keys.reset, "wide", () => { Sfx.tap(); capturing = null; Keys.Reset(); profile.settings.keys = new(); Keys.Use(profile.settings.keys); persist(); flash(T.keys.resetDone); keysPage(); }, "keys-reset");
        col.Add(Ui.Margin(reset, 0, 14));
        int at = Screen == "keys" && pageHost.GetChildCount() > 0 && pageHost.GetChild(0) is ScrollContainer sc ? sc.ScrollVertical : 0;
        page("keys", 560, false, () => { capturing = null; settings(); }, null, col.ToArray());
        if (at > 0 && pageHost.GetChildCount() > 0 && pageHost.GetChild(pageHost.GetChildCount() - 1) is ScrollContainer again)
            Callable.From(() => { if (IsInstanceValid(again)) again.ScrollVertical = at; }).CallDeferred();
    }

    /// A key pressed while the Keys page waits for one: Esc cancels, a modifier on its own is ignored, anything else is bound.
    /// Returns true if the key was used. (Also the test driver's way in: rebind:<action>,<chord>.)
    public bool CaptureKey(string chord)
    {
        if (capturing == null) return false;
        string c = Keys.Norm(chord);
        var last = c.Split('+')[^1];
        if (last is "Shift" or "Ctrl" or "Alt" or "Meta" or "None" or "") return true;
        string id = capturing; capturing = null;
        if (last == "Escape") { LastBind = $"{id} cancelled"; keysPage(); return true; }
        var target = Keys.ActionFor(c);
        if (target != null && Keys.Find(target)!.Fixed) { flash(T.keys.taken(Keys.Show(c), Keys.Find(target)!.Label)); LastBind = $"{id} refused {c}"; keysPage(); return true; }
        string? swapped = Keys.Bind(id, c);
        profile.settings.keys = KeysChosen(); persist();
        LastBind = $"{id} = {c}{(swapped != null ? $" (swapped with {swapped}: {string.Join(",", Keys.Of(swapped))})" : "")}";
        if (swapped != null) flash(T.keys.swapped(Keys.Show(c), Keys.Find(swapped)!.Label, Keys.ShowAll(swapped)));
        keysPage();
        return true;
    }
    /// The keys chosen so far, as the profile keeps them (Keys changes the profile's own dictionary in place).
    Dictionary<string, List<string>> KeysChosen() => profile.settings.keys ?? new();
    /// Starts waiting for a key for an action (the test driver presses the row the same way).
    public bool StartCapture(string id) { if (Keys.Find(id) is not { Fixed: false }) return false; capturing = id; keysPage(); return true; }

    public override void _Input(InputEvent e)
    {
        if (capturing == null || !Visible || Screen != "keys") return;
        if (e is not InputEventKey k || !k.Pressed || k.Echo) return;
        if (CaptureKey(Keys.Chord(k))) GetViewport().SetInputAsHandled();
    }
}

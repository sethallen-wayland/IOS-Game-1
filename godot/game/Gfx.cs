// Graphics quality and frame-rate care, for the desktop version: the three levels and what each turns down, the guess at a level
// from the name of the graphics adapter, the diagnostics overlay (F3; F4 copies it), the frame cap, and resting when nothing moves.
using System;
using System.Text;
using Godot;

namespace Meridian.Game;

public enum Quality { Low = 0, Medium = 1, High = 2 }

/// What one level of quality means. The 3D map reads these when it builds and draws.
public sealed class GfxLevel
{
    public Quality Id; public string Name = "";
    /// 0: no shadows. 1: a smaller shadow map over a shorter distance. 2: the full one.
    public int Shadows; public int ShadowSize; public float ShadowReach; public RenderingServer.ShadowQuality ShadowFilter;
    public Viewport.Msaa Msaa;
    /// The 3D picture's share of the window's resolution, and the most pixels it may have (a very sharp screen gets a smaller share).
    public float Scale; public float MaxPixels;
    /// Water, cloth, smoke and cloud shadows move (else they stand still, and a still board costs nothing to show).
    public bool Animated;
    public bool Glow;
    /// See-through water over a drawn sea bed (else one opaque surface).
    public bool ClearWater;
    /// The share of grass tufts, pebbles and reeds that is kept.
    public float SmallProps;
    /// Small props are drawn from this zoom up; below FarZoom the map is in its far form (trees as a few triangles, units as pieces, no shadows).
    public float DetailZoom, FarZoom;
    public bool CloudShadows;
}

public static class Gfx
{
    public static readonly GfxLevel[] Levels =
    {
        new() { Id = Quality.Low, Name = "Low", Shadows = 0, ShadowSize = 1024, ShadowReach = 1.5f, ShadowFilter = RenderingServer.ShadowQuality.Hard, Msaa = Viewport.Msaa.Disabled,
            Scale = 0.67f, MaxPixels = 1.25e6f, Animated = false, Glow = false, ClearWater = false, SmallProps = 0.4f, DetailZoom = 1.0f, FarZoom = 0.72f, CloudShadows = false },
        new() { Id = Quality.Medium, Name = "Medium", Shadows = 1, ShadowSize = 2048, ShadowReach = 1.5f, ShadowFilter = RenderingServer.ShadowQuality.SoftLow, Msaa = Viewport.Msaa.Msaa2X,
            Scale = 0.85f, MaxPixels = 2.4e6f, Animated = true, Glow = false, ClearWater = true, SmallProps = 0.7f, DetailZoom = 0.9f, FarZoom = 0.6f, CloudShadows = false },
        new() { Id = Quality.High, Name = "High", Shadows = 2, ShadowSize = 4096, ShadowReach = 2.1f, ShadowFilter = RenderingServer.ShadowQuality.SoftMedium, Msaa = Viewport.Msaa.Msaa4X,
            Scale = 1f, MaxPixels = 8.3e6f, Animated = true, Glow = true, ClearWater = true, SmallProps = 1f, DetailZoom = 0.8f, FarZoom = 0.52f, CloudShadows = true },
    };
    /// The level in use.
    public static GfxLevel L { get; private set; } = Levels[(int)Quality.High];
    /// Raised when the level changes: the 3D map rebuilds what depends on it.
    public static event Action? Changed;
    /// For tests: a render scale that overrides the level's (0: none).
    public static float ScaleOverride;

    public static void Use(Quality q)
    {
        var next = Levels[Math.Clamp((int)q, 0, 2)];
        if (next == L) return;
        L = next;
        Changed?.Invoke();
    }
    public static Quality? Parse(string? s) => s?.ToLowerInvariant() switch { "low" => Quality.Low, "medium" => Quality.Medium, "high" => Quality.High, _ => null };

    /// The share of the window's resolution the 3D picture gets, for a window of this many pixels.
    public static float ScaleFor(Vector2I pixels)
    {
        if (ScaleOverride > 0) return ScaleOverride;
        float n = Math.Max(1f, (float)pixels.X * pixels.Y);
        return Mathf.Clamp(Math.Min(L.Scale, Mathf.Sqrt(L.MaxPixels / n)), 0.5f, 1f);
    }

    /// A first guess at a level from what the graphics adapter calls itself: drawn in software or very old, Low; a separate
    /// graphics card, High; graphics built into the processor, or anything not recognised, Medium.
    public static Quality Detect(string name, string vendor, RenderingDevice.DeviceType type)
    {
        string n = $"{name} {vendor}".ToLowerInvariant();
        bool has(params string[] any) { foreach (string a in any) if (n.Contains(a)) return true; return false; }
        if (type == RenderingDevice.DeviceType.Cpu || has("llvmpipe", "softpipe", "swiftshader", "lavapipe", "swrast", "software", "microsoft basic", "svga3d", "virgl", "virtualbox", "parallels")) return Quality.Low;
        if (has("gma ", "gm45", "g41", "g33", "ironlake", "sandybridge", "sandy bridge", "ivybridge", "ivy bridge", "haswell", "bay trail", "baytrail", "braswell", "cherrytrail", "atom",
                "hd graphics 2", "hd graphics 3", "hd graphics 4", "hd graphics 5", "mali-4", "mali-t", "adreno (tm) 2", "adreno (tm) 3", "adreno (tm) 4", "adreno (tm) 5", "powervr", "videocore", "v3d")) return Quality.Low;
        if (type == RenderingDevice.DeviceType.DiscreteGpu) return Quality.High;
        if (has("nvidia", "geforce", "rtx", "gtx", "quadro", "radeon rx", "radeon pro", "radeon r9", "firepro", "arc(tm) a", "arc a", "arc(tm) b", "arc b", "apple m")) return Quality.High;
        return Quality.Medium;
    }
}

/// Watches the frame rate, applies the graphics settings to the window, and shows the diagnostics overlay. One per run, under Main.
public partial class Perf : Node
{
    readonly Main main;
    public static Perf? I { get; private set; }

    // frame times of the last few seconds at full rate, in milliseconds (a ring). Frames drawn while resting are left out: they
    // are held to the resting rate, and a readout made of them says what the cap is, not what the machine can do
    const int RING = 720;
    readonly float[] ring = new float[RING]; int ringAt, ringN;
    readonly float[] sorted = new float[RING];
    ulong lastUsec;

    // resting: after a while with no input and nothing moving, frames are only drawn when something changed, and less often
    static ulong activeUsec;
    public bool RestAllowed = true;
    public bool Resting { get; private set; }
    const double REST_AFTER_MS = 2000; const int REST_FPS = 30;
    /// Says that something is happening (input, a camera move, an animation, a computer player thinking): the game runs at full rate.
    public static void Poke() => activeUsec = Time.GetTicksUsec();

    // stepping down, on Auto
    double slowMs; int slowFrames; bool stepped; ulong matchSince; ulong lastMatchId;
    /// For tests: called with the level stepped down to.
    public string? LastStep { get; private set; }

    // the overlay
    CanvasLayer? layer; Label? label; PanelContainer? panel; double nextText;
    string block = "";
    string? driverInfo;
    public string Adapter { get; private set; } = ""; public string Vendor { get; private set; } = ""; public string Api { get; private set; } = "";
    public RenderingDevice.DeviceType AdapterType { get; private set; }
    /// For tests: pretend the adapter has this name.
    public string? AdapterOverride;
    /// For tests: a fixed level whatever the profile says.
    public Quality? Forced;
    Vector2I appliedSize; float appliedScale = -1; Viewport.Msaa appliedMsaa = (Viewport.Msaa)(-1);

    public Perf(Main main) { this.main = main; Name = "Perf"; I = this; ProcessMode = ProcessModeEnum.Always; }
#pragma warning disable CS8618
    public Perf() { }
#pragma warning restore CS8618

    ProfileSettings set => main.Shell.profile.settings;

    public override void _Ready()
    {
        Adapter = AdapterOverride ?? RenderingServer.GetVideoAdapterName(); Vendor = AdapterOverride != null ? "" : RenderingServer.GetVideoAdapterVendor();
        Api = RenderingServer.GetVideoAdapterApiVersion(); AdapterType = AdapterOverride != null ? RenderingDevice.DeviceType.Other : RenderingServer.GetVideoAdapterType();
        Poke();
        ApplyQuality();
        ApplyCap();
        if (set.showFps) ShowOverlay(true);
        GD.Print($"Meridian: graphics {Describe()}; adapter {Adapter} ({Vendor})");
    }

    /// The level the settings ask for: the one chosen, or on Auto the one guessed at the first run (and since stepped down, if it was).
    public Quality Wanted()
    {
        if (Forced is Quality f) return f;
        if (Gfx.Parse(set.gfx) is Quality q) return q;
        if (Gfx.Parse(set.gfxAuto) is Quality a) return a;
        var guess = Gfx.Detect(Adapter, Vendor, AdapterType);
        set.gfxAuto = Gfx.Levels[(int)guess].Name.ToLowerInvariant();
        main.SaveProfile();
        return guess;
    }
    public bool IsAuto => Forced == null && Gfx.Parse(set.gfx) == null;
    public string Describe() => $"{(IsAuto ? "Auto (" + Gfx.L.Name + ")" : Gfx.L.Name)}";

    /// Makes the level the settings ask for the one in use, and sets what belongs to the window: anti-aliasing, the 3D picture's
    /// resolution, the shadow map. (What belongs to the map itself, the 3D map sets when Gfx.Changed says so.)
    public void ApplyQuality()
    {
        Gfx.Use(Wanted());
        var L = Gfx.L;
        try
        {
            RenderingServer.DirectionalShadowAtlasSetSize(L.ShadowSize, true);
            RenderingServer.DirectionalSoftShadowFilterSetQuality(L.ShadowFilter);
        }
        catch (Exception e) { GD.Print($"Meridian: shadow settings not applied ({e.Message})"); }
        appliedSize = Vector2I.Zero;
        ApplyViewport();
    }
    void ApplyViewport()
    {
        var vp = GetViewport(); var win = GetWindow();
        if (vp == null || win == null) return;
        var size = win.Size;
        if (size == appliedSize) return;
        appliedSize = size;
        float scale = Gfx.ScaleFor(size);
        if (Math.Abs(scale - appliedScale) > 0.005f) { appliedScale = scale; vp.Scaling3DMode = Viewport.Scaling3DModeEnum.Bilinear; vp.Scaling3DScale = scale; }
        if (appliedMsaa != Gfx.L.Msaa) { appliedMsaa = Gfx.L.Msaa; vp.Msaa3D = appliedMsaa; }
    }
    /// The frame cap of the settings (0: none), or the resting rate.
    public void ApplyCap()
    {
        int cap = set.fpsCap is 60 or 120 ? set.fpsCap : 0;
        if (Resting) cap = cap == 0 ? REST_FPS : Math.Min(cap, REST_FPS);
        if (Godot.Engine.MaxFps != cap) Godot.Engine.MaxFps = cap;
        if (OS.LowProcessorUsageMode != Resting) OS.LowProcessorUsageMode = Resting;
    }

    public override void _Input(InputEvent e)
    {
        Poke();
        if (e is not InputEventKey k || !k.Pressed || k.Echo) return;
        if (k.Keycode == Key.F3) { Toggle(); GetViewport().SetInputAsHandled(); }
        else if (k.Keycode == Key.F4 && layer is { Visible: true }) { Copy(); GetViewport().SetInputAsHandled(); }
    }
    public void Toggle()
    {
        set.showFps = !(layer?.Visible ?? false);
        ShowOverlay(set.showFps);
        main.SaveProfile();
        if (main.Shell.Visible && main.Shell.Screen == "settings") main.Shell.settings();
    }

    public override void _Process(double delta)
    {
        ulong now = Time.GetTicksUsec();
        float ms = lastUsec == 0 ? 0 : (now - lastUsec) / 1000f;
        lastUsec = now;
        // (the frame that ends a rest is left out too: most of it was spent waiting under the resting cap)
        if (ms > 0 && !Resting) { ring[ringAt] = ms; ringAt = (ringAt + 1) % RING; if (ringN < RING) ringN++; }
        ApplyViewport();

        var match = main.Match;
        bool computing = match != null && (match.Busy || match.Autoplay);
        if (computing) Poke();
        bool rest = RestAllowed && (now - activeUsec) / 1000.0 > REST_AFTER_MS;
        if (rest != Resting) { Resting = rest; ApplyCap(); }

        // on Auto: a frame rate that stays under 30 in a match takes the level down a step, once, and says so
        if (!stepped && ms > 0 && IsAuto && Gfx.L.Id > Quality.Low && match is { Alive: true } && match.Map is Map3D.Map3DView && !Resting && !match.Busy && !match.Autoplay && (AdapterOverride != null || GetWindow().HasFocus()))
        {
            if (match.GetInstanceId() != lastMatchId) { lastMatchId = match.GetInstanceId(); matchSince = now; slowMs = 0; slowFrames = 0; }
            // the first seconds of a match build the ground; a single very long frame is a hitch (a save, a window being moved), not the rate
            if ((now - matchSince) / 1e6 > 4 && ms < 400)
            {
                slowMs += ms; slowFrames++;
                if (slowMs >= 6000)
                {
                    double fps = slowFrames * 1000.0 / slowMs;
                    slowMs = 0; slowFrames = 0;
                    if (fps < 29) StepDown(match, fps);
                }
            }
        }

        if (layer is { Visible: true } && now / 1000.0 >= nextText) { nextText = now / 1000.0 + 500; label!.Text = block = Text(); PlaceOverlay(); }
    }
    void StepDown(MatchScreen match, double fps)
    {
        stepped = true;
        var to = Gfx.Levels[(int)Gfx.L.Id - 1];
        set.gfxAuto = to.Name.ToLowerInvariant();
        main.SaveProfile();
        ApplyQuality();
        LastStep = to.Name;
        GD.Print($"Meridian: {fps:F0} frames a second; graphics quality lowered to {to.Name}");
        match.toast(T.settings.gfxLowered(to.Name));
    }

    // ---------- the overlay ----------
    public bool OverlayShown => layer is { Visible: true };
    public void ShowOverlay(bool on)
    {
        if (on && layer == null)
        {
            layer = new CanvasLayer { Name = "Diagnostics", Layer = 60 };
            label = new Label { Name = "text", MouseFilter = Control.MouseFilterEnum.Ignore };
            label.AddThemeFontOverride("font", Ui.Font(400));
            label.AddThemeFontSizeOverride("font_size", Ui.Px(11.5));
            label.AddThemeColorOverride("font_color", Ui.Ink);
            label.AddThemeConstantOverride("line_spacing", 0);
            var copy = new Button { Name = "copy-diagnostics", Text = T.settings.copy, FocusMode = Control.FocusModeEnum.None, SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin, MouseDefaultCursorShape = Control.CursorShape.PointingHand };
            copy.AddThemeFontSizeOverride("font_size", Ui.Px(11.5));
            copy.AddThemeFontOverride("font", Ui.Font(600));
            copy.AddThemeColorOverride("font_color", Ui.Ink);
            foreach (string st in new[] { "normal", "hover", "pressed", "focus" })
                copy.AddThemeStyleboxOverride(st, Ui.Box(st == "hover" ? Ui.FaceHover : st == "pressed" ? Ui.FaceDown : Ui.Face, Ui.Edge, 6, 1, 8, 2));
            copy.Pressed += Copy;
            var col = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
            col.AddThemeConstantOverride("separation", Ui.Px(4));
            col.AddChild(label); col.AddChild(copy);
            panel = new PanelContainer { Name = "diagnostics", MouseFilter = Control.MouseFilterEnum.Ignore };
            panel.AddThemeStyleboxOverride("panel", Ui.Box(new Color(10 / 255f, 16 / 255f, 17 / 255f, 0.86f), Ui.Edge, 8, 1, 10, 7));
            panel.AddChild(col);
            // the bottom left corner: the top is the match's bar, the bottom right its panel
            layer.AddChild(panel);
            AddChild(layer);
        }
        if (layer == null) return;
        layer.Visible = on;
        if (on) { driverInfo ??= DriverInfo(); nextText = 0; }
    }
    void PlaceOverlay()
    {
        if (panel == null) return;
        var size = panel.GetCombinedMinimumSize(); var view = panel.GetViewportRect().Size;
        var at = new Vector2(Ui.Px(10), Mathf.Round(view.Y - size.Y - Ui.Px(10)));
        if (panel.Size != size) panel.Size = size;
        if (panel.Position != at) panel.Position = at;
    }
    static string DriverInfo()
    {
        try { var d = OS.GetVideoAdapterDriverInfo(); return d.Length >= 2 ? $"{d[0]} {d[1]}" : d.Length == 1 ? d[0] : ""; }
        catch { return ""; }
    }
    /// Puts the overlay's text on the clipboard, to be pasted into a message.
    public void Copy()
    {
        block = Text();
        DisplayServer.ClipboardSet(block);
        if (main.Match is { Alive: true } m) m.toast(T.settings.copied); else if (main.Shell.Visible) main.Shell.flash(T.settings.copied);
    }

    /// Frames a second over the last half second at full rate, on average, and in the slowest hundredth of the last few seconds
    /// at full rate (time spent resting is not counted).
    public (double now, double mean, double low, double ms) Rates()
    {
        if (ringN == 0) return (0, 0, 0, 0);
        double sum = 0, recent = 0; int recentN = 0;
        for (int k = 0; k < ringN; k++) { float v = ring[k]; sorted[k] = v; sum += v; }
        for (int k = 1; k <= ringN && recent < 500; k++) { recent += ring[(ringAt - k + RING) % RING]; recentN++; }
        Array.Sort(sorted, 0, ringN);
        int worst = Math.Max(1, ringN / 100); double lowSum = 0;
        for (int k = 0; k < worst; k++) lowSum += sorted[ringN - 1 - k];
        return (recentN * 1000.0 / Math.Max(0.001, recent), ringN * 1000.0 / Math.Max(0.001, sum), worst * 1000.0 / Math.Max(0.001, lowSum), recent / Math.Max(1, recentN));
    }
    /// What the program holds of the machine's memory. (The engine's own count is only kept in debug builds: an exported game said 0.)
    static long ProgramMemory()
    {
        try { using var p = System.Diagnostics.Process.GetCurrentProcess(); return p.WorkingSet64; }
        catch { return (long)OS.GetStaticMemoryUsage(); }
    }
    readonly StringBuilder sb = new();
    public string Text()
    {
        var (fps, mean, low, ms) = Rates();
        var win = GetWindow(); var size = win.Size; float scale = Gfx.ScaleFor(size);
        var L = Gfx.L;
        sb.Clear();
        sb.Append("Meridian ").Append(ProjectSettings.GetSetting("application/config/version").AsString()).Append(" · Godot ").Append(Godot.Engine.GetVersionInfo()["string"].AsString()).Append('\n');
        sb.Append($"{fps:F0} fps ({ms:F1} ms) · average {mean:F0} · 1% low {low:F0}{(Resting ? $" · resting now at {Godot.Engine.MaxFps} (the rates are from before the rest)" : "")}\n");
        sb.Append($"{RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalDrawCallsInFrame)} draw calls · {RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalPrimitivesInFrame)} triangles · {RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalObjectsInFrame)} objects\n");
        ulong vram = RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.VideoMemUsed);
        sb.Append($"Video memory {(vram > 0 ? $"{vram / 1048576.0:F0} MB" : "not reported")} · program memory {ProgramMemory() / 1048576.0:F0} MB · game code {Performance.GetMonitor(Performance.Monitor.TimeProcess) * 1000:F1} ms a frame\n");
        sb.Append($"Window {size.X}×{size.Y}{(win.Mode is Window.ModeEnum.Fullscreen or Window.ModeEnum.ExclusiveFullscreen ? " full screen" : "")} · 3D at {scale * 100:F0}% ({Mathf.RoundToInt(size.X * scale)}×{Mathf.RoundToInt(size.Y * scale)}) · screen {DisplayServer.ScreenGetSize(win.CurrentScreen).X}×{DisplayServer.ScreenGetSize(win.CurrentScreen).Y} at {(DisplayServer.ScreenGetRefreshRate(win.CurrentScreen) is float hz && hz > 0 ? hz.ToString("F0") : "?")} Hz, scale {DisplayServer.ScreenGetScale(win.CurrentScreen):F2}\n");
        sb.Append($"Quality {Describe()} · shadows {(L.Shadows == 0 ? "off" : L.ShadowSize.ToString())} · MSAA {(L.Msaa == Viewport.Msaa.Disabled ? "off" : L.Msaa == Viewport.Msaa.Msaa2X ? "2×" : "4×")} · {(L.Animated ? "moving" : "still")} water · V-Sync {(DisplayServer.WindowGetVsyncMode() == DisplayServer.VSyncMode.Disabled ? "off" : "on")} · cap {(set.fpsCap is 60 or 120 ? set.fpsCap.ToString() : "off")}\n");
        sb.Append($"{RenderingServer.GetCurrentRenderingMethod()} / {RenderingServer.GetCurrentRenderingDriverName()} · {Api}\n");
        sb.Append($"{Adapter} · {Vendor}{(string.IsNullOrEmpty(driverInfo) ? "" : " · " + driverInfo)}\n");
        sb.Append($"{OS.GetName()} {OS.GetVersion()} · {OS.GetProcessorName()} ({OS.GetProcessorCount()} threads)\n");
        var m = main.Match;
        if (m != null)
        {
            var s = m.State;
            sb.Append($"Map {s.w}×{s.h} ({s.players.Count} realms, {s.units.Count} units, {s.cities.Count} cities), turn {s.turn} · zoom {m.Map.View.cam.zoom:F2} · {(m.Map is Map3D.Map3DView ? "3D" : "2D")} map\n");
            if (m.Map is Map3D.Map3DView m3) sb.Append(m3.Brief).Append('\n');
        }
        else sb.Append($"Page: {main.Shell.Screen}\n");
        sb.Append("F3 hides this · F4 copies it");
        return sb.ToString();
    }
}

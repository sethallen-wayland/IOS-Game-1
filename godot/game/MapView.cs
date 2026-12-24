using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Meridian.Core;
using static Meridian.Core.Engine;

namespace Meridian.Game;

/// The map of a match: draws it (MapRender), and lets the player pan, zoom and pick tiles.
/// Camera maths is a port of src/ui/camera.ts; the world wraps both ways and has no edges.
public partial class MapView : Control, IMapView
{
    /// A click or tap that was not a drag. Coordinates are wrapped into the map.
    public event Action<int, int>? TileClicked;
    /// A right-click: the web version's "quick action" tap.
    public event Action<int, int>? TileQuickClicked;
    /// The pointer moved onto another tile.
    public event Action<int, int>? TileHovered;

    /// Everything the drawing reads. Set selected, moves, unitTargets, cityTargets, pending, spots, worked, lens, building
    /// directly, then call Repaint(). `effects` may be added to at any time (or use AddEffect).
    public View View { get; }
    public State? State { get; private set; }
    public int Player => View.player;
    /// Arrow keys, WASD and +/- move the map. Turn off while a panel that takes keys is open.
    public bool KeyboardEnabled { get; set; } = true;
    public bool Fast { get; set; }
    public Control Node => this;
    public string Stats => $"2D map drawn in {LastDrawMs:F1} ms, {LastDrawVertices} vertices";
    /// Time spent building the last picture, and its size: for tuning.
    public double LastDrawMs, LastFlushMs; public int LastDrawVertices, LastFlushes;

    /// How far past the edges a picture is drawn, so that panning can slide it instead of drawing it again.
    const double PAD = 192;

    readonly Canvas2D canvas = new();
    Node2D layer = null!;
    bool dirty = true;
    double drawnX, drawnY, drawnZoom = -1, drawnPad;
    // pointer state, as in camera.ts
    readonly Dictionary<int, Vector2> touches = new();
    double moved, pinch; bool tapOk, dragging;
    int hoverX = int.MinValue, hoverY = int.MinValue;

    public MapView() : this(null) { }
    public MapView(View? shared)
    {
        View = shared ?? new View();
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        ClipContents = true;
        MouseFilter = MouseFilterEnum.Stop;
        FocusMode = FocusModeEnum.Click;
    }

    public override void _Ready()
    {
        layer = new Node2D { Name = "Picture" };
        AddChild(layer);
        layer.Draw += DrawLayer;
        Resized += () => { Settle(); dirty = true; };
    }

    /// The clock the drawing uses (milliseconds): `Effect.t0` is on this clock.
    public static double Now => Time.GetTicksUsec() / 1000.0;

    // ---------- public API ----------

    /// Shows a match as one player sees it, centred on their capital as the web version does.
    public void SetState(State s, int player)
    {
        State = s; View.player = player;
        View.cam.zoom = Math.Min(1.1, Math.Max(0.6, Size.X / (7.5 * MapRender.TILE)));
        object? first = (object?)s.cities.FirstOrDefault((c) => c.owner == player && c.capital) ?? (object?)s.cities.FirstOrDefault((c) => c.owner == player) ?? s.units.FirstOrDefault((u) => u.owner == player);
        if (first is City fc) CenterOn(fc.x, fc.y); else if (first is Unit fu) CenterOn(fu.x, fu.y);
        Refresh();
    }
    public void Attach(State s, int player) { State = s; View.player = player; Refresh(); }
    public void Strike(int unitId, int toTile) { }
    public void CityStrike(int fromTile, int toTile) { }
    /// What the viewer can see, what is concealed from them, and what their cities are making: shared by both map views.
    public static void Recompute(State s, View v)
    {
        int me = v.player;
        v.vis = visibleTiles(s, me);
        v.hidden = null;
        if (s.players.Any((p) => p.id != me && p.race == "halflings"))
        {
            v.hidden = new byte[s.w * s.h];
            for (int i = 0; i < s.tiles.Count; i++) if (s.tiles[i].city != null && detailHidden(s, me, i)) v.hidden[i] = 1;
        }
        var building = new Dictionary<int, Making>();
        foreach (var c in s.cities) if (c.owner == me) building[c.id] = MakingOf(s, c);
        v.building = building;
    }
    /// Works out again what the player can see (and what their cities are making), then draws. Call after every change to the state.
    public void Refresh()
    {
        var s = State;
        if (s == null) return;
        Recompute(s, View);
        Settle();
        dirty = true;
    }
    /// Draws again without recomputing visibility: after changing highlights, lens or selection on `View`.
    public void Repaint() => dirty = true;
    public void CenterOn(int x, int y)
    {
        var c = MapRender.tileCentre(x, y); View.cam.x = c.x; View.cam.y = c.y;
        Settle();
    }
    /// Sets the zoom (kept within the limits of the web version: never more than one copy of the world on screen).
    public void SetZoom(double zoom) { View.cam.zoom = zoom; Settle(); }
    /// The viewer sees the whole map and every unit.
    public bool Reveal { get => View.reveal; set { View.reveal = value; dirty = true; } }
    /// A number that floats up from a tile and fades (damage, healing).
    public void AddEffect(int tile, string text, string color, double delayMs = 0) => View.effects.Add(new Effect { i = tile, text = text, color = color, t0 = Now + delayMs });

    /// The world point under a point of this control.
    public Vector2 ToWorld(Vector2 at)
    {
        var cam = View.cam;
        return new Vector2((float)(cam.x + (at.X - Size.X / 2) / cam.zoom), (float)(cam.y + (at.Y - Size.Y / 2) / cam.zoom / MapRender.TILT));
    }
    /// The tile under a point of this control, wrapped into the map.
    public (int x, int y) TileAt(Vector2 at)
    {
        var w = ToWorld(at);
        var (tx, ty) = MapRender.tileAtPixel(w.X, w.Y);
        return State == null ? (tx, ty) : (wrapX(State, tx), wrapY(State, ty));
    }
    /// Where the middle of a tile is in this control (the copy of it nearest the middle of the view).
    public Vector2 TileToScreen(int x, int y)
    {
        var cam = View.cam;
        var c = MapRender.tileCentre(x, y);
        double wx = c.x - cam.x, wy = c.y - cam.y;
        if (State != null) { wx = Nearest(wx, State.w * MapRender.TILE); wy = Nearest(wy, State.h * MapRender.ROW); }
        return new Vector2((float)(Size.X / 2 + wx * cam.zoom), (float)(Size.Y / 2 + wy * cam.zoom * MapRender.TILT));
    }
    public Vector2 TilePoint(int x, int y, int corner, double f)
    {
        var at = TileToScreen(x, y); double z = View.cam.zoom;
        if (corner >= 0) at += new Vector2((float)(MapRender.HEX[corner][0] * f * z), (float)(MapRender.HEX[corner][1] * f * z * MapRender.TILT));
        return at;
    }

    // ---------- camera (camera.ts) ----------

    /// Keeps the zoom close enough that the screen never shows more than one copy of the wrapping world.
    public static void fitZoom(Camera cam, double vw, double vh, int w, int h)
    {
        double least = Math.Max(0.3, Math.Max(vw / (w * MapRender.TILE), vh / (h * MapRender.ROW * MapRender.TILT)));
        cam.zoom = Math.Min(Math.Max(1.8, least), Math.Max(least, cam.zoom));
    }
    void Settle()
    {
        var s = State; var cam = View.cam;
        if (s == null) return;
        fitZoom(cam, Size.X, Size.Y, s.w, s.h);
        double W = s.w * MapRender.TILE, H = s.h * MapRender.ROW;
        cam.x = ((cam.x % W) + W) % W;
        cam.y = ((cam.y % H) + H) % H;
    }
    static double Nearest(double d, double size) { d = ((d % size) + size) % size; return d > size / 2 ? d - size : d; }
    void Pan(double dx, double dy)
    {
        View.cam.x -= dx / View.cam.zoom; View.cam.y -= dy / View.cam.zoom / MapRender.TILT;
        Settle();
    }
    /// Zooms keeping the world point under `at` where it is.
    void ZoomAt(double factor, Vector2 at)
    {
        var before = ToWorld(at);
        View.cam.zoom *= factor;
        Settle();
        var after = ToWorld(at);
        View.cam.x += before.X - after.X; View.cam.y += before.Y - after.Y;
        Settle();
    }

    // ---------- input ----------

    public override void _GuiInput(InputEvent e)
    {
        if (State == null) return;
        switch (e)
        {
            case InputEventMouseButton mb:
                if (mb.ButtonIndex == MouseButton.Left)
                {
                    if (mb.Pressed) { dragging = true; moved = 0; tapOk = touches.Count <= 1; }
                    else
                    {
                        if (dragging && tapOk && moved <= 10 && touches.Count <= 1) { var (x, y) = TileAt(mb.Position); TileClicked?.Invoke(x, y); }
                        dragging = false;
                    }
                    AcceptEvent();
                }
                else if (mb.ButtonIndex == MouseButton.Right && mb.Pressed) { var (x, y) = TileAt(mb.Position); TileQuickClicked?.Invoke(x, y); AcceptEvent(); }
                else if (mb.Pressed && (mb.ButtonIndex == MouseButton.WheelUp || mb.ButtonIndex == MouseButton.WheelDown))
                {
                    ZoomAt(mb.ButtonIndex == MouseButton.WheelUp ? 1.1 : 0.9, mb.Position);
                    AcceptEvent();
                }
                break;
            case InputEventMouseMotion mm:
                if (dragging && (mm.ButtonMask & MouseButtonMask.Left) != 0)
                {
                    if (touches.Count < 2)
                    {
                        moved += Math.Abs(mm.Relative.X) + Math.Abs(mm.Relative.Y);
                        if (moved > 10) Pan(mm.Relative.X, mm.Relative.Y);
                    }
                }
                else
                {
                    dragging = false;
                    Hover(mm.Position);
                }
                break;
            case InputEventScreenTouch st:
                if (st.Pressed)
                {
                    touches[st.Index] = st.Position;
                    if (touches.Count >= 2) { tapOk = false; pinch = Spread(); }
                }
                else
                {
                    touches.Remove(st.Index);
                    if (touches.Count < 2) pinch = 0;
                }
                break;
            case InputEventScreenDrag sd:
                if (!touches.ContainsKey(sd.Index)) break;
                if (touches.Count == 2)
                {
                    var was = Middle();
                    touches[sd.Index] = sd.Position;
                    double d = Spread(); var mid = Middle();
                    if (pinch > 0 && d > 0) ZoomAt(d / pinch, mid);
                    Pan(mid.X - was.X, mid.Y - was.Y);
                    pinch = d;
                }
                else touches[sd.Index] = sd.Position;
                break;
            case InputEventMagnifyGesture mg:
                ZoomAt(mg.Factor, mg.Position); AcceptEvent();
                break;
            case InputEventPanGesture pg:
                Pan(-pg.Delta.X * 12, -pg.Delta.Y * 12); AcceptEvent();
                break;
        }
    }
    double Spread() { var p = touches.Values.Take(2).ToArray(); return p.Length < 2 ? 0 : p[0].DistanceTo(p[1]); }
    Vector2 Middle() { var p = touches.Values.Take(2).ToArray(); return p.Length < 2 ? (p.Length == 1 ? p[0] : Size / 2) : (p[0] + p[1]) / 2; }
    void Hover(Vector2 at)
    {
        var (x, y) = TileAt(at);
        if (x == hoverX && y == hoverY) return;
        hoverX = x; hoverY = y;
        TileHovered?.Invoke(x, y);
    }
    bool KeysFree()
    {
        if (!KeyboardEnabled || State == null || !IsVisibleInTree()) return false;
        var focus = GetViewport()?.GuiGetFocusOwner();
        return focus is not (LineEdit or TextEdit);
    }
    public override void _UnhandledKeyInput(InputEvent e)
    {
        if (e is not InputEventKey k || !k.Pressed || !KeysFree() || k.CtrlPressed || k.MetaPressed || k.AltPressed) return;
        bool plus = k.Keycode == Key.Plus || k.Keycode == Key.Equal || k.Keycode == Key.KpAdd || k.Unicode == '+' || k.Unicode == '=';
        bool minus = k.Keycode == Key.Minus || k.Keycode == Key.KpSubtract || k.Unicode == '-' || k.Unicode == '_';
        if (!plus && !minus) return;
        var at = GetLocalMousePosition();
        if (!new Rect2(Vector2.Zero, Size).HasPoint(at)) at = Size / 2;
        ZoomAt(plus ? 1.1 : 0.9, at);
        GetViewport().SetInputAsHandled();
    }

    // ---------- drawing ----------

    double drawnAt;
    public override void _Process(double delta)
    {
        var s = State;
        if (s == null || !IsVisibleInTree()) return;
        if (Input.IsAnythingPressed() && KeysFree())
        {
            double kx = (Held(Key.Right, Key.D) ? 1 : 0) - (Held(Key.Left, Key.A) ? 1 : 0), ky = (Held(Key.Down, Key.S) ? 1 : 0) - (Held(Key.Up, Key.W) ? 1 : 0);
            if (kx != 0 || ky != 0) Pan(-kx * 900 * delta, -ky * 900 * delta);
        }
        double now = Now;
        var fx = View.effects;
        for (int i = fx.Count - 1; i >= 0; i--) if (now - fx[i].t0 > 900) { fx.RemoveAt(i); dirty = true; }
        bool moving = fx.Count > 0 || View.unitTargets.Count > 0 || View.cityTargets.Count > 0;
        var cam = View.cam;
        if (!dirty && !moving && drawnZoom == cam.zoom)
        {
            // only the camera moved: slide the picture while it still covers the view
            double dx = Nearest(cam.x - drawnX, s.w * MapRender.TILE) * cam.zoom, dy = Nearest(cam.y - drawnY, s.h * MapRender.ROW) * cam.zoom * MapRender.TILT;
            if (Math.Abs(dx) <= drawnPad - 1 && Math.Abs(dy) <= drawnPad - 1)
            {
                var at = new Vector2(-(float)Math.Round(dx), -(float)Math.Round(dy));
                if (layer.Position != at) { layer.Position = at; Perf.Poke(); }
                return;
            }
        }
        bool camSame = drawnZoom == cam.zoom && drawnX == cam.x && drawnY == cam.y;
        // only the red rings of what can be attacked beat: thirty pictures a second is enough for that (each is the whole map drawn again)
        if (!dirty && fx.Count == 0 && camSame && now - drawnAt < 33) return;
        if (dirty || fx.Count > 0 || !camSame) Perf.Poke();
        drawnAt = now;
        dirty = false;
        View.width = Size.X; View.height = Size.Y; View.now = now;
        View.pad = moving ? 0 : PAD;
        drawnX = cam.x; drawnY = cam.y; drawnZoom = cam.zoom; drawnPad = View.pad;
        layer.Position = Vector2.Zero;
        layer.QueueRedraw();
    }
    static bool Held(Key a, Key b) => Input.IsPhysicalKeyPressed(a) || Input.IsPhysicalKeyPressed(b);

    void DrawLayer()
    {
        var s = State;
        if (s == null || View.vis.Length != s.w * s.h) return;
        ulong t0 = Time.GetTicksUsec();
        canvas.Begin(layer, MapRender.PixelRatio(layer));
        MapRender.draw(canvas, s, View);
        canvas.End();
        LastDrawMs = (Time.GetTicksUsec() - t0) / 1000.0; LastDrawVertices = canvas.vertexCount; LastFlushMs = canvas.flushUsec / 1000.0; LastFlushes = canvas.flushCount;
    }

    /// What a city is making, for the line under its name (match.ts `making`).
    public static Making MakingOf(State s, City c)
    {
        // a blighted city says so first, with the turns it has left
        string blight = (c.blightedUntil ?? -1) >= s.turn ? T.match.blighted(c.blightedUntil!.Value - s.turn + 1) + " · " : "";
        var item = c.queue.Count > 0 ? c.queue[0] : null;
        var y = cityYields(s, c);
        // out of housing with food to spare: the plate wears a small house, so the stall is seen without opening the city
        bool noRoom = c.size >= housing(s, c).total && y.total.Get("food", 0) - 2 * c.size > 0 && !besieged(s, c);
        if (item == null) return new Making { text = blight + T.match.makingIdle, idle = true, noRoom = noRoom, fate = c.fateFor == c.owner };
        string name = itemName(s, c, item);
        int? turns = !string.IsNullOrEmpty(waitBlock(s, c, item)) ? null
            : (int)Math.Max(1, Math.Ceiling((itemCost(s, c, item) - c.progress.Get(itemKey(item), 0)) / Math.Max(1, besieged(s, c) ? Math.Floor(y.total.Get("production", 0) / 2) : y.total.Get("production", 0))));
        return new Making { text = blight + T.match.making(name, turns), idle = false, noRoom = noRoom, fate = c.fateFor == c.owner };
    }
}

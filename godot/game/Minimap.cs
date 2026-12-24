// The minimap (ui-map): the whole world in the bottom-left corner, as the person's realm knows it: explored land in the mood's
// terrain tones, realms' lands in their colours (or the yields, or the context lens's tint, as the map shows), city dots, map pins,
// and a frame where the camera looks. Click or drag on it to look there; the tab on its top folds it away.
// The ground is a texture made again only when the match or the lens changes (not every frame); the frame, dots and pins are drawn
// over it, and drawn again only when the camera moves.
using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Meridian.Core;
using static Meridian.Core.Engine;

namespace Meridian.Game;

/// The picture of the minimap, and what a click on it does.
public partial class MinimapView : Control
{
    /// Pixels a tile takes in the texture (odd rows sit half a tile to the right, as on the map).
    public const int TW = 6, TH = 5;
    readonly MatchScreen screen;
    State s => screen.State;
    IMapView map => screen.Map;
    ImageTexture? tex; byte[] buf = Array.Empty<byte>(); int iw, ih;
    /// The ground must be made again (the match or the lens changed); at most every 150 ms.
    public bool Dirty = true;
    double builtAt;
    Vector2[] frame = Array.Empty<Vector2>();
    double camX = double.NaN, camY, camZ; int frameAge;
    /// The tile drawn at the top-left corner: the world wraps both ways, so the picture is turned to keep the person's capital
    /// (or first unit) in its middle. `oy` is even, so the rows keep their offset.
    int ox, oy;
    /// How many times the ground texture was made: for tests (it must not be every frame).
    public int Builds { get; private set; }
    /// The tiles under the corners of the map, as last worked out: for tests.
    public string FrameTiles { get; private set; } = "";

    public MinimapView(MatchScreen screen)
    {
        this.screen = screen;
        Name = "minimap-view";
        MouseFilter = MouseFilterEnum.Stop;
        ClipContents = true;
        TooltipText = T.mapx.minimap;
        MouseDefaultCursorShape = CursorShape.PointingHand;
    }
#pragma warning disable CS8618
    public MinimapView() { screen = null!; }
#pragma warning restore CS8618

    /// The size the picture takes at a width, keeping the world's shape.
    public Vector2 SizeFor(float width) => new(width, width * (s.h * TH) / (float)(s.w * TW + TW / 2));

    public override void _Process(double delta)
    {
        if (screen == null || !IsVisibleInTree()) return;
        double now = MapView.Now;
        if (Dirty && now - builtAt > 150) { Build(); builtAt = now; Dirty = false; QueueRedraw(); }
        var c = map.View.cam;
        if (c.x != camX || c.y != camY || c.zoom != camZ || ++frameAge > 30) { camX = c.x; camY = c.y; camZ = c.zoom; frameAge = 0; Frame(); QueueRedraw(); }
    }

    static void Put(byte[] b, int at, Color c) { b[at] = (byte)(Mathf.Clamp(c.R, 0, 1) * 255); b[at + 1] = (byte)(Mathf.Clamp(c.G, 0, 1) * 255); b[at + 2] = (byte)(Mathf.Clamp(c.B, 0, 1) * 255); b[at + 3] = 255; }

    Color Ground(Tile t)
    {
        var m = Mood.Cur;
        Color c = t.terrain switch
        {
            "grassland" => t.hills ? m.Hill : m.Grass, "plains" => t.hills ? m.HillPlains : m.Plains, "desert" => t.hills ? m.HillDesert : m.Desert,
            "tundra" => t.hills ? m.HillTundra : m.Tundra, "mountain" => m.Rock, "glacier" or "packice" or "snow" => m.Snow,
            "coast" => new Color(m.WaterShallow, 1).Lerp(m.SeaBed, 0.3f), "ocean" => new Color(m.WaterDeep, 1).Darkened(0.25f), _ => m.Plains,
        };
        if (t.feature is "forest") c = c.Lerp(m.Forest, 0.6f).Darkened(0.12f);
        else if (t.feature is "jungle") c = c.Lerp(m.Forest, 0.7f).Darkened(0.25f);
        else if (t.feature is "marsh") c = c.Lerp(m.Marsh, 0.6f);
        else if (t.feature is "ashfield") c = c.Lerp(new Color(0.36f, 0.33f, 0.32f), 0.7f);
        return c;
    }

    /// Makes the ground texture again from the match.
    void Build()
    {
        Builds++;
        int w = s.w, h = s.h;
        iw = w * TW + TW / 2; ih = h * TH;
        if (buf.Length != iw * ih * 4) buf = new byte[iw * ih * 4];
        var v = map.View; int me = map.Player;
        var explored = s.players[me].explored;
        bool reveal = map.Reveal;
        var fog = new Color(0.05f, 0.07f, 0.08f);
        var home = (object?)s.cities.FirstOrDefault((c) => c.owner == me && c.capital) ?? s.units.FirstOrDefault((u) => u.owner == me);
        var (hx, hy) = home is City hc ? (hc.x, hc.y) : home is Unit hu ? (hu.x, hu.y) : (w / 2, h / 2);
        ox = hx - w / 2; oy = (hy - h / 2) & ~1;
        // fog everywhere first (the gaps at the ends of the rows too)
        for (int k = 0; k < iw * ih; k++) Put(buf, k * 4, fog);
        var ownerOf = new int?[w * h];
        for (int i = 0; i < w * h; i++) ownerOf[i] = v.hidden != null && v.hidden[i] != 0 ? null : tileOwner(s, s.tiles[i]);
        var tintC = new Dictionary<string, Color>();
        for (int i = 0; i < w * h; i++)
        {
            if (!reveal && (i >= explored.Count || explored[i] == 0)) continue;
            var t = s.tiles[i];
            Color c = Ground(t);
            if (v.lens.yields && !isWater(t))
            {
                var y = tileYieldAt(s, me, i);
                double f = y.Get("food", 0), p = y.Get("production", 0), g = y.Get("gold", 0);
                Color yc = f >= p && f >= g ? new Color(0.45f, 0.78f, 0.3f) : p >= g ? new Color(0.85f, 0.5f, 0.2f) : new Color(0.95f, 0.8f, 0.25f);
                c = c.Lerp(yc, (float)Math.Min(0.75, 0.18 * (f + p + g)));
            }
            int? o = ownerOf[i];
            if (v.lens.borders && o != null)
            {
                var race = o.Value == NEUTRAL ? null : RACES[s.players[o.Value].race];
                var oc = Ui.C(Palette.Seat(s, o.Value));
                bool edge = neighbors(s, i).Any((n) => ownerOf[n] != o);
                c = c.Lerp(oc, edge ? 0.85f : 0.4f);
            }
            if (v.tint != null && v.tint.TryGetValue(i, out var css))
            {
                if (!tintC.TryGetValue(css, out var tc)) tintC[css] = tc = Canvas2D.ParseColor(css);
                c = c.Lerp(new Color(tc, 1), Math.Min(0.9f, tc.A * 1.5f));
            }
            // land out of sight is a little darker
            if (!reveal && v.vis.Length == w * h && v.vis[i] == 0) c = c.Darkened(0.22f);
            int gx = wrapX(s, i % w - ox), gy = wrapY(s, i / w - oy);
            int x0 = gx * TW + ((gy & 1) != 0 ? TW / 2 : 0), y0 = gy * TH;
            for (int yy = 0; yy < TH; yy++) for (int xx = 0; xx < TW; xx++) Put(buf, ((y0 + yy) * iw + x0 + xx) * 4, c);
        }
        var img = Image.CreateFromData(iw, ih, false, Image.Format.Rgba8, buf);
        if (tex == null || tex.GetWidth() != iw || tex.GetHeight() != ih) tex = ImageTexture.CreateFromImage(img); else tex.Update(img);
    }

    float Scale => iw > 0 ? Size.X / iw : 1;
    /// The middle of a tile in the texture; `wrap` puts it on the picture's own copy of the world (else it is left unwrapped, for the frame).
    Vector2 TilePx(double x, double y, bool wrap = true)
    {
        double gx = x - ox, gy = y - oy;
        if (wrap) { gx = ((gx % s.w) + s.w) % s.w; gy = ((gy % s.h) + s.h) % s.h; }
        return new((float)((gx + ((((int)Math.Floor(gy)) & 1) != 0 ? 0.5 : 0) + 0.5) * TW), (float)((gy + 0.5) * TH));
    }

    /// Where the camera looks, as a frame of four points in the texture (from the tiles under the corners of the map).
    void Frame()
    {
        var size = map.Node.Size;
        if (size.X < 1 || s == null) { frame = Array.Empty<Vector2>(); return; }
        var pts = new[] { new Vector2(0.02f, 0.1f), new Vector2(0.98f, 0.1f), new Vector2(0.98f, 0.98f), new Vector2(0.02f, 0.98f) };
        var tiles = pts.Select((f) => map.TileAt(f * size)).ToArray();
        FrameTiles = string.Join(" ", tiles.Select((q) => $"{q.x},{q.y}"));
        // unwrap around the first corner, so the frame does not stretch across the seams
        var (ax, ay) = tiles[0];
        // the first corner on the picture's own copy of the world
        ax = ox + wrapX(s, ax - ox); ay = oy + wrapY(s, ay - oy);
        frame = tiles.Select((q) =>
        {
            int dx = delta(s.w, ax, q.x), dy = delta(s.h, ay, q.y);
            return TilePx(ax + dx, ay + dy, false);
        }).ToArray();
    }

    public override void _Draw()
    {
        if (tex == null || screen == null) return;
        float k = Scale;
        DrawTextureRect(tex, new Rect2(Vector2.Zero, new Vector2(iw * k, ih * k)), false);
        var v = map.View; int me = map.Player;
        var explored = s.players[me].explored;
        // cities: a dot in the colour of their realm
        foreach (var c in s.cities)
        {
            int i = idx(s, c.x, c.y);
            if (!map.Reveal && (i >= explored.Count || explored[i] == 0)) continue;
            if (v.hidden != null && v.hidden[i] != 0 && c.owner != me) continue;
            var race = c.owner == NEUTRAL ? null : RACES[s.players[c.owner].race];
            var p = TilePx(c.x, c.y) * k;
            float r = Math.Max(2.5f, TW * k * (c.capital ? 0.75f : 0.6f));
            DrawCircle(p, r + 1.2f, new Color(0.04f, 0.05f, 0.06f));
            DrawCircle(p, r, c.dark ? new Color(0.35f, 0.15f, 0.45f) : Ui.C(Palette.Seat(s, c.owner)));
            if (c.owner == me) DrawArc(p, r + 2.2f, 0, Mathf.Tau, 16, Ui.Lit, 1.2f);
        }
        // pins
        if (v.pins != null)
            foreach (var pin in v.pins)
            {
                var p = TilePx(pin.x, pin.y) * k;
                DrawColoredPolygon(new[] { p + new Vector2(0, 1), p + new Vector2(-4, -6), p + new Vector2(4, -6) }, new Color(0.05f, 0.05f, 0.05f));
                DrawCircle(p + new Vector2(0, -7), 3.8f, new Color(0.05f, 0.05f, 0.05f));
                DrawCircle(p + new Vector2(0, -7), 2.8f, Ui.Lit);
            }
        // where the camera looks, on every copy of the world that shows
        if (frame.Length == 4)
        {
            float W = iw * k, H = ih * k;
            var ring = frame.Select((q) => q * k).Append(frame[0] * k).ToArray();
            for (int oy = -1; oy <= 1; oy++) for (int ox = -1; ox <= 1; ox++)
            {
                var off = new Vector2(ox * W, oy * H);
                var pts = ring.Select((q) => q + off).ToArray();
                DrawPolyline(pts, new Color(0, 0, 0, 0.6f), 3.2f, true);
                DrawPolyline(pts, new Color(1, 0.97f, 0.88f, 0.95f), 1.5f, true);
            }
        }
    }

    /// The tile under a point of the picture.
    public (int x, int y) TileAtPoint(Vector2 at)
    {
        float k = Scale;
        double px = at.X / k, py = at.Y / k;
        int gy = (int)Math.Floor(py / TH);
        int gx = (int)Math.Floor((px - ((gy & 1) != 0 ? TW / 2.0 : 0)) / TW);
        int i = idx(s, gx + ox, gy + oy);
        return (i % s.w, i / s.w);
    }
    /// Looks at the tile under a point of the picture (a click, or each step of a drag).
    public void JumpTo(Vector2 at)
    {
        var (x, y) = TileAtPoint(at);
        map.CenterOn(x, y);
        Frame(); QueueRedraw();
    }

    public override void _GuiInput(InputEvent e)
    {
        if (screen == null) return;
        if (e is InputEventMouseButton mb && mb.ButtonIndex == MouseButton.Left && mb.Pressed) { JumpTo(mb.Position); AcceptEvent(); }
        else if (e is InputEventMouseMotion mm && (mm.ButtonMask & MouseButtonMask.Left) != 0) { JumpTo(mm.Position); AcceptEvent(); }
    }
}

public partial class MatchScreen
{
    PanelContainer minimapBox = null!; MinimapView minimap = null!; IconButton minimapToggle = null!;
    bool minimapFolded;
    /// True once the person has folded or opened the minimap themselves: from then on it stays as they left it.
    bool minimapTouched;
    /// Below this share of the world explored, the minimap starts folded: at the start it is a large dark box with one dot in it.
    const double MINIMAP_OPENS_AT = 0.05;
    public MinimapView Minimap => minimap;
    public bool MinimapFolded => minimapFolded;

    /// Builds the map extras of ui-map: the minimap, the pins panel and the hover card (from _Ready, under the panels' shade).
    void BuildMapExtras() { BuildMinimap(); BuildPinsPanel(); BuildHoverCard(); }
    /// The map extras' share of refresh(): the lens's tiles, the pins, and the minimap marked to be made again.
    void MapExtrasRefresh() { UpdateLensTint(); Map.View.pins = Pins; MinimapDirty(); AutoFoldMinimap(); }

    void BuildMinimap()
    {
        minimapBox = new PanelContainer { Name = "minimap" };
        minimapBox.AddThemeStyleboxOverride("panel", Ui.Grim ? Ui.Frame("panel", new Color(Ui.PanelBg, 0.96f), Ui.Trim, 10, 1, 5, 5, 8) : Shadowed(Ui.Box(new Color(Ui.PanelBg, 0.94f), Ui.Trim, 10, 1, 5, 5), 8));
        minimap = new MinimapView(this);
        minimapToggle = Ui.Icon("down", "minimap-toggle", T.mapx.minimapHide, () => { minimapTouched = true; FoldMinimap(!minimapFolded); }, null, "mini", "bare");
        var head = Ui.Row(4, new IconView("compass", 13, Ui.Ink2, true), Ui.Text(T.mapx.minimapTitle, 11, Ui.Ink2, 600, false, false), Ui.Spacer(), minimapToggle);
        minimapBox.AddChild(Ui.Col(3, head, minimap));
        AddChild(minimapBox);
    }
    void FoldMinimap(bool fold, bool quiet = false)
    {
        minimapFolded = fold;
        minimap.Visible = !fold;
        minimapToggle.Set(fold ? "up" : "down", null, "bare");
        minimapToggle.TooltipText = fold ? T.mapx.minimapShow : T.mapx.minimapHide;
        minimapBox.Size = Vector2.Zero;
        if (!fold) minimap.Dirty = true;
        if (!quiet) Sfx.tap();
    }
    /// Until the person touches it, the minimap stays folded while little of the world is explored, and opens by itself after.
    void AutoFoldMinimap()
    {
        if (minimap == null || minimapTouched) return;
        var seen = s.players[ME].explored;
        int n = 0; foreach (var v in seen) if (v != 0) n++;
        bool fold = n < seen.Count * MINIMAP_OPENS_AT;
        if (fold != minimapFolded) FoldMinimap(fold, true);
    }
    void MinimapDirty() { if (minimap != null) minimap.Dirty = true; }
    /// Puts the minimap (and the pins panel above it) in the bottom-left corner, clear of the panel at the bottom right.
    void PlaceMinimap()
    {
        if (minimapBox == null) return;
        float W = Size.X, H = Size.Y, m = Ui.Px(12);
        // as wide as leaves room for the bottom-right panel, at most 260 units
        float room = bottom.Position.X - 2 * m;
        float mw = Math.Clamp(Math.Min(Ui.Px(260), room), Ui.Px(120), Ui.Px(260));
        if (!minimapFolded) minimap.CustomMinimumSize = minimap.SizeFor(mw);
        minimapBox.Size = Vector2.Zero;
        var ms = minimapBox.GetCombinedMinimumSize();
        minimapBox.Size = ms; minimapBox.Position = new Vector2(m, H - ms.Y - m);
        if (pinsPanel != null && pinsPanel.Visible)
        {
            pinsPanel.Size = Vector2.Zero;
            var ps = pinsPanel.GetCombinedMinimumSize();
            pinsPanel.Size = ps; pinsPanel.Position = new Vector2(m, minimapBox.Position.Y - ps.Y - Ui.Px(8));
        }
    }
}

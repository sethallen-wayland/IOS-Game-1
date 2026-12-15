using System;
using Godot;
using Meridian.Core;

namespace Meridian.Game;

/// The map of a match as the match screen uses it. Two views implement it: the 2D map (MapView) and the 3D map (Map3D.Map3DView).
/// Both read the same `View` (camera, highlights, lens, floating numbers), so one can take over from the other mid-match.
public interface IMapView
{
    /// A click or tap that was not a drag. Coordinates are wrapped into the map.
    event Action<int, int>? TileClicked;
    /// A right-click: act at once, without the preview.
    event Action<int, int>? TileQuickClicked;
    /// The pointer moved onto another tile.
    event Action<int, int>? TileHovered;

    /// Everything the drawing reads. Set selected, moves, unitTargets, cityTargets, pending, spots, worked, lens directly, then call Repaint().
    View View { get; }
    State? State { get; }
    int Player { get; }
    /// Arrow keys, WASD and +/- move the map. Turn off while a panel that takes keys is open.
    bool KeyboardEnabled { get; set; }
    /// The viewer sees the whole map and every unit.
    bool Reveal { get; set; }
    /// No animations: things jump to where they are (the host's "fast" setting, unattended runs).
    bool Fast { get; set; }

    /// Shows a match as one player sees it, centred on their capital.
    void SetState(State s, int player);
    /// Shows a match without moving the camera (taking over from the other view).
    void Attach(State s, int player);
    /// Works out again what the player can see, then draws. Call after every change to the state.
    void Refresh();
    /// Draws again without recomputing visibility: after changing highlights, lens or selection on `View`.
    void Repaint();
    void CenterOn(int x, int y);
    void SetZoom(double zoom);
    /// A number that floats up from a tile and fades (damage, healing).
    void AddEffect(int tile, string text, string color, double delayMs = 0);
    /// A unit strikes at a tile (shown before the state's change is refreshed): the 3D map makes it lunge.
    void Strike(int unitId, int toTile);
    /// A city fires on the unit on a tile: the 3D map throws a stone from its walls.
    void CityStrike(int fromTile, int toTile);

    /// The tile under a point of the control, wrapped into the map.
    (int x, int y) TileAt(Vector2 at);
    /// Where the middle of a tile is in the control (the copy of it nearest the middle of the view).
    Vector2 TileToScreen(int x, int y);
    /// A point of a tile in the control: its middle (corner &lt; 0), or the fraction f of the way to a corner (N, NE, SE, S, SW, NW).
    Vector2 TilePoint(int x, int y, int corner, double f);

    /// The control that shows the map.
    Control Node { get; }
    /// A line about the last picture drawn, for tuning (time, vertices, draw calls).
    string Stats { get; }
}

// Stand-ins for settings that other parts of the interface read (the tile hover card, the lenses that follow the selected unit).
// The settings page (Access.cs) writes them; the features themselves are built elsewhere and read these values.
namespace Meridian.Game;

/// The tile hover card: how long the pointer rests on a tile before the card shows, in milliseconds.
public static class HoverCard { public static int DelayMs = 400; }

/// The map's lenses: whether the lens switches by itself to suit the selected unit.
public static class Lenses { public static bool Auto = true; }

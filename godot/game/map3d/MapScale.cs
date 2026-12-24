// How big things stand on the map relative to each other: cities grow with their size and capitals stand out, siege engines
// stay below a keep, and soldiers keep their oversized, readable figures.
namespace Meridian.Game.Map3D;

public static class MapScale
{
    /// The new sizes (off: the sizes as they were, for comparing pictures with --sizes=old).
    public static bool On = true;
    /// The whole city model, across and up, by tier (hamlet, town, city, great city).
    static readonly float[] cityAcross = { 0.95f, 1.0f, 1.03f, 1.06f }, cityUp = { 0.92f, 1.0f, 1.08f, 1.16f };
    public static Godot.Vector3 City(int tier, bool capital)
    {
        if (!On) return new Godot.Vector3(1.28f, 1.55f, 1.28f);
        float a = cityAcross[tier], u = cityUp[tier] * (capital ? 1.05f : 1);
        return new Godot.Vector3(1.28f * a, 1.55f * u, 1.28f * a);
    }
    /// The keep in a city's centre: a capital's stands much bigger, so the seat of a realm reads at a glance.
    public static float Keep(int tier, bool capital) => !On ? 1 : (capital ? 1.2f : 1) * (1 + 0.03f * tier);
    /// The trees: a little lower, so a forest no longer buries the units and small towns in it.
    public static float Prop(Prop kind) => On && kind is Map3D.Prop.Conifer or Map3D.Prop.ConiferSnow or Map3D.Prop.Broadleaf or Map3D.Prop.DeadTree or Map3D.Prop.JungleTree or Map3D.Prop.Pine or Map3D.Prop.Birch or Map3D.Prop.Snag ? 0.85f : 1;
    /// A unit's figure: siege engines a fifth smaller, so a trebuchet or tower no longer rivals a keep.
    public static float Unit(string cls) => On && cls == "siege" ? 0.8f : 1;
}

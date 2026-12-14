// The look of the world: one `Mood` holds every colour, light and shape choice the 3D map (and, lightly, the interface) is made from.
// The map's code reads the mood in use (`Mood.Cur`) and never a colour of its own; choosing another mood (`Mood.Use`) throws away
// whatever was built from the old one and says so (`Mood.Changed`), and the map builds itself again.
//
// Two kinds of colour live here. The named ones (grass, stone, water ...) are meant exactly as written. Everything else on the map
// (the hundreds of small colours of props, buildings and figures) is passed through the mood's general treatment (`Grade`): less or
// more colour, a tint, a pull toward one tone. `Raw` undoes that treatment in advance, so a named colour comes out as written.
using System;
using System.Collections.Generic;
using Godot;

namespace Meridian.Game;

public sealed class Mood
{
    public string Id = "bright", Name = "Bright";
    static Color H(string h) => new Color(h);

    // ---------- the ground, per terrain ----------
    public Color Grass = H("#8cc25a"), Plains = H("#a9b55b"), Desert = H("#dcc084"), Tundra = H("#a6b7c1"), Forest = H("#6aa84a"), Marsh = H("#6f9a62"), Mountain = H("#8e9a80");
    public Color Hill = H("#9aba58"), HillPlains = H("#a8b355"), HillDesert = H("#d6b874"), HillTundra = H("#b9c6cc");
    /// The earth shown where the ground steps down, the shore and the bed of shallow water, the bed of the deep.
    public Color Soil = H("#8a6744"), SoilDeep = H("#6b4d33"), SoilDesert = H("#c9a56a"), SoilTundra = H("#8d8f96"), Sand = H("#e8d6a2"), SeaBed = H("#2c6f9c");
    /// Pale grass that has died, in patches on some grassland (DeadGrassShare of the tiles; 0: none).
    public Color DeadGrass = H("#c9c79a"); public float DeadGrassShare;

    // ---------- rock and snow ----------
    public Color Rock = H("#8f9096"), RockDark = H("#74727a"), Snow = H("#f6f9fc"), PeakFoot = H("#8a8272"), PeakFootCold = H("#8a8f98"), SnowDrift = H("#dde6ec");

    // ---------- what grows ----------
    public Color Conifer = H("#37824e"), ConiferSnowy = H("#3f7a5a"), Broadleaf = H("#6cb54c"), Trunk = H("#7a5236"), DeadWood = H("#5a5048");
    public Color Cactus = H("#5e9b56"), Reed = H("#5d8a3e"), ReedHead = H("#6b4a2c"), Bush = H("#a9b84e");
    /// Tints: these multiply a model's own colour (so 1,1,1 leaves it alone).
    public Color AutumnTint = new Color(1.5f, 0.95f, 0.5f), DesertRockTint = new Color(1.35f, 1.05f, 0.75f), TundraRockTint = new Color(1.05f, 1.1f, 1.2f);
    /// How far a tree's leaves stray from the mood's green, tree by tree (1: as in the bright look).
    public float LeafSpread = 1;
    /// Grass tufts: these are the colour itself.
    public Color TuftGrass = H("#6fae45"), TuftPlains = H("#d9c856"), TuftMarsh = H("#5f8f4a"), TuftTundra = H("#a8b08a");
    public Color MarshRim = H("#4f7a4e"), MarshPool = H("#3f8fa0"), MarshGlint = H("#6fb4c4");

    // ---------- water ----------
    /// The surface (alpha: how much of the bed shows through).
    public Color WaterDeep = new Color(0.16f, 0.5f, 0.8f, 0.84f), WaterShallow = new Color(0.22f, 0.74f, 0.86f, 0.74f);
    public Color Surf = H("#f2fbff"), SurfWash = new Color(1, 1, 1, 0.35f), Ripple = new Color(1, 1, 1, 1);
    public Color River = H("#4fb7ea"), RiverBank = H("#cfc07a");
    /// The slow bands of light on the water, and the two colours of the plain water of the Low level (deep, shallow).
    public Color WaterGlint = new Color(0.03f, 0.05f, 0.06f), FlatDeep = new Color(0.17f, 0.44f, 0.61f), FlatShallow = new Color(0.85f, 0.78f, 0.6f);

    // ---------- roads and buildings ----------
    public Color Road = H("#d9b77e"), RoadDark = H("#b9955f");
    public Color Stone = H("#c9c6bd"), StoneDark = H("#a19d94"), Wall = H("#efe2c4"), RoofTile = H("#c8643c");
    public Color Wood = H("#8a5a34"), WoodDark = H("#5a3a22"), WoodLight = H("#b98a55");
    /// A house's window by day; with LitWindows it shines in WindowLight instead.
    public Color Window = H("#5b7fa8"), WindowLight = H("#ffc76a"); public bool LitWindows;
    /// Torches at the gates of cities, with a pool of TorchPool light on the ground.
    public bool Torches; public Color TorchFlame = H("#ff9a2e"), TorchPool = H("#7a3a10");

    // ---------- every other colour ----------
    /// The general treatment: colour kept (1: all), then multiplied by Tint, then pulled toward Tone by ToneAmount.
    public float Saturation = 1, ToneAmount; public Color Tint = Colors.White, Tone = H("#808080");
    /// How brightly the glowing parts shine (fires, crystals, lit borders).
    public float Emission = 1.25f;

    // ---------- the colours of the realms ----------
    /// A realm's flat interface colour made into paint: saturation and value multiplied, value then lifted.
    public float TeamSaturation = 1.08f, TeamValue = 1.12f, TeamLift = 0.04f;
    /// The least value a realm's paint may have (dark colours are raised to it, so that they stand out from dark ground).
    public float TeamFloor;

    // ---------- sky and light ----------
    public Color SkyTop = H("#5d93cf"), SkyHorizon = H("#cfe0ee");
    /// What shows through the hair-wide gaps between tiles: the fine line round every tile (and its flat form without anti-aliasing).
    public Color Gap = H("#cfe0ee"), GapBelow = H("#9db4c8"), GapFlat = H("#4d5d64");
    public Color Ambient = H("#b9cdea"); public float AmbientEnergy = 0.5f;
    /// The sun: colour, how high it stands (degrees below the horizontal it shines down), where from, how strong, how dark its shadows.
    public Color Sun = H("#fff1d6"); public float SunPitch = -46, SunYaw = -38, SunEnergy = 1.05f, ShadowOpacity = 1;
    /// The second light, which casts no shadow: it tints the shadows, or, from behind and low, rims what stands up.
    public Color Fill = H("#a9c4ff"); public float FillPitch = -30, FillYaw = 140, FillEnergy = 0.22f;
    /// The haze of distance: colour, thickness, and where it starts and ends as multiples of the camera's distance.
    public Color Haze = H("#b9cfe0"); public float HazeDensity = 0.35f, HazeBegin = 1.15f, HazeEnd = 4.5f;
    /// How dark the shadows of the slow clouds are.
    public float CloudShadow = 0.13f;

    // ---------- the finished picture ----------
    public float Exposure = 0.92f, White = 1.6f, Brightness = 1, Contrast = 1.05f, PictureSaturation = 1;
    /// The same four without shadows (the renderer then lights the scene differently, see Map3DView.ApplyGfx); null: scaled from the above.
    public float? SunEnergyFlat, ExposureFlat, BrightnessFlat, ContrastFlat;
    public float GlowIntensity = 0.5f, GlowBloom = 0.02f, GlowThreshold = 1.0f;
    /// Darkened corners: how strong (0: none), in which colour, and how far in from the corners it reaches (0 to 1).
    public float Vignette; public Color VignetteColor = Colors.Black; public float VignetteReach = 0.55f;
    /// Colour curves over the finished picture: shadows and highlights each pulled toward a colour (amount 0: none).
    public Color GradeShadows = Colors.Black, GradeLights = Colors.White; public float GradeAmount;

    // ---------- what is not in sight ----------
    /// Land seen before but not now: how much of its colour is kept, then multiplied and lifted.
    public float VeilKeep = 0.4f; public Color VeilMul = new Color(0.56f, 0.58f, 0.62f), VeilAdd = new Color(0.035f, 0.05f, 0.07f), VeilProps = new Color(0.5f, 0.54f, 0.6f);
    /// Cities under the veil, and the player's units with nothing left to do: a tint and how grey.
    public Color DimTint = new Color(0.6f, 0.64f, 0.7f), SpentTint = new Color(0.72f, 0.72f, 0.74f); public float DimGrey = 0.6f, SpentGrey = 0.5f;
    /// The unknown: its slabs (two alternating), their sides, and the cloud banked up at its edge.
    public Color UnknownA = H("#18262c"), UnknownB = H("#1c2c33"), UnknownSide = H("#141f24"), UnknownSoil = H("#10191d");
    public Color Cloud = H("#22323a"), CloudTop = H("#2f434d"), CloudTop2 = H("#2b3e47");

    // ---------- lit tiles ----------
    public Color LitMove = new Color(1, 1, 1, 0.18f), LitMoveRing = new Color(1, 1, 1, 0.5f), LitMoveDot = new Color(1, 1, 1, 0.95f);
    public Color LitSelect = new Color(1, 0.85f, 0.4f, 1), LitInk = new Color(0.07f, 0.1f, 0.09f, 0.85f), LitSpot = new Color(0.94f, 0.78f, 0.37f, 0.6f);
    public Color LitTarget = new Color(0.86f, 0.2f, 0.14f, 1), LitChosen = new Color(0.55f, 0.11f, 0.11f, 0.98f), LitChosenRim = new Color(1, 0.85f, 0.8f, 0.9f);

    // ---------- shapes that carry the mood ----------
    /// The share of a wood's trees that stand bare and dead.
    public float DeadTrees;
    /// Broadleaf trees grow crooked, with a lopsided crown.
    public bool Gnarled;
    /// 0: the rounded peaks of the bright look. Toward 1: narrower, taller, leaning, with splinters of rock beside them.
    public float Jagged;
    /// The share of the bright look's snow that the peaks keep.
    public float SnowCaps = 1;
    /// Rare small things, as the share of open tiles that have one: a ring of standing stones, a gibbet, crows on the wing,
    /// wisps of mist over marsh and shore.
    public float StandingStones, Gibbets, Crows, Wisps;
    public Color Wisp = new Color(0.85f, 0.9f, 0.9f, 0.2f), Crow = H("#15151a");

    // ---------- the interface ----------
    public Color UiPaper = H("#1b2627"), UiPaper2 = H("#141d1e"), UiCard = H("#26363a"), UiCard2 = H("#31464a"), UiInk = H("#f2ead6"), UiInk2 = H("#a3ada2"),
        UiLine = H("#3a4d50"), UiEdge = H("#0b1213"), UiTrim = H("#8f7a4c"), UiLit = H("#e8bd58"), UiAccent = H("#c2452f"), UiGold = H("#e2b24c"),
        UiFace = H("#2c3d40"), UiFaceHover = H("#35494c"), UiFaceDown = H("#223033"), UiPanelBg = H("#1d2a2b"), UiBarBg = H("#1c2827");
    /// The glow at the top of the menu pages, and the primary (red) button's face, hover, pressed and border.
    public Color UiGlow = H("#24393b"), UiPrimary = H("#b9442d"), UiPrimaryHover = H("#cf5239"), UiPrimaryDown = H("#9a3220"), UiPrimaryEdge = H("#6b1f12");

    // ---------- the general treatment ----------
    public bool Grades => Saturation != 1 || ToneAmount != 0 || Tint != Colors.White;
    /// A colour as this mood shows it.
    public Color Grade(Color c)
    {
        float g = c.R * 0.3f + c.G * 0.59f + c.B * 0.11f, k = 1 - ToneAmount;
        return new Color((g + (c.R - g) * Saturation) * Tint.R * k + Tone.R * ToneAmount, (g + (c.G - g) * Saturation) * Tint.G * k + Tone.G * ToneAmount, (g + (c.B - g) * Saturation) * Tint.B * k + Tone.B * ToneAmount, c.A);
    }
    /// The colour that `Grade` turns into `c`: what a named colour is handed to the mesh builder as. (Its parts may lie outside 0..1.)
    public Color Raw(Color c)
    {
        if (!Grades) return c;
        float k = 1 - ToneAmount;
        float r = (c.R - Tone.R * ToneAmount) / k / Tint.R, gg = (c.G - Tone.G * ToneAmount) / k / Tint.G, b = (c.B - Tone.B * ToneAmount) / k / Tint.B;
        float g = r * 0.3f + gg * 0.59f + b * 0.11f;
        return new Color(g + (r - g) / Saturation, g + (gg - g) / Saturation, g + (b - g) / Saturation, c.A);
    }
    /// A realm's interface colour as the paint of its models, borders and roofs in this mood.
    public Color TeamShown(string hex)
    {
        var c = new Color(hex); c.ToHsv(out float h, out float s, out float v);
        return Color.FromHsv(h, Mathf.Min(1, s * TeamSaturation), Mathf.Max(TeamFloor, Mathf.Min(1, v * TeamValue + TeamLift)));
    }

    // ---------- the moods ----------
    public static readonly Mood Bright = new() { SunEnergyFlat = 1.7f, ExposureFlat = 1.1f, BrightnessFlat = 1.05f, ContrastFlat = 1.125f };
    public static readonly Mood Grim = Moods.Grim(), Dusk = Moods.Dusk(), Blighted = Moods.Blighted();
    public static readonly Mood[] All = { Bright, Grim, Dusk, Blighted };
    public const string Default = "bright";

    public static Mood Cur { get; private set; } = Bright;
    /// Raised after the mood in use has changed and everything built from the old one has been thrown away.
    public static event Action? Changed;
    public static Mood? Find(string? id) { foreach (var m in All) if (m.Id == id) return m; return null; }
    public static string Next(string? id) { int k = Array.IndexOf(All, Find(id) ?? Bright); return All[(k + 1) % All.Length].Id; }
    public static void Use(string? id)
    {
        var next = Find(id) ?? Bright;
        if (next == Cur) return;
        Cur = next;
        Map3D.Pal.Apply(next);
        Map3D.Map3DView.ForgetBuilt();
        Ui.ApplyMood(next);
        Changed?.Invoke();
    }
}

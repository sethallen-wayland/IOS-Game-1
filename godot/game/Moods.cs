// The dark-fantasy moods: three art directions for the same low-poly world. Each sets every field of Mood that it wants different
// from the bright look; what it leaves alone goes through its general treatment (Saturation, Tint, Tone).
using Godot;

namespace Meridian.Game;

public static class Moods
{
    static Color H(string h) => new Color(h);
    static Color A(string h, float a) { var c = new Color(h); c.A = a; return c; }

    /// Overcast moorland: earth and moss under a lid of cold grey cloud, mist closing the distance, bare trees among the pines,
    /// weathered stone, and the realms' colours as deep heraldic tones.
    public static Mood Grim() => new()
    {
        Id = "grim", Name = "Grim",
        Grass = H("#66755a"), Plains = H("#8b8662"), Desert = H("#a39274"), Tundra = H("#98a3a9"), Forest = H("#465a44"), Marsh = H("#48584e"), Mountain = H("#6d716c"),
        Hill = H("#727c58"), HillPlains = H("#86805e"), HillDesert = H("#978669"), HillTundra = H("#a4adb2"),
        Soil = H("#5f4d3b"), SoilDeep = H("#45382c"), SoilDesert = H("#96846a"), SoilTundra = H("#70757a"), Sand = H("#b5aa90"), SeaBed = H("#2c4452"),
        Rock = H("#74777c"), RockDark = H("#575a60"), Snow = H("#d6dde1"), PeakFoot = H("#64615a"), PeakFootCold = H("#666a70"), SnowDrift = H("#c3ccd0"),
        Conifer = H("#2c4638"), ConiferSnowy = H("#35503f"), Broadleaf = H("#5f7245"), Trunk = H("#4f4136"), DeadWood = H("#4b443e"),
        Cactus = H("#5c7450"), Reed = H("#5d6b3e"), ReedHead = H("#4b3a2c"), Bush = H("#80804e"),
        AutumnTint = new Color(1.3f, 0.92f, 0.55f), DesertRockTint = new Color(1.2f, 1.05f, 0.85f), TundraRockTint = new Color(1.05f, 1.1f, 1.15f), LeafSpread = 0.7f,
        TuftGrass = H("#55653a"), TuftPlains = H("#8f8750"), TuftMarsh = H("#465638"), TuftTundra = H("#8a8f78"),
        MarshRim = H("#3d4d3c"), MarshPool = H("#37545c"), MarshGlint = H("#7f9ba0"),
        WaterDeep = new Color(0.14f, 0.26f, 0.33f, 0.9f), WaterShallow = new Color(0.28f, 0.43f, 0.47f, 0.78f),
        Surf = H("#cdd6d8"), SurfWash = new Color(0.85f, 0.9f, 0.9f, 0.3f), Ripple = new Color(0.85f, 0.9f, 0.92f, 0.5f),
        River = H("#4f6c78"), RiverBank = H("#8a8466"),
        WaterGlint = new Color(0.04f, 0.05f, 0.05f), FlatDeep = new Color(0.14f, 0.24f, 0.3f), FlatShallow = new Color(0.5f, 0.52f, 0.46f),
        Road = H("#a8987a"), RoadDark = H("#7f715a"),
        Stone = H("#a3a19b"), StoneDark = H("#7b7973"), Wall = H("#c6bca6"), RoofTile = H("#83503c"),
        Wood = H("#614832"), WoodDark = H("#412f23"), WoodLight = H("#8c7254"), Window = H("#353f4b"),
        Saturation = 0.62f, Tint = new Color(0.84f, 0.86f, 0.88f), Tone = H("#5c6268"), ToneAmount = 0.08f, Emission = 1.25f,
        TeamSaturation = 1.06f, TeamValue = 0.94f, TeamLift = 0.02f, TeamFloor = 0.5f,
        SkyTop = H("#6f7880"), SkyHorizon = H("#aab2b6"), Gap = H("#4d5553"), GapBelow = H("#434a49"), GapFlat = H("#3f4645"),
        Ambient = H("#aeb8c4"), AmbientEnergy = 0.78f,
        Sun = H("#dfe7ee"), SunPitch = -56, SunYaw = -30, SunEnergy = 0.7f, ShadowOpacity = 0.5f,
        Fill = H("#bfc8d2"), FillPitch = -35, FillYaw = 140, FillEnergy = 0.26f,
        Haze = H("#a9b1b4"), HazeDensity = 0.85f, HazeBegin = 0.92f, HazeEnd = 2.5f, CloudShadow = 0.2f,
        Exposure = 0.86f, Contrast = 1.1f, PictureSaturation = 0.9f,
        Vignette = 0.3f, VignetteColor = H("#12181c"),
        VeilKeep = 0.35f, VeilMul = new Color(0.5f, 0.53f, 0.57f), VeilAdd = new Color(0.03f, 0.04f, 0.055f), VeilProps = new Color(0.52f, 0.55f, 0.6f),
        DimTint = new Color(0.62f, 0.66f, 0.72f), DimGrey = 0.7f,
        // the unknown is a bank of pale mist: the one light thing on a dark map
        UnknownA = H("#687174"), UnknownB = H("#6e777a"), UnknownSide = H("#586063"), UnknownSoil = H("#4c5457"),
        Cloud = H("#7c8588"), CloudTop = H("#9aa3a5"), CloudTop2 = H("#8b9497"),
        DeadTrees = 0.3f, Jagged = 0.3f, SnowCaps = 0.8f, StandingStones = 0.035f, Gibbets = 0.012f, Crows = 0.05f, Wisps = 0.5f,
        Wisp = new Color(0.8f, 0.85f, 0.86f, 0.15f),
        // overcast: soft-edged shadows, deep creases, a cold edge to the figures, pale mist over the unknown, murky water
        Occlusion = 1.8f, SunSize = 3.5f, Rim = H("#c8d4dc"), RimStrength = 0.35f, Toon = 0.3f, Mottle = 0.09f,
        WaterSky = H("#aab2b6"), Clarity = 0.6f, Caustics = 0.15f,
        Mist = H("#6f787b"), MistTop = H("#9aa3a5"), MistUnknown = 0.85f, MistSeen = 0.3f,
        // iron and aged parchment
        UiShade = H("#191b1c"), UiShadeAmount = 0.2f, UiGrey = 0.35f,
    };

    /// A sample of a grimmer, more realistic direction (Potential Graphic Change): the Grim look, darker and heavier, with real
    /// textures on the ground and on the Gorrakh's figures and towns, torches at the gates and thicker mist.
    public static Mood GrimReal()
    {
        var m = Grim();
        m.Id = "grimreal"; m.Name = "Grim (textured)"; m.Textured = true;
        m.Grass = H("#545f45"); m.Plains = H("#77704f"); m.Forest = H("#3a4a38"); m.Hill = H("#5f6849"); m.HillPlains = H("#716a4e");
        m.Marsh = H("#3d4a40"); m.Soil = H("#4a3b2d"); m.SoilDeep = H("#33291f"); m.Desert = H("#8f7f63");
        m.Saturation = 0.55f; m.Tint = new Color(0.8f, 0.82f, 0.84f); m.ToneAmount = 0.1f;
        m.SkyTop = H("#4a5258"); m.SkyHorizon = H("#8a9296");
        m.Ambient = H("#9aa4b0"); m.AmbientEnergy = 0.62f;
        m.Sun = H("#e2e4e2"); m.SunPitch = -42; m.SunYaw = -38; m.SunEnergy = 0.95f; m.ShadowOpacity = 0.75f;
        m.FillEnergy = 0.2f;
        m.Haze = H("#8c9598"); m.HazeDensity = 0.95f; m.HazeBegin = 0.8f; m.HazeEnd = 2.1f; m.CloudShadow = 0.28f;
        m.Exposure = 0.82f; m.Contrast = 1.16f; m.PictureSaturation = 0.85f;
        m.Vignette = 0.42f;
        m.Emission = 1.5f;
        m.TeamSaturation = 0.78f; m.TeamValue = 0.8f;
        m.DeadTrees = 0.45f; m.Crows = 0.08f; m.Gibbets = 0.02f;
        // nearer the real: less banding on the figures, the textures carry the ground's variety
        m.Toon = 0.15f; m.RimStrength = 0.25f; m.Mottle = 0.04f; m.Blend = 0.8f; m.SunSize = 2.5f;
        return m;
    }

    /// The ember hour: a low orange sun against blue-violet shade, long shadows, windows and torches lit, the forge glowing,
    /// dark water that catches the last light. Colours stay rich; it is the light that is going.
    public static Mood Dusk() => new()
    {
        Id = "dusk", Name = "Dusk",
        Grass = H("#506c40"), Plains = H("#7c7246"), Desert = H("#93755c"), Tundra = H("#989fb4"), Forest = H("#38563c"), Marsh = H("#3f5a4c"), Mountain = H("#64616c"),
        Hill = H("#5e7242"), HillPlains = H("#766c44"), HillDesert = H("#886c56"), HillTundra = H("#a4aabc"),
        Soil = H("#6b4232"), SoilDeep = H("#4b2e2a"), SoilDesert = H("#745440"), SoilTundra = H("#6a6c80"), Sand = H("#a8917a"), SeaBed = H("#1a2848"),
        Rock = H("#6c6876"), RockDark = H("#504c5c"), Snow = H("#eaddd8"), PeakFoot = H("#5c5560"), PeakFootCold = H("#595866"), SnowDrift = H("#c4c7d8"),
        Conifer = H("#234a3c"), ConiferSnowy = H("#2e5249"), Broadleaf = H("#4c7038"), Trunk = H("#4c3229"), DeadWood = H("#4a3c3c"),
        Cactus = H("#4f8a52"), Reed = H("#5a7a36"), ReedHead = H("#5a3824"), Bush = H("#9a9a40"),
        AutumnTint = new Color(1.9f, 0.85f, 0.35f), DesertRockTint = new Color(1.4f, 1.0f, 0.75f), TundraRockTint = new Color(1.0f, 1.05f, 1.3f),
        TuftGrass = H("#486434"), TuftPlains = H("#8a7a3e"), TuftMarsh = H("#3c5a3e"), TuftTundra = H("#868a98"),
        MarshRim = H("#345a44"), MarshPool = H("#2c4a70"), MarshGlint = H("#e8a868"),
        WaterDeep = new Color(0.06f, 0.11f, 0.24f, 0.9f), WaterShallow = new Color(0.17f, 0.3f, 0.44f, 0.78f),
        Surf = H("#d9b79c"), SurfWash = new Color(1f, 0.8f, 0.62f, 0.3f), Ripple = new Color(1f, 0.82f, 0.62f, 0.45f),
        River = H("#3a5f96"), RiverBank = H("#8a705a"),
        WaterGlint = new Color(0.13f, 0.065f, 0.02f), FlatDeep = new Color(0.07f, 0.12f, 0.26f), FlatShallow = new Color(0.5f, 0.44f, 0.4f),
        Road = H("#b08c66"), RoadDark = H("#846850"),
        Stone = H("#b0a4a0"), StoneDark = H("#83767a"), Wall = H("#dcbc94"), RoofTile = H("#a23e28"),
        Wood = H("#6e442a"), WoodDark = H("#45291f"), WoodLight = H("#a87a4a"), Window = H("#ffc76a"), WindowLight = H("#ffcf78"), LitWindows = true,
        Torches = true, TorchFlame = H("#ffa23a"), TorchPool = H("#8a4412"),
        Saturation = 0.85f, Tint = new Color(0.8f, 0.76f, 0.78f), Emission = 1.6f,
        TeamSaturation = 1.0f, TeamValue = 0.92f, TeamLift = 0.02f, TeamFloor = 0.55f,
        SkyTop = H("#2c2a5e"), SkyHorizon = H("#e08a5a"), Gap = H("#2e2a40"), GapBelow = H("#252236"), GapFlat = H("#2a2638"),
        Ambient = H("#8088ae"), AmbientEnergy = 0.78f,
        Sun = H("#ffba84"), SunPitch = -21, SunYaw = -64, SunEnergy = 1.35f, ShadowOpacity = 0.92f,
        Fill = H("#7c78c8"), FillPitch = -40, FillYaw = 120, FillEnergy = 0.3f,
        Haze = H("#6c5c78"), HazeDensity = 0.5f, HazeBegin = 1.05f, HazeEnd = 3.4f, CloudShadow = 0.1f,
        Exposure = 0.9f, Contrast = 1.1f, PictureSaturation = 0.86f,
        GlowIntensity = 1.3f, GlowBloom = 0.1f, GlowThreshold = 0.8f,
        Vignette = 0.38f, VignetteColor = H("#0c0a20"),
        VeilKeep = 0.3f, VeilMul = new Color(0.56f, 0.56f, 0.72f), VeilAdd = new Color(0.06f, 0.06f, 0.12f), VeilProps = new Color(0.55f, 0.55f, 0.72f),
        DimTint = new Color(0.55f, 0.55f, 0.75f), DimGrey = 0.65f, SpentTint = new Color(0.68f, 0.68f, 0.76f),
        UnknownA = H("#15142c"), UnknownB = H("#191832"), UnknownSide = H("#100f22"), UnknownSoil = H("#0c0b1a"),
        Cloud = H("#1c1d40"), CloudTop = H("#34365e"), CloudTop2 = H("#2a2b50"),
        DeadTrees = 0.06f, SnowCaps = 0.9f, Crows = 0.03f, Wisps = 0,
        // a low sun: crisp long shadows, the figures edged in its orange, the sea catching the sunset
        Occlusion = 1.5f, SunSize = 0.8f, Rim = H("#ffb070"), RimStrength = 0.6f, Toon = 0.55f,
        WaterSky = H("#e08a5a"), Clarity = 0.7f, Caustics = 0.3f,
        Mist = H("#15142c"), MistTop = H("#34365e"), MistUnknown = 0.9f, MistSeen = 0.2f,
        // warm brass on plum-dark iron
        UiShade = H("#2a1a2e"), UiShadeAmount = 0.14f, UiGrey = 0.1f,
    };

    /// The withering: a land gone wrong. Bile-green grass with pale dead patches, black splintered peaks without snow, crooked and
    /// dead trees, a dark teal sea, pools that glow faintly, bruised purple closing in at the edges, and a cold green light from behind.
    public static Mood Blighted() => new()
    {
        Id = "blighted", Name = "Blighted",
        Grass = H("#667445"), Plains = H("#8c8450"), Desert = H("#a8977e"), Tundra = H("#9498b0"), Forest = H("#3b5442"), Marsh = H("#3b5646"), Mountain = H("#46424f"),
        Hill = H("#6e7442"), HillPlains = H("#857c42"), HillDesert = H("#9a8a72"), HillTundra = H("#a6a9c2"),
        Soil = H("#4b3a3c"), SoilDeep = H("#33282e"), SoilDesert = H("#857462"), SoilTundra = H("#62627a"), Sand = H("#a39a86"), SeaBed = H("#0f3a40"),
        DeadGrass = H("#b9b684"), DeadGrassShare = 0.34f,
        Rock = H("#4e4a5a"), RockDark = H("#34313d"), Snow = H("#c9c4d6"), PeakFoot = H("#3a3742"), PeakFootCold = H("#3c3c4a"), SnowDrift = H("#c4c4da"),
        Conifer = H("#27473f"), ConiferSnowy = H("#315049"), Broadleaf = H("#4f6230"), Trunk = H("#3a2e30"), DeadWood = H("#2e2a30"),
        Cactus = H("#4f6e4a"), Reed = H("#56682e"), ReedHead = H("#3c2c30"), Bush = H("#77783a"),
        AutumnTint = new Color(1.25f, 1.1f, 0.55f), DesertRockTint = new Color(1.5f, 1.3f, 1.1f), TundraRockTint = new Color(1.4f, 1.4f, 1.7f), LeafSpread = 0.8f,
        TuftGrass = H("#6c8038"), TuftPlains = H("#a39a50"), TuftMarsh = H("#4c6a3a"), TuftTundra = H("#8a8a9c"),
        MarshRim = H("#2c4034"), MarshPool = H("#3f8a5a"), MarshGlint = H("#a8f08a"),
        WaterDeep = new Color(0.03f, 0.21f, 0.24f, 0.92f), WaterShallow = new Color(0.09f, 0.42f, 0.4f, 0.78f),
        Surf = H("#94b0a4"), SurfWash = new Color(0.7f, 0.95f, 0.82f, 0.28f), Ripple = new Color(0.7f, 0.95f, 0.85f, 0.8f),
        River = H("#2f9a8c"), RiverBank = H("#6f6a50"),
        WaterGlint = new Color(0.04f, 0.13f, 0.08f), FlatDeep = new Color(0.04f, 0.21f, 0.24f), FlatShallow = new Color(0.4f, 0.48f, 0.4f),
        Road = H("#9a8c74"), RoadDark = H("#6e6252"),
        Stone = H("#86848c"), StoneDark = H("#605e68"), Wall = H("#b0a894"), RoofTile = H("#6a3442"),
        Wood = H("#4e3c34"), WoodDark = H("#322528"), WoodLight = H("#7a6450"), Window = H("#2a2a3a"),
        Saturation = 0.72f, Tint = new Color(0.78f, 0.82f, 0.8f), Tone = H("#3b3350"), ToneAmount = 0.1f, Emission = 1.7f,
        TeamSaturation = 1.14f, TeamValue = 1.04f, TeamLift = 0.03f, TeamFloor = 0.58f,
        SkyTop = H("#241a36"), SkyHorizon = H("#5a4a6a"), Gap = H("#1e1a28"), GapBelow = H("#181420"), GapFlat = H("#201c2a"),
        Ambient = H("#7868a8"), AmbientEnergy = 0.72f,
        Sun = H("#e4e6d0"), SunPitch = -40, SunYaw = -34, SunEnergy = 0.95f, ShadowOpacity = 0.85f,
        // the rim: low, from behind the scene, cold green
        Fill = H("#62ffbe"), FillPitch = -10, FillYaw = 168, FillEnergy = 0.5f,
        Haze = H("#4b3a62"), HazeDensity = 0.75f, HazeBegin = 1.0f, HazeEnd = 2.8f, CloudShadow = 0.22f,
        Exposure = 0.95f, Contrast = 1.08f, PictureSaturation = 0.9f,
        GlowIntensity = 0.75f, GlowBloom = 0.05f, GlowThreshold = 0.95f,
        Vignette = 0.55f, VignetteColor = H("#1c0c2c"), VignetteReach = 0.62f,
        VeilKeep = 0.25f, VeilMul = new Color(0.56f, 0.54f, 0.66f), VeilAdd = new Color(0.07f, 0.055f, 0.1f), VeilProps = new Color(0.56f, 0.53f, 0.66f),
        DimTint = new Color(0.6f, 0.56f, 0.72f), DimGrey = 0.7f, SpentTint = new Color(0.7f, 0.68f, 0.76f),
        UnknownA = H("#1a1426"), UnknownB = H("#1e172b"), UnknownSide = H("#130e1c"), UnknownSoil = H("#0e0a15"),
        Cloud = H("#2c2440"), CloudTop = H("#4a3e62"), CloudTop2 = H("#3c3252"),
        DeadTrees = 0.45f, Gnarled = true, Jagged = 1, SnowCaps = 0, StandingStones = 0.03f, Gibbets = 0.03f, Crows = 0.08f, Wisps = 0.6f,
        Wisp = new Color(0.62f, 0.95f, 0.7f, 0.2f),
        // the cold green light from behind edges every figure; a sour mist; dark water with little to see in it
        Occlusion = 1.6f, SunSize = 1.5f, Rim = H("#62ffbe"), RimStrength = 0.55f, Toon = 0.5f, Mottle = 0.1f,
        WaterSky = H("#5a4a6a"), Clarity = 0.6f, Caustics = 0.25f,
        Mist = H("#2c2440"), MistTop = H("#4a3e62"), MistUnknown = 0.9f, MistSeen = 0.22f,
        // bruised iron, bone ink, dried blood
        UiShade = H("#1a1426"), UiShadeAmount = 0.16f, UiGrey = 0.2f,
    };
}

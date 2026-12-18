// The interface's themes. A theme is a handful of chosen colours and a shape (how round its corners are, whether they are cut
// straight, how heavy its frames are, its emblem); every other colour of the interface is worked out from those (`Ui.Apply`).
// There is one theme for each race, worn by the match screen of whoever plays that race, and a neutral one for the menus.
// The world's mood (Mood.cs) lays a slight shade over whichever theme is in use; text is then checked against its grounds and
// pushed lighter or darker until it can be read (contrast of at least 4.5 to 1, as WCAG AA asks of body text).
using System;
using System.Collections.Generic;
using Godot;

namespace Meridian.Game;

public sealed class UiTheme
{
    public string Id = "neutral";
    /// The darkest ground. Panels, cards and button faces are steps lighter than it.
    public Color Base = new("#141d1e");
    /// The bright colour: titles, what is switched on, what is being researched.
    public Color Accent = new("#e8bd58");
    /// The face of the one button that matters most on a screen (End Turn, Found city, Start).
    public Color Primary = new("#b9442d");
    /// Body text, and the colour of frames and ornaments.
    public Color Ink = new("#f2ead6"), Trim = new("#8f7a4c");
    /// Corner radii are multiplied by this (0: square).
    public float Radius = 1;
    /// Corners are cut straight across instead of rounded.
    public bool Chamfer;
    /// The width of the frame round panels and bars.
    public int Frame = 1;
    /// The glyph (Icons.UI) shown in the top bar and beside panel titles.
    public string Emblem = "compass";
    /// How far each layer is lifted from the one below (1: the usual steps).
    public float Lift = 1;

    public static readonly UiTheme Neutral = new();
    /// By race id (Engine.RACES).
    public static readonly Dictionary<string, UiTheme> Races = new()
    {
        // royal blue and gold, crimson for what matters: modest corners
        ["humans"] = new() { Id = "humans", Base = new("#121a2c"), Accent = new("#f1c75c"), Primary = new("#b23a3a"), Ink = new("#f3ecdc"), Trim = new("#a08a55"), Radius = 0.6f, Emblem = "em-humans" },
        // deep forest and young leaves: everything rounded
        ["elves"] = new() { Id = "elves", Base = new("#0f2119"), Accent = new("#b9e28a"), Primary = new("#2c8a5c"), Ink = new("#eef4e3"), Trim = new("#7fa56c"), Radius = 1.7f, Emblem = "em-elves" },
        // smoked stone, amber and bronze: cut corners, heavy frames
        ["dwarves"] = new() { Id = "dwarves", Base = new("#211a14"), Accent = new("#f0b24a"), Primary = new("#a4621c"), Ink = new("#f6ebd8"), Trim = new("#ad8f58"), Radius = 0.45f, Chamfer = true, Frame = 2, Emblem = "em-dwarves" },
        // moss-black and acid yellow-green, blood red: rough cut corners
        ["orcs"] = new() { Id = "orcs", Base = new("#191d11"), Accent = new("#c8de4c"), Primary = new("#a63326"), Ink = new("#eff1dd"), Trim = new("#84914a"), Radius = 0.8f, Chamfer = true, Emblem = "em-orcs" },
        // night violet and orchid
        ["darkelves"] = new() { Id = "darkelves", Base = new("#18112b"), Accent = new("#d99cf6"), Primary = new("#7a3ec4"), Ink = new("#f3ecfa"), Trim = new("#9273ba"), Radius = 1f, Emblem = "em-darkelves" },
        // deep water and sea-glass
        ["lizardfolk"] = new() { Id = "lizardfolk", Base = new("#0c2025"), Accent = new("#62e2d0"), Primary = new("#167f7e"), Ink = new("#e9f8f5"), Trim = new("#52a09d"), Radius = 1.35f, Emblem = "em-lizardfolk" },
        // warm earth, butter and baked orange: soft corners
        ["halflings"] = new() { Id = "halflings", Base = new("#2a1c12"), Accent = new("#ffbb68"), Primary = new("#c2622a"), Ink = new("#fcf1df"), Trim = new("#b58e5c"), Radius = 1.2f, Emblem = "em-halflings", Lift = 1.1f },
        // ash, bone and embers: no rounding at all
        // deep sea and foam: rounded like the waves
        ["seaelves"] = new() { Id = "seaelves", Base = new("#0b1a2c"), Accent = new("#8fd0f0"), Primary = new("#2a5fa8"), Ink = new("#eef6ff"), Trim = new("#6f9ac0"), Radius = 1.5f, Emblem = "em-seaelves" },
        // night desert, rose silk and gold
        ["ashari"] = new() { Id = "ashari", Base = new("#24121c"), Accent = new("#f0c070"), Primary = new("#b0447a"), Ink = new("#fff0f6"), Trim = new("#c28a6a"), Radius = 1.1f, Emblem = "em-ashari" },
        // ice and slate: square and heavy
        ["rimeborn"] = new() { Id = "rimeborn", Base = new("#101b24"), Accent = new("#bfe3f5"), Primary = new("#4f7f9f"), Ink = new("#f0f7fb"), Trim = new("#8fb0c4"), Radius = 0.3f, Chamfer = true, Frame = 2, Emblem = "em-rimeborn" },
        // grave-stone and a cold green light
        ["barrowed"] = new() { Id = "barrowed", Base = new("#121214"), Accent = new("#9be37a"), Primary = new("#4a4a5a"), Ink = new("#ecefe6"), Trim = new("#7a7a6e"), Radius = 0.6f, Emblem = "em-barrowed" },
        ["drakkull"] = new() { Id = "drakkull", Base = new("#1b1919"), Accent = new("#ff8558"), Primary = new("#8f1e1e"), Ink = new("#f0eae0"), Trim = new("#a69d8f"), Radius = 0, Emblem = "em-drakkull" },
    };
    public static UiTheme For(string? race) => race != null && Races.TryGetValue(race, out var t) ? t : Neutral;

    // ---------- reading text: contrast ----------
    static double Lin(float c) => c <= 0.04045 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4);
    public static double Luminance(Color c) => 0.2126 * Lin(c.R) + 0.7152 * Lin(c.G) + 0.0722 * Lin(c.B);
    /// The contrast of two colours, from 1 (the same) to 21 (black on white).
    public static double Contrast(Color a, Color b)
    {
        double la = Luminance(a), lb = Luminance(b);
        return (Math.Max(la, lb) + 0.05) / (Math.Min(la, lb) + 0.05);
    }
    /// `ink` moved toward white or black (whichever is further from the grounds) until it stands off each of them by `ratio`.
    public static Color Legible(Color ink, double ratio, params Color[] grounds)
    {
        double mean = 0;
        foreach (var g in grounds) mean += Luminance(g);
        var to = mean / Math.Max(1, grounds.Length) < 0.3 ? Colors.White : Colors.Black;
        var c = ink;
        for (int k = 0; k <= 20; k++)
        {
            c = ink.Lerp(to, k / 20f);
            bool ok = true;
            foreach (var g in grounds) if (Contrast(c, g) < ratio) { ok = false; break; }
            if (ok) break;
        }
        c.A = ink.A;
        return c;
    }
    /// A ground lifted toward the light: lighter and a little less coloured.
    public static Color Lifted(Color c, float by)
    {
        c.ToHsv(out float h, out float s, out float v);
        return Color.FromHsv(h, Mathf.Clamp(s * (1 - by * 0.9f), 0, 1), Mathf.Clamp(v + by, 0, 1));
    }
}

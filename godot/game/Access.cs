// The settings that make the game easier to see, read and control: the size of the interface and of its letters, how soon
// tooltips and the hover card show, colour-blind-safe colours, the keys, and how loudly big moments interrupt. Apply puts a
// profile's choices in force; the settings page (Shell) and the profile (ProfileSettings) hold them.
using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Meridian.Game;

public static class Access
{
    /// The interface sizes on offer, in percent.
    public static readonly int[] SCALES = { 80, 90, 100, 115, 130, 150 };
    public static readonly string[] TEXT_SIZES = { "normal", "large", "larger" };
    public static readonly string[] TIP_DELAYS = { "short", "normal", "long" };
    public static readonly int[] HOVER_DELAYS = { 0, 200, 400, 700, 1000 };
    public static readonly string[] MOMENTS = { "full", "brief", "off" };
    /// The kinds of notification the history filters by and the settings can mute.
    public static readonly string[] KINDS = { "war", "cities", "research", "diplomacy", "magic", "other" };

    /// The interface's size as a factor (1 = 100%): the window's content scale. The 3D map undoes it for its camera, so the
    /// world is drawn the same however large the interface is.
    public static float UiScale { get; private set; } = 1;
    /// How big moments are shown: full | brief | off.
    public static string Moments = "full";
    /// Selecting the next unit by itself moves the camera to it.
    public static bool FollowUnit = true;
    /// Notification kinds kept out of the stack.
    public static HashSet<string> Muted = new();

    public static double TextFactor(string size) => size switch { "large" => 1.15, "larger" => 1.3, _ => 1 };
    public static double TipSeconds(string delay) => delay switch { "short" => 0.15, "long" => 1.0, _ => 0.5 };

    /// Puts the settings in force. The interface size and the letters need the theme made again (the caller rebuilds the page);
    /// a match started afterwards is built with them.
    public static void Apply(ProfileSettings set, Window? window)
    {
        UiScale = (SCALES.Contains(set.uiScale) ? set.uiScale : 100) / 100f;
        if (window != null) window.ContentScaleFactor = UiScale;
        Ui.TextScale = TextFactor(set.textSize);
        ProjectSettings.SetSetting("gui/timers/tooltip_delay_sec", TipSeconds(set.tipDelay));
        HoverCard.DelayMs = Math.Max(0, set.hoverDelay);
        Lenses.Auto = set.lensAuto;
        Palette.Safe = set.colours == "safe";
        Moments = MOMENTS.Contains(set.moments) ? set.moments : "full";
        FollowUnit = set.followUnit;
        Muted = new HashSet<string>(set.muted ?? new());
        set.keys ??= new();
        Keys.Use(set.keys);
    }

    /// The history and mute kind of a notification kind (LogEntry.kind).
    public static string KindOf(string? kind) => kind switch
    {
        "war" or "combat" or "threat" or "emergency" or "sentry" => "war",
        "production" or "growth" or "city" or "loyalty" or "wonder" or "citystate" => "cities",
        "research" or "boost" or "tradition" or "discovery" or "era" => "research",
        "diplomacy" or "trade" or "contact" or "government" => "diplomacy",
        "spell" or "magic" or "dread" => "magic",
        _ => "other",
    };
}

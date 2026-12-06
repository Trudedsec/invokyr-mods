using System;
using System.Collections.Generic;
using BepInEx.Configuration;

namespace InvokyrRoomMap;

internal enum RevealMode { Sight, Hearing, SightAndHearing }

internal static class Cfg
{
    // Display
    internal static ConfigEntry<bool> MiniEnabled;
    internal static ConfigEntry<float> MiniSize;
    internal static ConfigEntry<float> MiniZoom;
    internal static ConfigEntry<bool> RotateWithPlayer;
    internal static ConfigEntry<float> Opacity;
    internal static ConfigEntry<bool> RevealLayout;
    internal static ConfigEntry<float> MiniX;
    internal static ConfigEntry<float> MiniY;
    internal static ConfigEntry<bool> HideOnWayOut;
    internal static ConfigEntry<string> HideDuringEvents;

    // Keys
    internal static ConfigEntry<string> BigMapKey;
    internal static ConfigEntry<string> ZoomInKey;
    internal static ConfigEntry<string> ZoomOutKey;
    internal static ConfigEntry<string> LayoutKey;

    // Vision
    internal static ConfigEntry<float> SightRange;
    internal static ConfigEntry<bool> ShowViewCone;
    internal static ConfigEntry<RevealMode> EnemyReveal;
    internal static ConfigEntry<float> WallMinHeight;

    // Tracking
    internal static ConfigEntry<int> WalkRooms;
    internal static ConfigEntry<int> SprintRooms;
    internal static ConfigEntry<float> ForgetSeconds;
    internal static ConfigEntry<bool> ShowTeammates;
    internal static ConfigEntry<bool> ShareExploration;
    internal static ConfigEntry<string> MimicTypes;
    internal static ConfigEntry<bool> MimicAlwaysVisible;
    internal static ConfigEntry<string> IgnoreTypes;
    internal static ConfigEntry<string> IgnoreNames;
    internal static ConfigEntry<bool> DebugLog;

    private const string DefaultIgnore = "WanderingDiceEntity,HorsemanMonsterEntity,CursedPlayer";
    private static readonly KeyList Mimics = new(), IgnTypes = new(), IgnNames = new(), HiddenEvents = new();

    internal static void Bind(ConfigFile c)
    {
        MiniEnabled = c.Bind("1 Display", "MinimapEnabled", true, "Show the corner minimap. The full map key works either way.");
        MiniSize = c.Bind("1 Display", "MinimapSize", 260f, "Minimap size in screen pixels.");
        MiniZoom = c.Bind("1 Display", "MinimapZoom", 5f, "Minimap scale in screen pixels per metre. Also changed in-game with the zoom keys.");
        RotateWithPlayer = c.Bind("1 Display", "RotateWithPlayer", true, "true = minimap turns so your facing is always up. false = north-up.");
        Opacity = c.Bind("1 Display", "Opacity", 0.92f, "Map opacity (0-1).");
        RevealLayout = c.Bind("1 Display", "RevealWholeLayout", false, "Show every room of the level dimmed from the start instead of only explored rooms and their neighbours.");
        MiniX = c.Bind("1 Display", "MinimapX", -1f, "Minimap centre across the screen (0 = left edge, 1 = right edge). -1 = top-right corner. Easiest to set with the layout key.");
        MiniY = c.Bind("1 Display", "MinimapY", -1f, "Minimap centre up the screen (0 = bottom, 1 = top). -1 = top-right corner.");
        HideOnWayOut = c.Bind("1 Display", "HideOnWayOut", true, "Hide the map during board events where the goal is to find your way back (like the final board), so the map doesn't give the route away.");
        HideDuringEvents = c.Bind("1 Display", "HideDuringEvents", "", "Comma-separated game event names (e.g. GED_Escape) that also hide the map. Every event that starts is written to the log, so you can find names there.");

        BigMapKey = c.Bind("2 Keys", "FullMapKey", "Tab", "Hold to show the full level map.");
        ZoomInKey = c.Bind("2 Keys", "ZoomInKey", "Equals", "Zoom the minimap in.");
        ZoomOutKey = c.Bind("2 Keys", "ZoomOutKey", "Minus", "Zoom the minimap out.");
        LayoutKey = c.Bind("2 Keys", "LayoutKey", "F7", "Move and resize the minimap: press to start, drag it with the mouse, scroll to resize, press again to save.");

        SightRange = c.Bind("4 Vision", "SightRange", 10f, "How far you can see, in metres. Walls cut your view short; furniture and loose objects don't.");
        ShowViewCone = c.Bind("4 Vision", "ShowViewCone", true, "Draw what you can see on the map: your field of view, cut off where walls block it.");
        EnemyReveal = c.Bind("4 Vision", "EnemyReveal", RevealMode.Sight, "Sight = enemies show only while they are in your view cone. Hearing = enemies within the hearing range (in rooms) show. SightAndHearing = either.");
        WallMinHeight = c.Bind("4 Vision", "WallMinHeight", 1.8f, "Solid things at least this tall (metres) and about a metre wide count as walls that block your view. Raise it if tall furniture blocks too much.");

        WalkRooms = c.Bind("3 Tracking", "HearingRoomsWalking", 1, "Used when EnemyReveal includes Hearing. While walking you hear enemies up to this many rooms away (1 = the 3x3 block of rooms around you).");
        SprintRooms = c.Bind("3 Tracking", "HearingRoomsSprinting", 0, "While sprinting your own noise drowns things out: you only hear enemies this many rooms away (0 = only your own room).");
        ForgetSeconds = c.Bind("3 Tracking", "ForgetSeconds", 2f, "After an enemy leaves your hearing range its marker stays at its last known spot and fades out over this many seconds.");
        ShowTeammates = c.Bind("3 Tracking", "ShowTeammates", true, "Show teammates (always tracked).");
        ShareExploration = c.Bind("3 Tracking", "ShareTeammateExploration", true, "Rooms your teammates walk into count as explored for you too.");
        MimicTypes = c.Bind("3 Tracking", "MimicTypes", "MimicMonsterEntity", "Comma-separated monster class names to flag as mimics (purple diamond). Every monster type seen is written to the log once, so you can find the right name there.");
        MimicAlwaysVisible = c.Bind("3 Tracking", "MimicAlwaysVisible", false, "Show mimics anywhere on the level, ignoring the hearing range.");
        IgnoreTypes = c.Bind("3 Tracking", "IgnoreTypes", DefaultIgnore, "Comma-separated monster class names never shown (treasure dice, statues, player clones).");
        if (IgnoreTypes.Value == "WanderingDiceEntity,HorsemanMonsterEntity") IgnoreTypes.Value = DefaultIgnore; // 0.2.0 default
        else if (IgnoreTypes.Value.IndexOf("CursedPlayer", StringComparison.OrdinalIgnoreCase) < 0)
            Plugin.L?.LogInfo("Tip: add CursedPlayer to IgnoreTypes to keep player clones off the map.");
        IgnoreNames = c.Bind("3 Tracking", "IgnoreNames", "Idol,Statue,Treasure", "Monsters whose object name contains any of these words are never shown.");
        DebugLog = c.Bind("3 Tracking", "DebugLog", false, "Write room/monster tracking details to LogOutput.log every few seconds.");
    }

    internal static bool IsMimic(string typeName) => Mimics.Get(MimicTypes.Value).Matches(typeName, exact: true);

    internal static bool IsHiddenEvent(string eventName) => HiddenEvents.Get(HideDuringEvents.Value).Matches(eventName, exact: true);

    internal static bool IsIgnored(string typeName, string objectName)
        => IgnTypes.Get(IgnoreTypes.Value).Matches(typeName, exact: true)
        || IgnNames.Get(IgnoreNames.Value).Matches(objectName, exact: false);

    private sealed class KeyList
    {
        private string _raw;
        private string[] _items = Array.Empty<string>();

        internal KeyList Get(string raw)
        {
            raw ??= "";
            if (ReferenceEquals(raw, _raw)) return this;
            _raw = raw;
            var parts = new List<string>();
            foreach (var p in raw.Split(new[] { ',', ';', '|' }, StringSplitOptions.RemoveEmptyEntries))
            {
                var t = p.Trim();
                if (t.Length > 0) parts.Add(t);
            }
            _items = parts.ToArray();
            return this;
        }

        internal bool Matches(string value, bool exact)
        {
            if (string.IsNullOrEmpty(value)) return false;
            foreach (var k in _items)
            {
                if (exact ? string.Equals(k, value, StringComparison.OrdinalIgnoreCase)
                          : value.IndexOf(k, StringComparison.OrdinalIgnoreCase) >= 0)
                    return true;
            }
            return false;
        }
    }
}

using System;
using System.Collections.Generic;
using BepInEx.Configuration;

namespace InvokyrTreasureMap;

internal static class Cfg
{
    internal static ConfigEntry<bool> Enabled;
    internal static ConfigEntry<float> SightDistance;
    internal static ConfigEntry<bool> FromTeammates;
    internal static ConfigEntry<string> ItemTypes;
    internal static ConfigEntry<bool> ShowDiceBoxes;
    internal static ConfigEntry<bool> ShowViewCone;
    internal static ConfigEntry<bool> EdgePointers;
    internal static ConfigEntry<bool> DebugLog;

    private static string _itemsRaw;
    private static string[] _items = Array.Empty<string>();

    internal static void Bind(ConfigFile c)
    {
        Enabled = c.Bind("1 Treasure", "TreasurePings", true, "Ping treasure on the map once you have seen it. Markers stay where the treasure was last seen until it is picked up.");
        SightDistance = c.Bind("1 Treasure", "SightDistance", 25f, "How far away (metres) treasure can be spotted. It also has to be in view with nothing solid in the way.");
        FromTeammates = c.Bind("1 Treasure", "TeammateSightings", true, "Treasure in front of your teammates is pinged too.");
        ItemTypes = c.Bind("1 Treasure", "TreasureItemTypes", "ScoreTool,DiceTool", "Comma-separated item class names (or base class names) that count as treasure when lying on the floor. Every item type seen is written to the log once with its class chain. Leave empty to only track treasure dice.");
        ShowDiceBoxes = c.Bind("1 Treasure", "ShowDiceBoxes", true, "Ping unopened dice boxes too (marker disappears once opened).");

        ShowViewCone = c.Bind("2 Display", "ShowViewCone", true, "Draw your view cone on the map (camera field of view, as long as SightDistance).");
        EdgePointers = c.Bind("2 Display", "EdgePointers", false, "Show treasure outside the minimap as pointers on its edge. Off keeps the edge clear; the full map shows everything.");
        DebugLog = c.Bind("2 Display", "DebugLog", false, "Write treasure tracking details to LogOutput.log every few seconds.");
    }

    internal static bool IsTreasureItem(string typeName)
    {
        string raw = ItemTypes.Value ?? "";
        if (!ReferenceEquals(raw, _itemsRaw))
        {
            _itemsRaw = raw;
            var parts = new List<string>();
            foreach (var p in raw.Split(new[] { ',', ';', '|' }, StringSplitOptions.RemoveEmptyEntries))
                if (p.Trim().Length > 0) parts.Add(p.Trim());
            _items = parts.ToArray();
        }
        foreach (var k in _items)
            if (string.Equals(k, typeName, StringComparison.OrdinalIgnoreCase)) return true;
        return false;
    }
}

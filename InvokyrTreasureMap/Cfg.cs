using System;
using System.Collections.Generic;
using BepInEx.Configuration;

namespace InvokyrTreasureMap;

internal static class Cfg
{
    internal static ConfigEntry<bool> Enabled;
    internal static ConfigEntry<bool> FromTeammates;
    internal static ConfigEntry<string> ItemTypes;
    internal static ConfigEntry<bool> ShowDiceBoxes;
    internal static ConfigEntry<string> NotTreasureTypes;
    internal static ConfigEntry<bool> EdgePointers;
    internal static ConfigEntry<bool> DebugLog;

    private static readonly KeyList Items = new(), NotItems = new();

    internal static void Bind(ConfigFile c)
    {
        Enabled = c.Bind("1 Treasure", "TreasurePings", true, "Ping treasure on the map once you have seen it (it has to be in your view cone; Room Map's SightRange sets how far). Markers stay where the treasure was last seen until it is picked up.");
        FromTeammates = c.Bind("1 Treasure", "TeammateSightings", true, "Treasure in front of your teammates is pinged too.");
        ItemTypes = c.Bind("1 Treasure", "TreasureItemTypes", "ScoreTool,DiceTool", "Comma-separated item class names (or base class names) that count as treasure when lying on the floor. Every item type seen is written to the log once with its class chain. Leave empty to only track treasure dice.");
        NotTreasureTypes = c.Bind("1 Treasure", "NotTreasureTypes", "DicePlayCube", "Comma-separated item class names that never count as treasure, even if a base class is listed above (the board's play dice are a kind of DiceTool).");
        ShowDiceBoxes = c.Bind("1 Treasure", "ShowDiceBoxes", true, "Ping unopened dice boxes too (marker disappears once opened).");

        EdgePointers = c.Bind("2 Display", "EdgePointers", false, "Show treasure outside the minimap as pointers on its edge. Off keeps the edge clear; the full map shows everything.");
        DebugLog = c.Bind("2 Display", "DebugLog", false, "Write treasure tracking details to LogOutput.log every few seconds.");
    }

    internal static bool IsTreasureItem(string typeName) => Items.Get(ItemTypes.Value).Has(typeName);
    internal static bool IsNotTreasure(string typeName) => NotItems.Get(NotTreasureTypes.Value).Has(typeName);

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
                if (p.Trim().Length > 0) parts.Add(p.Trim());
            _items = parts.ToArray();
            return this;
        }

        internal bool Has(string name)
        {
            foreach (var k in _items)
                if (string.Equals(k, name, StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }
    }
}

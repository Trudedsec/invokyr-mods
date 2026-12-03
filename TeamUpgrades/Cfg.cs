using System.Collections.Generic;
using BepInEx.Configuration;

namespace TeamUpgrades;

internal static class Cfg
{
    // Section and key names of 1.0.0 are kept so existing config files carry over.
    internal static ConfigEntry<bool> Enabled;
    internal static ConfigEntry<int> ShareChance;
    internal static ConfigEntry<bool> ShareWithUnused;
    internal static ConfigEntry<bool> SyncOnLoad;

    internal static ConfigEntry<bool> SyncOnJoin;
    internal static ConfigEntry<int> JoinChance;

    internal static ConfigEntry<string> PanelKey;
    internal static ConfigEntry<bool> PanelOnlyActive;
    internal static ConfigEntry<bool> PanelUnlockCursor;

    private static ConfigFile _file;
    private static readonly Dictionary<string, ConfigEntry<bool>> Shared = new();

    internal static readonly string[] KnownUpgrades =
        { "up_health", "up_stamina", "up_speed", "up_inventory", "up_doublejump" };

    internal static void Bind(ConfigFile c)
    {
        _file = c;

        Enabled = c.Bind("General", "Enabled", true,
            "Upgrades bought by one player apply to the whole team. Only the host needs this mod.");
        ShareChance = c.Bind(new ConfigDefinition("General", "ShareChance"), 100,
            new ConfigDescription("Chance (0-100) that a purchase is shared with the team. When a roll fails, the next shared purchase of that upgrade catches the team up.",
                new AcceptableValueRange<int>(0, 100)));
        ShareWithUnused = c.Bind("General", "ShareWithUnusedCharacters", true,
            "true: shared upgrades go to all 8 characters, so anyone who joins later already has them. false: only characters someone is playing get them; others catch up when picked (see Late Join).");
        SyncOnLoad = c.Bind("General", "SyncOnLoad", true,
            "When a save is loaded, raise every character to the highest level any character has (shared upgrades only).");

        SyncOnJoin = c.Bind("Late Join", "SyncOnJoin", true,
            "When a player takes a character, raise that character to the team's highest level of every shared upgrade.");
        JoinChance = c.Bind(new ConfigDefinition("Late Join", "JoinSyncChance"), 100,
            new ConfigDescription("Chance (0-100) for each missing level to be granted on join.",
                new AcceptableValueRange<int>(0, 100)));

        PanelKey = c.Bind("Host Panel", "ToggleKey", "F8",
            "Key that opens the host's upgrade panel (Input System key name such as F8, Backquote, Insert).");
        PanelOnlyActive = c.Bind("Host Panel", "OnlyCharactersInUse", true,
            "true: the panel lists only characters someone is playing. false: all 8 characters.");
        PanelUnlockCursor = c.Bind("Host Panel", "UnlockCursor", true,
            "Free the mouse cursor while the panel is open.");

        foreach (var a in KnownUpgrades) SharedEntry(a);
    }

    internal static ConfigEntry<bool> SharedEntry(string alias)
    {
        if (string.IsNullOrEmpty(alias)) return null;
        if (!Shared.TryGetValue(alias, out var e))
        {
            e = _file.Bind("Shared", alias, true,
                "true: one purchase upgrades the whole team. false: this upgrade stays personal (vanilla).");
            Shared[alias] = e;
        }
        return e;
    }
}

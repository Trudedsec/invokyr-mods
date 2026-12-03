using System;
using Entities.Player;
using HarmonyLib;
using User;

namespace TeamUpgrades;

// These are server methods, so the patches only ever run on the host.

[HarmonyPatch(typeof(CharacterUpgradesManager), nameof(CharacterUpgradesManager.SrvAddUpgradeToPlayerCharacter))]
internal static class AddUpgradePatch
{
    private static void Postfix(CharacterUpgradesManager __instance, UserInstancesManager.EPlayerCharacter playerCharacter, int upgradeUID, bool __result)
    {
        if (!__result || Team.Busy) return;
        try { Team.OnBought(__instance, playerCharacter, upgradeUID); }
        catch (Exception e) { Plugin.L.LogError($"[TeamUpgrades] Share failed: {e}"); }
    }
}

[HarmonyPatch(typeof(CharacterUpgradesManager), nameof(CharacterUpgradesManager.SrvApplySave))]
internal static class ApplySavePatch
{
    private static void Postfix(CharacterUpgradesManager __instance)
    {
        if (!Cfg.Enabled.Value || !Cfg.SyncOnLoad.Value) return;
        try { Team.SyncTeam(__instance, "Save sync"); }
        catch (Exception e) { Plugin.L.LogError($"[TeamUpgrades] Save sync failed: {e}"); }
    }
}

[HarmonyPatch(typeof(CharacterUpgradesManager), nameof(CharacterUpgradesManager.SrvOnEntityLinkedToPlayerCharacter))]
internal static class JoinPatch
{
    private static void Postfix(CharacterUpgradesManager __instance, UserInstancesManager.EPlayerCharacter playerCharacter)
    {
        try { Team.SyncJoiner(__instance, playerCharacter); }
        catch (Exception e) { Plugin.L.LogError($"[TeamUpgrades] Join sync failed: {e}"); }
    }
}

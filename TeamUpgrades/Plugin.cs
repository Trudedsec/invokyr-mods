using BepInEx;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;
using Il2CppInterop.Runtime.Injection;
using UnityEngine;

namespace TeamUpgrades;

[BepInPlugin(Id, Name, Version)]
public sealed class Plugin : BasePlugin
{
    // Same id as 1.0.0 so the existing config file is reused.
    public const string Id = "invokyr.teamupgrades";
    public const string Name = "Team Upgrades";
    public const string Version = "2.0.0";

    internal static ManualLogSource L;

    public override void Load()
    {
        L = Log;
        Cfg.Bind(Config);
        new Harmony(Id).PatchAll(typeof(Plugin).Assembly);

        ClassInjector.RegisterTypeInIl2Cpp<HostPanel>();
        var go = new GameObject("TeamUpgradesHostPanel");
        Object.DontDestroyOnLoad(go);
        go.hideFlags = HideFlags.HideAndDontSave;
        go.AddComponent<HostPanel>();

        L.LogInfo($"[TeamUpgrades] {Version} loaded. Host: press {Cfg.PanelKey.Value} to manage the party's upgrades.");
    }
}

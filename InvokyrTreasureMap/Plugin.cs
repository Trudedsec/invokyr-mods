using BepInEx;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using Il2CppInterop.Runtime.Injection;
using InvokyrRoomMap;
using UnityEngine;

namespace InvokyrTreasureMap;

/// <summary>Addon for Invokyr Room Map: pings treasure on its map once someone has seen it.</summary>
[BepInPlugin(Guid, Name, Version)]
[BepInDependency(RoomMapApi.PluginGuid, "0.2.0")] // RoomMapApi first shipped in Room Map 0.2.0
public class Plugin : BasePlugin
{
    public const string Guid = "local.invokyr.treasuremap";
    public const string Name = "Invokyr Treasure Map";
    public const string Version = "0.1.0";

    internal static ManualLogSource L;

    public override void Load()
    {
        L = Log;
        Cfg.Bind(Config);
        ClassInjector.RegisterTypeInIl2Cpp<TreasureController>();
        var go = new GameObject("InvokyrTreasureMap");
        Object.DontDestroyOnLoad(go);
        go.hideFlags = HideFlags.HideAndDontSave;
        go.AddComponent<TreasureController>();
        L.LogInfo($"{Name} v{Version} loaded (Room Map addon).");
    }
}

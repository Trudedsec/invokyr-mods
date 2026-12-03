using BepInEx;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using Il2CppInterop.Runtime.Injection;
using UnityEngine;

namespace InvokyrRoomMap;

[BepInPlugin(Guid, Name, Version)]
public class Plugin : BasePlugin
{
    public const string Guid = "local.invokyr.roommap";
    public const string Name = "Invokyr Room Map";
    public const string Version = "0.1.0";

    internal static ManualLogSource L;

    public override void Load()
    {
        L = Log;
        Cfg.Bind(Config);
        ClassInjector.RegisterTypeInIl2Cpp<MapController>();
        var go = new GameObject("InvokyrRoomMap");
        Object.DontDestroyOnLoad(go);
        go.hideFlags = HideFlags.HideAndDontSave;
        go.AddComponent<MapController>();
        L.LogInfo($"{Name} v{Version} loaded. Hold {Cfg.BigMapKey.Value} for the full map.");
    }
}

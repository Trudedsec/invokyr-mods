using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace InvokyrRoomMap;

internal static class Hotkey
{
    internal static bool Held(string name) => Resolve(name, true);
    internal static bool Pressed(string name) => Resolve(name, false);

    private static bool Resolve(string name, bool held)
    {
        if (string.IsNullOrWhiteSpace(name)) return false;
        name = name.Trim();
        try
        {
            var kb = Keyboard.current;
            if (kb != null && Enum.TryParse(name, true, out Key key))
            {
                var ctl = kb[key];
                if (ctl == null) return false;
                return held ? ctl.isPressed : ctl.wasPressedThisFrame;
            }
        }
        catch { }
        try
        {
            if (Enum.TryParse(name, true, out KeyCode kc))
                return held ? Input.GetKey(kc) : Input.GetKeyDown(kc);
        }
        catch { }
        return false;
    }
}

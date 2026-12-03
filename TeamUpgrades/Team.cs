using System;
using System.Collections.Generic;
using System.Linq;
using Entities.Player;
using Mirror;
using UnityEngine;
using User;
using EChar = User.UserInstancesManager.EPlayerCharacter;

namespace TeamUpgrades;

/// <summary>
/// All upgrade changes go through the game's own server methods on the host. The game keeps
/// each character's upgrades in Mirror SyncLists, so clients receive every change without the mod.
/// </summary>
internal static class Team
{
    internal static readonly EChar[] Characters =
    {
        EChar.Red, EChar.Specs, EChar.Tank, EChar.Ziggy,
        EChar.Carl, EChar.Bobby, EChar.Susan, EChar.Lily,
    };

    private const int LevelCap = 64; // safety bound for add loops

    /// <summary>True while the mod itself changes upgrades, so its own adds are not re-shared.</summary>
    internal static bool Busy { get; private set; }

    private static readonly System.Random Rng = new();

    internal static bool IsHost
    {
        get { try { return NetworkServer.active; } catch { return false; } }
    }

    internal static CharacterUpgradesManager Manager
    {
        get
        {
            try
            {
                var m = CharacterUpgradesManager.Instance;
                return m != null && !m.WasCollected ? m : null;
            }
            catch { return null; }
        }
    }

    internal static List<CharacterUpgrade> Upgrades(CharacterUpgradesManager m)
    {
        var result = new List<CharacterUpgrade>();
        var src = m?._upgrades;
        if (src == null) return result;
        for (int i = 0; i < src.Count; i++)
        {
            var u = src[i];
            if (u != null) result.Add(u);
        }
        return result;
    }

    internal static string Alias(CharacterUpgrade u)
    {
        try { return u?.Alias; } catch { return null; }
    }

    internal static int MaxLevel(CharacterUpgrade u)
    {
        try { int v = u.MaxLevel; return v > 0 ? v : LevelCap; } catch { return LevelCap; }
    }

    internal static bool IsShared(CharacterUpgrade u)
    {
        var e = Cfg.SharedEntry(Alias(u));
        return e == null || e.Value;
    }

    internal static int Level(CharacterUpgradesManager m, EChar c, int uid)
    {
        try { return m.GetUpgradeLevel(c, uid); } catch { return 0; }
    }

    internal static bool Roll(int chance) => chance >= 100 || (chance > 0 && Rng.Next(100) < chance);

    /// <summary>Characters someone is playing right now (host sees every player entity).</summary>
    internal static Dictionary<EChar, string> ActiveCharacters()
    {
        var d = new Dictionary<EChar, string>();
        try
        {
            foreach (var p in UnityEngine.Object.FindObjectsOfType<PlayerEntity>())
            {
                if (p == null || p.WasCollected) continue;
                EChar c;
                try { c = p.PlayerCharacter; } catch { continue; }
                if (c == EChar.None) continue;
                string nick = null;
                try { nick = p.PlayerNick; } catch { }
                d[c] = string.IsNullOrEmpty(nick) ? "?" : nick;
            }
        }
        catch { }
        return d;
    }

    /// <summary>Characters that receive shared upgrades.</summary>
    private static IEnumerable<EChar> ShareTargets()
    {
        if (Cfg.ShareWithUnused.Value) return Characters;
        var active = ActiveCharacters();
        return Characters.Where(active.ContainsKey);
    }

    /// <summary>Runs an action that changes upgrades without triggering sharing.</summary>
    internal static void Guarded(string what, Action action)
    {
        if (Busy) return;
        Busy = true;
        try { action(); }
        catch (Exception e) { Plugin.L.LogError($"[TeamUpgrades] {what} failed: {e}"); }
        finally { Busy = false; }
    }

    /// <summary>Adds levels until the character reaches target (or the game refuses). Caller holds the guard.</summary>
    private static int RaiseTo(CharacterUpgradesManager m, EChar c, int uid, int target)
    {
        int added = 0;
        for (int i = 0; i < LevelCap && Level(m, c, uid) < target; i++)
        {
            if (!m.SrvAddUpgradeToPlayerCharacter(c, uid)) break;
            added++;
        }
        return added;
    }

    // ---------- Automatic sharing ----------

    /// <summary>A player bought a level: bring the rest of the team up to the buyer's level.</summary>
    internal static void OnBought(CharacterUpgradesManager m, EChar buyer, int uid)
    {
        if (Busy || !Cfg.Enabled.Value) return;
        m.TryGetCharacterUpgradeByUID(uid, out var up);
        if (up != null && !IsShared(up)) return;

        int level = Level(m, buyer, uid);
        string name = Alias(up) ?? uid.ToString();
        if (!Roll(Cfg.ShareChance.Value))
        {
            Plugin.L.LogInfo($"[TeamUpgrades] {buyer} bought {name} level {level}; share roll failed ({Cfg.ShareChance.Value}%).");
            return;
        }

        Guarded($"Sharing {name}", () =>
        {
            int n = 0;
            foreach (var c in ShareTargets())
                if (c != buyer) n += RaiseTo(m, c, uid, level);
            Plugin.L.LogInfo($"[TeamUpgrades] {buyer} bought {name} level {level}; shared {n} level(s) with the team.");
        });
    }

    /// <summary>Raise every share target to the team's highest level of every shared upgrade.</summary>
    internal static void SyncTeam(CharacterUpgradesManager m, string reason, bool sharedOnly = true)
    {
        Guarded("Team sync", () =>
        {
            var targets = ShareTargets().ToList();
            foreach (var up in Upgrades(m))
            {
                if (sharedOnly && !IsShared(up)) continue;
                int uid = up.UID;
                int top = Characters.Max(c => Level(m, c, uid));
                if (top <= 0) continue;
                int n = 0;
                foreach (var c in targets) n += RaiseTo(m, c, uid, top);
                if (n > 0) Plugin.L.LogInfo($"[TeamUpgrades] {reason}: {Alias(up)} -> level {top} ({n} level(s) added).");
            }
        });
    }

    /// <summary>A player took a character: catch it up to the rest of the team.</summary>
    internal static void SyncJoiner(CharacterUpgradesManager m, EChar who)
    {
        if (!Cfg.Enabled.Value || !Cfg.SyncOnJoin.Value || who == EChar.None) return;
        Guarded("Join sync", () =>
        {
            foreach (var up in Upgrades(m))
            {
                if (!IsShared(up)) continue;
                int uid = up.UID;
                int top = Characters.Where(c => c != who).Max(c => Level(m, c, uid));
                int have = Level(m, who, uid);
                int granted = 0;
                for (int lvl = have; lvl < top; lvl++)
                {
                    if (!Roll(Cfg.JoinChance.Value)) continue;
                    if (!m.SrvAddUpgradeToPlayerCharacter(who, uid)) break;
                    granted++;
                }
                if (granted > 0) Plugin.L.LogInfo($"[TeamUpgrades] Join sync: {who} +{granted} {Alias(up)} (team level {top}).");
            }
        });
    }

    // ---------- Host panel actions ----------

    /// <summary>Set one character's level of one upgrade. Lowering rebuilds the character's upgrades.</summary>
    internal static void SetLevel(CharacterUpgradesManager m, EChar c, CharacterUpgrade up, int target)
    {
        int uid = up.UID;
        target = Mathf.Clamp(target, 0, MaxLevel(up));
        int cur = Level(m, c, uid);
        if (target == cur) return;
        Guarded($"Set {Alias(up)} for {c}", () =>
        {
            if (target > cur) RaiseTo(m, c, uid, target);
            else Rebuild(m, c, new Dictionary<int, int> { [uid] = target });
            Plugin.L.LogInfo($"[TeamUpgrades] Host set {c} {Alias(up)}: {cur} -> {Level(m, c, uid)}.");
        });
    }

    /// <summary>Set the same upgrade on several characters at once.</summary>
    internal static void SetLevelAll(CharacterUpgradesManager m, IEnumerable<EChar> chars, CharacterUpgrade up, int delta)
    {
        foreach (var c in chars.ToList())
            SetLevel(m, c, up, Level(m, c, up.UID) + delta);
    }

    internal static void MaxCharacter(CharacterUpgradesManager m, EChar c)
    {
        Guarded($"Max {c}", () =>
        {
            foreach (var up in Upgrades(m)) RaiseTo(m, c, up.UID, MaxLevel(up));
            Plugin.L.LogInfo($"[TeamUpgrades] Host maxed all upgrades for {c}.");
        });
    }

    internal static void ClearCharacter(CharacterUpgradesManager m, EChar c)
    {
        Guarded($"Clear {c}", () =>
        {
            m.SrvClearPlayerCharacterUpgrades(c);
            Plugin.L.LogInfo($"[TeamUpgrades] Host cleared all upgrades for {c}.");
        });
    }

    /// <summary>
    /// The game has no "remove one level" call, so lowering a level clears the character's
    /// upgrades and adds back every level they should keep.
    /// </summary>
    private static void Rebuild(CharacterUpgradesManager m, EChar c, Dictionary<int, int> overrides)
    {
        var keep = new List<(int uid, int level)>();
        foreach (var up in Upgrades(m))
        {
            int uid = up.UID;
            int lvl = overrides.TryGetValue(uid, out var o) ? o : Level(m, c, uid);
            if (lvl > 0) keep.Add((uid, lvl));
        }
        m.SrvClearPlayerCharacterUpgrades(c);
        foreach (var (uid, lvl) in keep) RaiseTo(m, c, uid, lvl);
    }
}

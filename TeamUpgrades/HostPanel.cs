using System;
using System.Collections.Generic;
using System.Linq;
using Entities.Player;
using UnityEngine;
using EChar = User.UserInstancesManager.EPlayerCharacter;

namespace TeamUpgrades;

/// <summary>Host-only panel: a characters x upgrades grid with buttons to change levels.</summary>
public class HostPanel : MonoBehaviour
{
    public HostPanel(IntPtr ptr) : base(ptr) { }

    private bool _open;
    private CursorLockMode _prevLock;
    private bool _prevVisible;

    private Dictionary<EChar, string> _active = new();
    private float _nextRefresh;
    private float _nextErrorLog;
    private string _status = "";
    private float _statusUntil;

    private GUIStyle _title, _center, _left, _small;

    private const float HeadH = 40f, Row = 28f, NameW = 180f, CellW = 118f, ActW = 128f, Pad = 12f, Btn = 26f;

    private void Update()
    {
        try
        {
            if (Hotkey.Pressed(Cfg.PanelKey.Value)) Toggle();
            if (!_open) return;

            if (!Team.IsHost || Team.Manager == null) { SetOpen(false); return; }
            if (Time.unscaledTime >= _nextRefresh)
            {
                _nextRefresh = Time.unscaledTime + 0.5f;
                _active = Team.ActiveCharacters();
            }
            KeepCursorFree();
        }
        catch (Exception e) { LogThrottled(e); }
    }

    private void Toggle()
    {
        if (!_open && !Team.IsHost)
        {
            Plugin.L.LogInfo("[TeamUpgrades] The upgrade panel is for the host only.");
            return;
        }
        if (!_open && Team.Manager == null)
        {
            Plugin.L.LogInfo("[TeamUpgrades] No upgrades are loaded yet (join or host a run first).");
            return;
        }
        SetOpen(!_open);
    }

    private void SetOpen(bool open)
    {
        if (open == _open) return;
        _open = open;
        if (open)
        {
            _prevLock = Cursor.lockState;
            _prevVisible = Cursor.visible;
            _active = Team.ActiveCharacters();
            KeepCursorFree();
        }
        else if (Cfg.PanelUnlockCursor.Value)
        {
            Cursor.lockState = _prevLock;
            Cursor.visible = _prevVisible;
        }
    }

    private void KeepCursorFree()
    {
        if (!Cfg.PanelUnlockCursor.Value) return;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    private void OnGUI()
    {
        if (!_open) return;
        try { Draw(); }
        catch (Exception e) { LogThrottled(e); }
    }

    private void EnsureStyles()
    {
        if (_title != null) return;
        _title = Text(18, TextAnchor.MiddleLeft, bold: true);
        _center = Text(14, TextAnchor.MiddleCenter);
        _left = Text(14, TextAnchor.MiddleLeft);
        _small = Text(12, TextAnchor.MiddleLeft, wrap: true);
    }

    // The GUIStyle copy constructor is stripped from this game, so styles are built from scratch.
    private static GUIStyle Text(int size, TextAnchor anchor, bool bold = false, bool wrap = false)
    {
        var s = new GUIStyle { fontSize = size, alignment = anchor, wordWrap = wrap, clipping = TextClipping.Clip };
        if (bold) s.fontStyle = FontStyle.Bold;
        s.normal.textColor = Color.white;
        return s;
    }

    private void Draw()
    {
        var m = Team.Manager;
        if (m == null) return;
        EnsureStyles();
        KeepCursorFree();

        var ups = Team.Upgrades(m);
        var chars = Cfg.PanelOnlyActive.Value
            ? Team.Characters.Where(_active.ContainsKey).ToList()
            : Team.Characters.ToList();

        float w = Pad * 2 + NameW + CellW * ups.Count + ActW;
        float h = Pad * 2 + 34 + HeadH + Row * (chars.Count + 1) + 10 + Row * 2 + 40;
        float x = Mathf.Round((Screen.width - w) / 2f), y = Mathf.Round((Screen.height - h) / 2f);

        GUI.Box(new Rect(x, y, w, h), GUIContent.none);
        GUI.Box(new Rect(x, y, w, h), GUIContent.none); // twice for a darker backdrop

        float cx = x + Pad, cy = y + Pad;
        GUI.Label(new Rect(cx, cy, w - 140, 30), "Team Upgrades — host panel", _title);
        if (GUI.Button(new Rect(x + w - Pad - 90, cy + 2, 90, Btn), $"Close ({Cfg.PanelKey.Value})")) SetOpen(false);
        cy += 34;

        // Header: upgrade names. Click one to switch it between shared and personal.
        GUI.Label(new Rect(cx, cy, NameW, HeadH), "Character  (click an upgrade to share it or not)", _small);
        for (int i = 0; i < ups.Count; i++)
        {
            var up = ups[i];
            bool shared = Team.IsShared(up);
            var r = new Rect(cx + NameW + CellW * i + 2, cy + 1, CellW - 4, HeadH - 2);
            if (GUI.Button(r, $"{Pretty(Team.Alias(up))}\n{(shared ? "shared" : "personal")}"))
            {
                var e = Cfg.SharedEntry(Team.Alias(up));
                if (e != null) { e.Value = !e.Value; Flash($"{Pretty(Team.Alias(up))} is now {(e.Value ? "shared" : "personal")}."); }
            }
        }
        cy += HeadH + 2;

        if (chars.Count == 0)
        {
            GUI.Label(new Rect(cx, cy, w - Pad * 2, Row), "No characters in use. Switch 'Show' to all characters to edit any of them.", _left);
            cy += Row;
        }

        // One row per character.
        foreach (var c in chars)
        {
            string who = _active.TryGetValue(c, out var nick) ? $"{c}  ({nick})" : $"{c}";
            GUI.Label(new Rect(cx, cy, NameW, Row), who, _left);
            for (int i = 0; i < ups.Count; i++)
            {
                var up = ups[i];
                int lvl = Team.Level(m, c, up.UID), max = Team.MaxLevel(up);
                float bx = cx + NameW + CellW * i;
                if (GUI.Button(new Rect(bx + 4, cy + 1, Btn, Btn), "−")) Team.SetLevel(m, c, up, lvl - 1);
                GUI.Label(new Rect(bx + 4 + Btn, cy, CellW - 8 - Btn * 2, Row), $"{lvl}/{max}", _center);
                if (GUI.Button(new Rect(bx + CellW - 4 - Btn, cy + 1, Btn, Btn), "+")) Team.SetLevel(m, c, up, lvl + 1);
            }
            float ax = cx + NameW + CellW * ups.Count;
            if (GUI.Button(new Rect(ax + 4, cy + 1, 56, Btn), "Max")) { Team.MaxCharacter(m, c); Flash($"{c}: all upgrades maxed."); }
            if (GUI.Button(new Rect(ax + 64, cy + 1, 60, Btn), "Clear")) { Team.ClearCharacter(m, c); Flash($"{c}: all upgrades removed."); }
            cy += Row;
        }

        // Row that changes every listed character at once.
        if (chars.Count > 1)
        {
            GUI.Label(new Rect(cx, cy, NameW, Row), "Everyone listed", _left);
            for (int i = 0; i < ups.Count; i++)
            {
                var up = ups[i];
                float bx = cx + NameW + CellW * i;
                if (GUI.Button(new Rect(bx + 4, cy + 1, Btn, Btn), "−")) Team.SetLevelAll(m, chars, up, -1);
                GUI.Label(new Rect(bx + 4 + Btn, cy, CellW - 8 - Btn * 2, Row), "all", _center);
                if (GUI.Button(new Rect(bx + CellW - 4 - Btn, cy + 1, Btn, Btn), "+")) Team.SetLevelAll(m, chars, up, +1);
            }
            cy += Row;
        }
        cy += 10;

        // Footer: global switches and actions.
        float fx = cx;
        if (GUI.Button(new Rect(fx, cy, 150, Btn), $"Sharing: {(Cfg.Enabled.Value ? "ON" : "OFF")}"))
            Cfg.Enabled.Value = !Cfg.Enabled.Value;
        fx += 156;
        if (GUI.Button(new Rect(fx, cy, 150, Btn), $"Join sync: {(Cfg.SyncOnJoin.Value ? "ON" : "OFF")}"))
            Cfg.SyncOnJoin.Value = !Cfg.SyncOnJoin.Value;
        fx += 156;
        if (GUI.Button(new Rect(fx, cy, 190, Btn), $"Show: {(Cfg.PanelOnlyActive.Value ? "characters in use" : "all characters")}"))
            Cfg.PanelOnlyActive.Value = !Cfg.PanelOnlyActive.Value;
        fx += 196;
        if (GUI.Button(new Rect(fx, cy, 190, Btn), "Sync team to highest"))
        {
            Team.SyncTeam(m, "Host sync", sharedOnly: false);
            Flash("Every character raised to the team's highest level.");
        }
        cy += Row + 4;

        string info = Time.unscaledTime < _statusUntil
            ? _status
            : $"Share chance {Cfg.ShareChance.Value}% · join chance {Cfg.JoinChance.Value}% · changes reach every player and are saved with the run.";
        GUI.Label(new Rect(cx, cy, w - Pad * 2, 36), info, _small);
    }

    private void Flash(string msg)
    {
        _status = msg;
        _statusUntil = Time.unscaledTime + 4f;
    }

    private static string Pretty(string alias)
    {
        if (string.IsNullOrEmpty(alias)) return "?";
        string s = alias.StartsWith("up_") ? alias.Substring(3) : alias;
        return s switch
        {
            "health" => "Health",
            "stamina" => "Stamina",
            "speed" => "Speed",
            "inventory" => "Inventory",
            "doublejump" => "Double jump",
            _ => char.ToUpperInvariant(s[0]) + s.Substring(1).Replace('_', ' '),
        };
    }

    private void LogThrottled(Exception e)
    {
        if (Time.unscaledTime < _nextErrorLog) return;
        _nextErrorLog = Time.unscaledTime + 5f;
        Plugin.L.LogError($"[TeamUpgrades] Panel: {e}");
    }
}

using System;
using System.Collections.Generic;
using _200_Dev.Entities;
using _200_Dev.UI.StartMenu;
using Entities.Player;
using InvokyrRoomMap;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace InvokyrTreasureMap;

/// <summary>
/// Runs the treasure sight checks every frame (also while the map is hidden, so treasure you walk
/// past is still remembered) and hands the markers to Room Map through RoomMapApi.
/// </summary>
public class TreasureController : MonoBehaviour
{
    public TreasureController(IntPtr ptr) : base(ptr) { }

    private static readonly TreasureTracker Tracker = new();
    private static readonly List<PlayerEntity> Mates = new();
    private static bool _active;

    private int _sceneHandle = int.MinValue;
    private float _nextMates, _nextErrorLog;

    private void Awake()
    {
        RoomMapApi.RegisterMarkerSource(Plugin.Guid, Fill);
    }

    private static void Fill(List<MapMarker> into)
    {
        if (_active) Tracker.Fill(into);
    }

    private void Update()
    {
        try
        {
            Tick();
        }
        catch (Exception e)
        {
            if (Time.unscaledTime >= _nextErrorLog)
            {
                _nextErrorLog = Time.unscaledTime + 5f;
                Plugin.L.LogError(e);
            }
        }
    }

    private void Tick()
    {
        DetectSceneChange();

        PlayerEntity me = null;
        try { me = EntityManager.Me; } catch { }
        _active = me != null && InGameplay();
        if (!_active) return;

        if (Time.unscaledTime >= _nextMates)
        {
            _nextMates = Time.unscaledTime + 1f;
            RefreshMates(me);
        }
        Mates.RemoveAll(p => !Alive(p));

        Tracker.Update(me, Mates);
    }

    private static void RefreshMates(PlayerEntity me)
    {
        Mates.Clear();
        IntPtr mePtr = me.Pointer;
        try
        {
            foreach (var p in FindObjectsOfType<PlayerEntity>())
                if (Alive(p) && p.Pointer != mePtr) Mates.Add(p);
        }
        catch { }
    }

    private void DetectSceneChange()
    {
        int h;
        try { h = SceneManager.GetActiveScene().handle; } catch { return; }
        if (h == _sceneHandle) return;
        if (_sceneHandle != int.MinValue)
        {
            Tracker.Clear();
            Mates.Clear();
        }
        _sceneHandle = h;
    }

    private static bool InGameplay()
    {
        try { if (MenuManager.IsInMainMenu) return false; } catch { }
        return true;
    }

    private static bool Alive(UnityEngine.Object o)
    {
        try { return o != null && !o.WasCollected; } catch { return false; }
    }
}

using System;
using _200_Dev.Entities;
using _200_Dev.UI.StartMenu;
using Entities.Player;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace InvokyrRoomMap;

public class MapController : MonoBehaviour
{
    public MapController(IntPtr ptr) : base(ptr) { }

    private readonly LevelMap _map = new();
    private readonly Tracker _tracker = new();

    private GameObject _canvasGo;
    private MapPanel _mini, _big;

    private int _sceneHandle = int.MinValue;
    private float _nextLevelCheck;
    private int _lastMyRoom = -1;
    private float _nextErrorLog;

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

        RoomMapApi.MapVisible = false;
        if (!InGameplay() || me == null)
        {
            HideAll();
            return;
        }

        float now = Time.unscaledTime;
        if (now >= _nextLevelCheck)
        {
            _nextLevelCheck = now + 2f;
            if (_map.RefreshIfChanged()) _lastMyRoom = -1;
        }
        if (!_map.Ready)
        {
            HideAll();
            return;
        }

        EnsureUi();

        Vector3 mePos = me.transform.position;
        float yaw = CameraYaw(me);

        int myRoom = _map.RoomAt(mePos, me);
        if (myRoom >= 0) _lastMyRoom = myRoom;
        else myRoom = _lastMyRoom;
        _map.MarkExplored(myRoom);
        _map.SetCurrent(myRoom);
        _map.StepScan(myRoom, 1500);

        bool sprinting = false;
        try { sprinting = me.LocomotionController != null && me.LocomotionController.IsRunning; } catch { }
        int range = sprinting ? Cfg.SprintRooms.Value : Cfg.WalkRooms.Value;

        _tracker.Update(_map, me, myRoom, range);
        _map.UpdateTexture();

        // zoom keys
        if (Hotkey.Pressed(Cfg.ZoomInKey.Value)) Cfg.MiniZoom.Value = Mathf.Clamp(Cfg.MiniZoom.Value * 1.2f, 1.5f, 25f);
        if (Hotkey.Pressed(Cfg.ZoomOutKey.Value)) Cfg.MiniZoom.Value = Mathf.Clamp(Cfg.MiniZoom.Value / 1.2f, 1.5f, 25f);

        float opacity = Cfg.Opacity.Value;
        bool big = Hotkey.Held(Cfg.BigMapKey.Value);
        if (!big && !Cfg.MiniEnabled.Value)
        {
            _mini.SetVisible(false);
            _big.SetVisible(false);
            return;
        }
        RoomMapApi.MapVisible = true;
        var addons = RoomMapApi.Collect();

        if (big)
        {
            _mini.SetVisible(false);
            _big.SetVisible(true);

            float size = Mathf.Min(Screen.height * 0.82f, Screen.width * 0.9f);
            _big.Layout(new Vector2(Screen.width * 0.5f, Screen.height * 0.5f), size, opacity);

            // fit everything explored/known, always including yourself
            var r = _map.KnownRect;
            float x0 = Mathf.Min(r.xMin, mePos.x - 5f), x1 = Mathf.Max(r.xMax, mePos.x + 5f);
            float z0 = Mathf.Min(r.yMin, mePos.z - 5f), z1 = Mathf.Max(r.yMax, mePos.z + 5f);
            float extent = Mathf.Max(x1 - x0, z1 - z0) + 6f;
            float scale = Mathf.Clamp((size - 20f) / extent, 0.75f, 20f);
            var centre = new Vector2((x0 + x1) * 0.5f, (z0 + z1) * 0.5f);
            _big.Draw(_map, centre, 0f, scale, mePos, yaw, _tracker.Markers, addons, isMini: false);
        }
        else
        {
            _big.SetVisible(false);
            if (!Cfg.MiniEnabled.Value)
            {
                _mini.SetVisible(false);
                return;
            }
            _mini.SetVisible(true);
            float size = Mathf.Clamp(Cfg.MiniSize.Value, 120f, 700f);
            const float margin = 14f;
            _mini.Layout(new Vector2(Screen.width - margin - size * 0.5f, Screen.height - margin - size * 0.5f), size, opacity);
            float rot = Cfg.RotateWithPlayer.Value ? yaw : 0f;
            _mini.Draw(_map, new Vector2(mePos.x, mePos.z), rot, Cfg.MiniZoom.Value, mePos, yaw, _tracker.Markers, addons, isMini: true);
        }
    }

    private static float CameraYaw(PlayerEntity me)
    {
        Vector3 f;
        var cam = Camera.main;
        if (cam != null) f = cam.transform.forward;
        else f = me.transform.forward;
        if (f.x * f.x + f.z * f.z < 1e-6f) return 0f;
        return Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg;
    }

    private void DetectSceneChange()
    {
        int h;
        try { h = SceneManager.GetActiveScene().handle; } catch { return; }
        if (h == _sceneHandle) return;
        if (_sceneHandle != int.MinValue)
        {
            _map.Clear();
            _tracker.Clear();
            _lastMyRoom = -1;
            _nextLevelCheck = 0f;
        }
        _sceneHandle = h;
    }

    private static bool InGameplay()
    {
        try { if (MenuManager.IsInMainMenu) return false; } catch { }
        try
        {
            var mm = MenuManager.Instance;
            if (mm != null && mm.PauseMenusHandler != null && mm.PauseMenusHandler.IsPaused) return false;
        }
        catch { }
        return true;
    }

    private void EnsureUi()
    {
        if (_canvasGo != null) return;
        _canvasGo = new GameObject("InvokyrRoomMapCanvas");
        DontDestroyOnLoad(_canvasGo);
        _canvasGo.hideFlags = HideFlags.HideAndDontSave;
        var canvas = _canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 500;
        _mini = new MapPanel(_canvasGo.transform, "Minimap");
        _big = new MapPanel(_canvasGo.transform, "FullMap");
        _mini.SetVisible(false);
        _big.SetVisible(false);
    }

    private void HideAll()
    {
        _mini?.SetVisible(false);
        _big?.SetVisible(false);
    }
}

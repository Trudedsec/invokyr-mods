using System;
using _200_Dev.Entities;
using _200_Dev.UI.StartMenu;
using Entities.Player;
using UnityEngine;
using UnityEngine.InputSystem;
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

    // board events that hide the map (find-your-way-back objectives)
    private float _nextEventCheck;
    private bool _eventHidesMap;
    private string _lastEvent = "";

    // minimap layout editor
    private bool _editing, _dragging;
    private Vector2 _dragOffset;
    private Vector2? _editCentre;
    private CursorLockMode _prevLock;
    private bool _prevVisible;
    private GUIStyle _hintStyle;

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
        if (me == null || InMainMenu() || (Paused() && !_editing) || EventHidesMap())
        {
            StopEditing();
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
        Vision.Update(me, mePos);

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

        if (Hotkey.Pressed(Cfg.LayoutKey.Value)) { if (_editing) StopEditing(); else StartEditing(); }
        if (_editing) EditLayout();

        float opacity = Cfg.Opacity.Value;
        bool big = Hotkey.Held(Cfg.BigMapKey.Value) && !_editing;
        if (!big && !Cfg.MiniEnabled.Value && !_editing)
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
            _mini.SetVisible(true);
            float size = MiniSize();
            _mini.Layout(MiniCentre(size), size, _editing ? 1f : opacity, _editing);
            float rot = Cfg.RotateWithPlayer.Value ? yaw : 0f;
            _mini.Draw(_map, new Vector2(mePos.x, mePos.z), rot, Cfg.MiniZoom.Value, mePos, yaw, _tracker.Markers, addons, isMini: true);
        }
    }

    // ---------- minimap placement ----------

    private static float MiniSize() => Mathf.Clamp(Cfg.MiniSize.Value, 120f, 700f);

    private Vector2 MiniCentre(float size)
    {
        Vector2 c;
        if (_editCentre.HasValue) c = _editCentre.Value;
        else if (Cfg.MiniX.Value < 0f || Cfg.MiniY.Value < 0f)
        {
            const float margin = 14f;
            c = new Vector2(Screen.width - margin - size * 0.5f, Screen.height - margin - size * 0.5f);
        }
        else c = new Vector2(Cfg.MiniX.Value * Screen.width, Cfg.MiniY.Value * Screen.height);
        return ClampOnScreen(c, size);
    }

    private static Vector2 ClampOnScreen(Vector2 c, float size)
    {
        float h = size * 0.5f;
        return new Vector2(Mathf.Clamp(c.x, h, Mathf.Max(h, Screen.width - h)), Mathf.Clamp(c.y, h, Mathf.Max(h, Screen.height - h)));
    }

    private void StartEditing()
    {
        _editing = true;
        _dragging = false;
        _editCentre = null;
        _prevLock = Cursor.lockState;
        _prevVisible = Cursor.visible;
        Plugin.L.LogInfo("Minimap layout: drag to move, scroll to resize, Backspace to reset, " + Cfg.LayoutKey.Value + " to save.");
    }

    private void StopEditing()
    {
        if (!_editing) return;
        _editing = false;
        _dragging = false;
        if (_editCentre.HasValue && Screen.width > 0 && Screen.height > 0)
        {
            Cfg.MiniX.Value = _editCentre.Value.x / Screen.width;
            Cfg.MiniY.Value = _editCentre.Value.y / Screen.height;
        }
        _editCentre = null;
        Cursor.lockState = _prevLock;
        Cursor.visible = _prevVisible;
    }

    private void EditLayout()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        if (Hotkey.Pressed("Backspace"))
        {
            Cfg.MiniX.Value = -1f;
            Cfg.MiniY.Value = -1f;
            Cfg.MiniSize.Value = 260f;
            _editCentre = null;
            _dragging = false;
            return;
        }

        if (!ReadMouse(out var mouse, out bool down, out bool held, out float scroll)) return;
        float size = MiniSize();
        var centre = MiniCentre(size);

        if (scroll != 0f)
        {
            Cfg.MiniSize.Value = Mathf.Clamp(size * (scroll > 0f ? 1.08f : 1f / 1.08f), 120f, 700f);
            _editCentre = centre;
        }
        if (down && _mini != null && _mini.ScreenRect.Contains(mouse))
        {
            _dragging = true;
            _dragOffset = centre - mouse;
        }
        if (_dragging && held) _editCentre = ClampOnScreen(mouse + _dragOffset, MiniSize());
        else _dragging = false;
    }

    private static bool ReadMouse(out Vector2 pos, out bool down, out bool held, out float scroll)
    {
        pos = default; down = held = false; scroll = 0f;
        try
        {
            var m = Mouse.current;
            if (m != null)
            {
                pos = m.position.ReadValue();
                down = m.leftButton.wasPressedThisFrame;
                held = m.leftButton.isPressed;
                scroll = m.scroll.ReadValue().y;
                return true;
            }
        }
        catch { }
        try
        {
            pos = Input.mousePosition;
            down = Input.GetMouseButtonDown(0);
            held = Input.GetMouseButton(0);
            scroll = Input.mouseScrollDelta.y;
            return true;
        }
        catch { return false; }
    }

    private void OnGUI()
    {
        if (!_editing) return;
        try
        {
            Cursor.lockState = CursorLockMode.None; // the game re-locks it every frame
            Cursor.visible = true;
            if (_hintStyle == null)
            {
                _hintStyle = new GUIStyle { fontSize = 16, alignment = TextAnchor.MiddleCenter };
                _hintStyle.normal.textColor = Color.white;
            }
            const float w = 560f, h = 34f;
            var r = new Rect((Screen.width - w) * 0.5f, 40f, w, h);
            GUI.Box(r, GUIContent.none);
            GUI.Box(r, GUIContent.none); // twice for a darker backdrop
            GUI.Label(r,
                $"Minimap: drag to move · scroll to resize · Backspace to reset · {Cfg.LayoutKey.Value} to save", _hintStyle);
        }
        catch { }
    }

    // ---------- board events ----------

    private bool EventHidesMap()
    {
        float now = Time.unscaledTime;
        if (now < _nextEventCheck) return _eventHidesMap;
        _nextEventCheck = now + 0.5f;

        string name = "";
        var objective = GameEventData.EGameEventObjectiveType.None;
        try
        {
            var gem = GameEventManager.Instance;
            if (gem != null)
            {
                var ev = gem.CurrentGameEventData;
                if (ev != null)
                {
                    try { name = ev.GetIl2CppType().Name; } catch { }
                    objective = gem.CurrentGameEventObjectiveType;
                }
            }
        }
        catch { }

        bool hide = (Cfg.HideOnWayOut.Value && objective == GameEventData.EGameEventObjectiveType.WayOut)
                    || (name.Length > 0 && Cfg.IsHiddenEvent(name));
        string key = name + "|" + objective;
        if (key != _lastEvent)
        {
            _lastEvent = key;
            if (name.Length > 0) Plugin.L.LogInfo($"Board event: {name} (objective {objective}){(hide ? "  - map hidden" : "")}");
        }
        _eventHidesMap = hide;
        return hide;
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
            Vision.Clear();
            _lastMyRoom = -1;
            _nextLevelCheck = 0f;
        }
        _sceneHandle = h;
    }

    private static bool InMainMenu()
    {
        try { return MenuManager.IsInMainMenu; } catch { return false; }
    }

    private static bool Paused()
    {
        try
        {
            var mm = MenuManager.Instance;
            return mm != null && mm.PauseMenusHandler != null && mm.PauseMenusHandler.IsPaused;
        }
        catch { return false; }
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

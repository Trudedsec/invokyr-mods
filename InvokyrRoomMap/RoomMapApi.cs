using System;
using System.Collections.Generic;
using UnityEngine;

namespace InvokyrRoomMap;

/// <summary>Where an addon marker is drawn relative to RoomMap's own markers.</summary>
public enum MarkerLayer
{
    /// <summary>Under enemies, teammates and you (for areas, cones, loot).</summary>
    BelowUnits,
    /// <summary>On top of everything.</summary>
    AboveUnits,
}

/// <summary>A marker an addon wants drawn on the minimap and full map.</summary>
public sealed class MapMarker
{
    /// <summary>World position. Only X and Z are used.</summary>
    public Vector3 Position;
    public Sprite Sprite;
    public Color Color = Color.white;

    /// <summary>Size in screen pixels. Used when <see cref="SizeMetres"/> is zero.</summary>
    public Vector2 SizePixels = new(12f, 12f);
    /// <summary>Size in world metres, so the marker scales with zoom (e.g. a view cone). Zero = use pixels.</summary>
    public Vector2 SizeMetres;
    /// <summary>Which point of the sprite sits on <see cref="Position"/>. (0.5, 0.5) = centre.</summary>
    public Vector2 Pivot = new(0.5f, 0.5f);

    /// <summary>If true the sprite's "up" points along <see cref="Yaw"/>. If false it stays upright on screen.</summary>
    public bool Rotate;
    /// <summary>World heading in degrees, clockwise from +Z (same as a transform's eulerAngles.y).</summary>
    public float Yaw;

    /// <summary>0..1 while a "found it" ring expands out of the marker; negative = no ring.</summary>
    public float Ping = -1f;
    /// <summary>When off the minimap, show a pointer at the edge instead of hiding the marker.</summary>
    public bool EdgePointer;

    public bool ShowOnMinimap = true;
    public bool ShowOnFullMap = true;
    public MarkerLayer Layer = MarkerLayer.BelowUnits;
}

/// <summary>
/// Extension point for addon plugins. Register a source once (e.g. in your plugin's Load); RoomMap calls
/// it every frame while a map is shown and draws the markers it adds. Add
/// <c>[BepInDependency(RoomMapApi.PluginGuid, "0.3.0")]</c> to your plugin so it loads after RoomMap
/// (markers since 0.2.0, the vision calls since 0.3.0).
/// </summary>
public static class RoomMapApi
{
    public const string PluginGuid = Plugin.Guid;

    private sealed class Source
    {
        public string Id;
        public Action<List<MapMarker>> Fill;
        public float NextErrorLog;
    }

    private static readonly List<Source> Sources = new();
    private static readonly List<MapMarker> Collected = new();

    /// <summary>
    /// Adds (or replaces, if the id is already registered) a marker source. <paramref name="fill"/> gets an
    /// empty list each frame and adds the markers to draw. Reusing MapMarker objects between frames is fine.
    /// </summary>
    public static void RegisterMarkerSource(string id, Action<List<MapMarker>> fill)
    {
        if (string.IsNullOrEmpty(id) || fill == null) throw new ArgumentException("id and fill are required");
        UnregisterMarkerSource(id);
        Sources.Add(new Source { Id = id, Fill = fill });
        Plugin.L?.LogInfo($"Addon marker source registered: {id}");
    }

    public static void UnregisterMarkerSource(string id) => Sources.RemoveAll(s => s.Id == id);

    /// <summary>True while the corner minimap or the full map is on screen.</summary>
    public static bool MapVisible { get; internal set; }

    // ---------- vision (0.3.0) ----------

    /// <summary>How far the local player can see, in metres (the SightRange setting).</summary>
    public static float SightRange => Vision.Range;

    /// <summary>
    /// True if the point is in the local player's view cone: within SightRange and the camera's field of
    /// view, on the same floor, and not behind a wall. This is the cone drawn on the map.
    /// </summary>
    public static bool InSight(Vector3 worldPoint) => Vision.InSight(worldPoint);

    /// <summary>True if no wall stands between the two points. Colliders under the two roots are skipped.</summary>
    public static bool LineOfSight(Vector3 from, Vector3 to, Transform ignoreFrom = null, Transform ignoreTo = null)
        => Vision.LineOfSight(from, to, ignoreFrom, ignoreTo);

    /// <summary>True if the collider counts as a wall for sight (tall, wide, solid; not furniture, loose objects or characters).</summary>
    public static bool IsWall(Collider collider) => Vision.IsWall(collider, null);

    internal static List<MapMarker> Collect()
    {
        Collected.Clear();
        var scratch = new List<MapMarker>();
        foreach (var s in Sources)
        {
            scratch.Clear();
            try
            {
                s.Fill(scratch);
                foreach (var m in scratch) if (m != null && m.Sprite != null) Collected.Add(m);
            }
            catch (Exception e)
            {
                if (Time.unscaledTime >= s.NextErrorLog)
                {
                    s.NextErrorLog = Time.unscaledTime + 5f;
                    Plugin.L.LogError($"Addon marker source '{s.Id}' failed: {e}");
                }
            }
        }
        return Collected;
    }
}

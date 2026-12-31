// ScriptableObject that holds ALL maps
using GameZero;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "AllInstanceMaps", menuName = "GameZero/All Instance Maps")]
public class AllInstanceMapsData : ScriptableObject
{
    [Header("World Map (Default)")]
    [Tooltip("This is used when instanceId = 0 or no matching map found")]
    public Texture defaultWorldMap;
    public float defaultWorldSize = 30000f;

    [Header("World Map Alignment")]
    public Vector2 defaultWorldMapOffset;
    public float defaultWorldMapScale = 1f;
    public float defaultWorldMapScaleZ = 1f;
    public MapEntry.MapAxisMode defaultWorldMapAxisMode = MapEntry.MapAxisMode.XZ;
    public bool defaultWorldMapInvertVertical = false;

    [Header("Dungeon Maps")]
    public List<MapEntry> dungeonMaps = new List<MapEntry>();

    [Header("Arena Maps")]
    public List<MapEntry> arenaMaps = new List<MapEntry>();

    [Header("Other World Maps")]
    public List<MapEntry> worldMaps = new List<MapEntry>();

    // Combines all maps for lookup
    public List<MapEntry> GetAllMaps()
    {
        List<MapEntry> allMaps = new List<MapEntry>();
        allMaps.AddRange(dungeonMaps);
        allMaps.AddRange(arenaMaps);
        allMaps.AddRange(worldMaps);
        return allMaps;
    }

    public List<MapEntry> GetDungeonMaps()
    {
        return dungeonMaps;
    }

    public List<MapEntry> GetArenaMaps()
    {
        return arenaMaps;
    }

    public List<MapEntry> GetWorldMaps()
    {
        return worldMaps;
    }
}
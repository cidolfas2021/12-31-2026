using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
using Mirror;
using uMMORPG;
using System.Globalization;

namespace GameZero
{
    public enum MapCategory
    {
        World,
        Dungeon,
        Arena
    }

    [System.Serializable]
    public class MapEntry
    {
        public int instanceId;
        public MapCategory category = MapCategory.World;
        public Texture mapTexture;
        public float worldSize = 1000f;
        public float worldSizeZ = 1000f;
        public string mapName = "Instance Map";

        [Header("Map Alignment")]
        public Vector2 mapOffset;
        public Vector2 worldCenter;
        public float mapScale = 1f;
        public float mapScaleZ = 1f;

        public enum MapAxisMode
        {
            XZ,
            XY,
            ZX
        }

        public MapAxisMode axisMode = MapAxisMode.XZ;
        public bool invertVertical;
    }

    public class UIWorldMap : MonoBehaviour
    {
        const float WORLD_SIZE = 30000f;
        const float WORLD_HALF = WORLD_SIZE * 0.5f;
        const float MARKER_TIMEOUT = 1.5f;
        const float MONSTER_MARKER_TIMEOUT = 0.75f;

        private float currentPlotterScaleZ = 1f;
        private float currentWorldSizeZ = WORLD_SIZE;
        private float currentWorldHalfZ = WORLD_HALF;
        private Vector2 currentWorldCenter = Vector2.zero;

        public static UIWorldMap localInstance;

        private Vector2 currentPlotterOffset = Vector2.zero;
        private float currentPlotterScale = 1f;
        private MapEntry.MapAxisMode currentMapAxisMode = MapEntry.MapAxisMode.XZ;
        private bool currentInvertVertical = false;

        [Header("UI")]
        public KeyCode hotKey = KeyCode.M; // 'E' is already used for rotating
        [SerializeField] private GameObject panel;
        [SerializeField] private Text locationText;
        [SerializeField] private Text zoomLevelText;
        [SerializeField] private Text mapNameText;
        [SerializeField] private Text mapCategoryText;

        [Header("Map")]
        [SerializeField] private RawImage mapImage;
        [SerializeField] private RectTransform markerLayer;

        [Header("Instance Maps")]
        [SerializeField] private AllInstanceMapsData allMapsData;

        [Header("Scrollbars")]
        [SerializeField] private Scrollbar horizontalScrollbar;
        [SerializeField] private Scrollbar verticalScrollbar;

        [Header("Zoom")]
        [SerializeField] private float minZoom = 1f;
        [SerializeField] private float maxZoom = 10f;
        [SerializeField] private float zoomSpeed = 1.2f;

        [Header("Marker Scale Multipliers")]
        [SerializeField] private float arenaMarkerScale = 2f;
        [SerializeField] private float dungeonMarkerScale = 2f;
        [SerializeField] private float worldMarkerScale = 1f;

        [Header("Prefabs")]
        [SerializeField] private Image playerMarkerPrefab;
        [SerializeField] private Image partyMarkerPrefab;
        [SerializeField] private Image npcMarkerPrefab;
        [SerializeField] private Image arenaMasterMarkerPrefab;
        [SerializeField] private Image auctionMarkerPrefab;
        [SerializeField] private Image mailMarkerPrefab;
        [SerializeField] private Image armorMarkerPrefab;
        [SerializeField] private Image weaponMarkerPrefab;
        [SerializeField] private Image accessoryMarkerPrefab;
        [SerializeField] private Image questVendorPrefab;
        [SerializeField] private Image enchanterPrefab;
        [SerializeField] private Image transmogPrefab;
        [SerializeField] private Image townKingPrefab;
        [SerializeField] private Image barberPrefab;
        [SerializeField] private Image mountVendorPrefab;
        [SerializeField] private Image enemyMarkerPrefab;
        [SerializeField] private Image bossMarkerPrefab;

        [Header("UI")]
        [SerializeField] private RectTransform mapRect;
        [SerializeField] private Text hoverPositionText;

        [Header("Zoom/Pan")]
        [SerializeField] private float zoom = 1f;

        [Header("Optimization")]
        [Tooltip("How often to refresh markers (seconds). Lower = more responsive but more CPU")]
        [SerializeField] private float markerRefreshInterval = 0.5f;

        [Tooltip("Only update hover coordinates when mouse actually moves")]
        [SerializeField] private bool smartHoverUpdate = true;

        private Vector2 mapLocalMousePos;
        private Vector3 lastMousePosition;
        float currentZoom = 1f;
        float refreshTimer;

        private int currentInstanceId = 0;
        private MapCategory currentMapCategory = MapCategory.World;
        private float currentWorldSize = WORLD_SIZE;
        private float currentWorldHalf = WORLD_HALF;

        readonly Dictionary<string, (GameObject obj, float time)> activeMarkers = new();

        // ✅ CACHE player reference instead of looking it up every frame
        private Player cachedLocalPlayer;
        private float playerCacheTimer = 0f;
        private const float PLAYER_CACHE_REFRESH = 1f;

        void Awake()
        {
            localInstance = this;
        }

        void OnEnable()
        {
            ClearAllMarkers();
            UpdateCurrentMap();
            ResetMap();
            cachedLocalPlayer = Player.localPlayer;
        }

        void Update()
        {
            // ✅ ALWAYS allow map toggle
            if (Input.GetKeyDown(hotKey) && !UIUtils.AnyInputActive())
            {
                panel.SetActive(!panel.activeSelf);

                if (panel.activeSelf)
                {
                    CheckInstanceChange();
                    UpdateCurrentMap();
                    ResetMap();
                    RequestMarkers();
                }
            }

            // ⛔ Everything below only runs when map is open
            if (!gameObject.activeInHierarchy || !panel.activeSelf)
                return;

            if (!NetworkClient.active)
                return;
            // ✅ CACHE player lookup - only refresh every second
            playerCacheTimer += Time.deltaTime;
            if (playerCacheTimer > PLAYER_CACHE_REFRESH || cachedLocalPlayer == null)
            {
                playerCacheTimer = 0f;
                cachedLocalPlayer = Player.localPlayer;
            }

            if (cachedLocalPlayer == null)
                return;

            CheckInstanceChange();

            // ✅ ONLY update hover if mouse actually moved and map is open
            if (panel.activeSelf)
            {
                if (!smartHoverUpdate || Vector3.Distance(Input.mousePosition, lastMousePosition) > 1f)
                {
                    UpdateHoverCoordinates();
                    lastMousePosition = Input.mousePosition;
                }
            }

            

            

            HandleZoomInput();
            UpdateMapPanFromScrollbars();

            // ✅ Use cached player
            Vector3 pos = cachedLocalPlayer.transform.position;
            locationText.text = $"X: {pos.x:F0} Z: {pos.z:F0}";

            refreshTimer += Time.deltaTime;
            if (refreshTimer >= markerRefreshInterval)
            {
                refreshTimer = 0f;
                RequestMarkers();
            }
        }

        void LateUpdate()
        {
            // ✅ Pool this list to avoid allocations
            if (activeMarkers.Count == 0)
                return;

            var keysToRemove = new List<string>(4); // Pre-allocate small capacity
            foreach (var kvp in activeMarkers)
                if (kvp.Value.obj == null)
                    keysToRemove.Add(kvp.Key);

            if (keysToRemove.Count > 0)
            {
                foreach (var k in keysToRemove)
                    activeMarkers.Remove(k);
            }
        }

        void CheckInstanceChange()
        {
            if (cachedLocalPlayer == null)
                return;

            InstanceId currentInstance = FindObjectOfType<InstanceId>();
            int newInstanceId = currentInstance != null ? currentInstance.instanceId : 0;

            if (newInstanceId != currentInstanceId)
            {
                currentInstanceId = newInstanceId;
                if (panel.activeSelf)
                {
                    UpdateCurrentMap();
                    ClearAllMarkers();
                }
            }
        }

        void UpdateCurrentMap()
        {
            if (allMapsData == null)
            {
                SetDefaultWorldMap();
                return;
            }

            MapEntry mapEntry = allMapsData.GetAllMaps().Find(m => m.instanceId == currentInstanceId);

            if (mapEntry != null && mapEntry.mapTexture != null)
            {
                mapImage.texture = mapEntry.mapTexture;
                currentWorldSize = mapEntry.worldSize;
                currentWorldHalf = currentWorldSize * 0.5f;
                currentWorldSizeZ = mapEntry.worldSizeZ;
                currentWorldHalfZ = currentWorldSizeZ * 0.5f;

                if (mapEntry.category != MapCategory.World)
                {
                    Instance currentInstance = FindObjectOfType<Instance>();
                    if (currentInstance != null)
                    {
                        currentWorldCenter = new Vector2(currentInstance.bounds.center.x, currentInstance.bounds.center.z);
                    }
                    else
                    {
                        currentWorldCenter = mapEntry.worldCenter;
                    }
                }
                else
                {
                    currentWorldCenter = mapEntry.worldCenter;
                }

                currentMapCategory = mapEntry.category;
                ApplyMapAlignment(mapEntry);
            }
            else
            {
                SetDefaultWorldMap();
            }
        }

        void SetDefaultWorldMap()
        {
            if (allMapsData != null && allMapsData.defaultWorldMap != null)
            {
                mapImage.texture = allMapsData.defaultWorldMap;
                currentWorldSize = allMapsData.defaultWorldSize;
                currentWorldHalf = currentWorldSize * 0.5f;
                currentWorldHalfZ = currentWorldHalf;
                currentPlotterOffset = allMapsData.defaultWorldMapOffset;
                currentPlotterScale = allMapsData.defaultWorldMapScale;
                currentPlotterScaleZ = allMapsData.defaultWorldMapScaleZ;
                currentMapAxisMode = allMapsData.defaultWorldMapAxisMode;
                currentInvertVertical = allMapsData.defaultWorldMapInvertVertical;

                markerLayer.anchoredPosition = currentPlotterOffset;
                markerLayer.localScale = Vector3.one * currentPlotterScale;

                if (mapImage != null)
                {
                    mapImage.rectTransform.localScale = Vector3.one;
                }
            }
            else
            {
                currentWorldSize = WORLD_SIZE;
                currentWorldHalf = WORLD_SIZE * 0.5f;
                currentWorldHalfZ = WORLD_HALF;
                currentPlotterScale = 1f;
                currentPlotterScaleZ = 1f;
            }

            currentMapCategory = MapCategory.World;

            if (mapNameText != null)
                mapNameText.text = "World Map";
            if (mapCategoryText != null)
                mapCategoryText.text = "[WORLD]";
        }

        void ResetMap()
        {
            currentZoom = 1f;

            if (mapImage != null)
                mapImage.rectTransform.localScale = Vector3.one * currentPlotterScale;

            if (horizontalScrollbar != null)
                horizontalScrollbar.value = 0.5f;

            if (verticalScrollbar != null)
                verticalScrollbar.value = 0.5f;

            UpdateMapPanFromScrollbars();

            if (zoomLevelText != null)
                zoomLevelText.text = "Zoom: 100%";
        }

        void RequestMarkers()
        {
            if (cachedLocalPlayer != null && cachedLocalPlayer.bs != null)
                cachedLocalPlayer.bs.CmdRequestMarkers();
        }

        private bool isUpdatingMarkers = false;

        public void UpdateMarkers(List<MarkerData> markers)
        {
            if (markerLayer == null || isUpdatingMarkers || markers == null)
                return;

            isUpdatingMarkers = true;

            // ✅ OPTIMIZE: Don't destroy and recreate all markers, update existing ones
            // Clear old markers
            foreach (Transform child in markerLayer)
            {
                Destroy(child.gameObject);
            }

            activeMarkers.Clear();

            float now = Time.time;
            float categoryScaleMultiplier = GetCategoryScaleMultiplier();

            foreach (var data in markers)
            {
                string key = data.entityId > 0
                    ? ((data.markerType == 30 || data.markerType == 31) ? $"mob_{data.entityId}" : $"entity_{data.entityId}")
                    : data.staticId > 0
                        ? $"npc_{data.staticId}"
                        : null;

                if (key == null)
                    continue;

                Image prefab = GetMarkerPrefab(data);
                if (prefab == null)
                    continue;

                Image marker = Instantiate(prefab, markerLayer);
                marker.name = key;

                var scale = marker.gameObject.AddComponent<MarkerScale>();
                scale.baseScale = GetScale(data.markerType) * categoryScaleMultiplier;

                RectTransform rt = marker.GetComponent<RectTransform>();
                Vector2 markerPos = WorldToMap(data.position);
                rt.anchoredPosition = markerPos;

                float inverseScale = 1f / currentZoom;
                float minScale = 0.025f;
                float clampedScale = Mathf.Max(inverseScale, minScale);
                rt.localScale = Vector3.one * clampedScale * scale.baseScale;

                activeMarkers[key] = (marker.gameObject, now);
            }

            isUpdatingMarkers = false;
        }

        float GetCategoryScaleMultiplier()
        {
            switch (currentMapCategory)
            {
                case MapCategory.Arena:
                    return arenaMarkerScale;
                case MapCategory.Dungeon:
                    return dungeonMarkerScale;
                case MapCategory.World:
                default:
                    return worldMarkerScale;
            }
        }

        Image GetMarkerPrefab(MarkerData data) => data.markerType switch
        {
            0 => playerMarkerPrefab,
            1 => partyMarkerPrefab,
            10 => npcMarkerPrefab,
            11 => questVendorPrefab,
            19 => townKingPrefab,
            17 => armorMarkerPrefab,
            18 => weaponMarkerPrefab,
            20 => accessoryMarkerPrefab,
            12 => auctionMarkerPrefab,
            13 => transmogPrefab,
            16 => enchanterPrefab,
            21 => mountVendorPrefab,
            14 => mailMarkerPrefab,
            25 => barberPrefab,
            15 => arenaMasterMarkerPrefab,
            30 => enemyMarkerPrefab,
            31 => bossMarkerPrefab,
            _ => null
        };

        void ClearAllMarkers()
        {
            foreach (var kvp in activeMarkers)
                if (kvp.Value.obj != null)
                    Destroy(kvp.Value.obj);

            activeMarkers.Clear();
        }

        Vector2 WorldToMap(Vector3 pos)
        {
            float u = 0f;
            float v = 0f;

            switch (currentMapAxisMode)
            {
                case MapEntry.MapAxisMode.XZ:
                    u = pos.x;
                    v = pos.z;
                    break;
                case MapEntry.MapAxisMode.XY:
                    u = pos.x;
                    v = pos.y;
                    break;
                case MapEntry.MapAxisMode.ZX:
                    u = pos.z;
                    v = pos.x;
                    break;
            }

            u -= currentWorldCenter.x;
            v -= currentWorldCenter.y;

            float nx = Mathf.InverseLerp(-currentWorldHalf, currentWorldHalf, u);
            float ny = Mathf.InverseLerp(-currentWorldHalfZ, currentWorldHalfZ, v);

            if (currentInvertVertical)
                ny = 1f - ny;

            Rect r = mapImage.rectTransform.rect;

            float mapX = (nx - 0.5f) * r.width;
            float mapY = (ny - 0.5f) * r.height * currentPlotterScaleZ;

            return new Vector2(mapX, mapY);
        }

        float GetScale(int type) => type switch
        {
            31 => 3.5f,
            19 or 15 => 3f,
            10 or 11 or 12 or 13 or 14 or 16 or 21 or 22 => 2.5f,
            30 => 1.5f,
            _ => 1f
        };

        void OnDisable() => ClearAllMarkers();

        void HandleZoomInput()
        {
            float zoomDelta = 0f;

            if (Input.mouseScrollDelta.y > 0)
                zoomDelta = zoomSpeed;
            else if (Input.mouseScrollDelta.y < 0)
                zoomDelta = 1f / zoomSpeed;

            if (Input.GetMouseButtonDown(0))
                zoomDelta = zoomSpeed;
            if (Input.GetMouseButtonDown(1))
                zoomDelta = 1f / zoomSpeed;

            if (zoomDelta == 0f)
                return;

            float oldZoom = currentZoom;
            currentZoom = Mathf.Clamp(currentZoom * zoomDelta, minZoom, maxZoom);

            if (Mathf.Approximately(oldZoom, currentZoom))
                return;

            RectTransform mapRT = mapImage.rectTransform;
            RectTransform viewRT = (RectTransform)mapRT.parent;

            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                viewRT, Input.mousePosition, null, out Vector2 mouseLocal
            );

            Vector2 mapLocalBefore = mapRT.anchoredPosition;
            Vector2 mouseMapPos = mouseLocal - mapLocalBefore;

            mapRT.localScale = Vector3.one * currentZoom;
            mapRT.anchoredPosition = ClampMapPosition(mapLocalBefore - mouseMapPos * (currentZoom / oldZoom - 1f));

            suppressScrollbarPanThisFrame = true;
            SyncScrollbarsToMap();

            zoomLevelText.text = $"Zoom: {(currentZoom * 100f):F0}%";

            UpdateMarkersScale();
        }

        private bool suppressScrollbarPanThisFrame = false;

        Vector2 ClampMapPosition(Vector2 pos)
        {
            RectTransform mapRT = mapImage.rectTransform;
            RectTransform viewRT = (RectTransform)mapRT.parent;

            float halfWidth = viewRT.rect.width * 0.5f;
            float halfHeight = viewRT.rect.height * 0.5f;

            float mapHalfWidth = mapRT.rect.width * 0.5f * currentZoom;
            float mapHalfHeight = mapRT.rect.height * 0.5f * currentZoom;

            float clampedX = Mathf.Clamp(pos.x, -mapHalfWidth + halfWidth, mapHalfWidth - halfWidth);
            float clampedY = Mathf.Clamp(pos.y, -mapHalfHeight + halfHeight, mapHalfHeight - halfHeight);

            return new Vector2(clampedX, clampedY);
        }

        void SyncScrollbarsToMap()
        {
            RectTransform mapRT = mapImage.rectTransform;
            RectTransform viewRT = (RectTransform)mapRT.parent;

            float maxX = Mathf.Max(0, (mapRT.rect.width * currentZoom - viewRT.rect.width) * 0.5f);
            float maxY = Mathf.Max(0, (mapRT.rect.height * currentZoom - viewRT.rect.height) * 0.5f);

            if (Mathf.Approximately(maxX, 0f))
                horizontalScrollbar.value = 0.5f;
            else
                horizontalScrollbar.value = Mathf.InverseLerp(maxX, -maxX, mapRT.anchoredPosition.x);

            if (Mathf.Approximately(maxY, 0f))
                verticalScrollbar.value = 0.5f;
            else
                verticalScrollbar.value = Mathf.InverseLerp(maxY, -maxY, mapRT.anchoredPosition.y);
        }

        void UpdateMapPanFromScrollbars()
        {
            if (suppressScrollbarPanThisFrame)
            {
                suppressScrollbarPanThisFrame = false;
                return;
            }

            RectTransform rt = mapImage.rectTransform;
            RectTransform view = (RectTransform)rt.parent;

            float maxX = Mathf.Max(0, (rt.rect.width * currentZoom - view.rect.width) * 0.5f);
            float maxY = Mathf.Max(0, (rt.rect.height * currentZoom - view.rect.height) * 0.5f);

            float x = Mathf.Lerp(maxX, -maxX, horizontalScrollbar.value);
            float y = Mathf.Lerp(maxY, -maxY, verticalScrollbar.value);

            rt.anchoredPosition = new Vector2(x, y);
        }

        void UpdateHoverCoordinates()
        {
            if (mapImage == null || hoverPositionText == null)
                return;

            RectTransform mapRT = mapImage.rectTransform;
            RectTransform viewRT = mapRT.parent as RectTransform;

            Vector2 localPointInView;
            bool isOverView = RectTransformUtility.ScreenPointToLocalPointInRectangle(
                viewRT, Input.mousePosition, null, out localPointInView
            );

            if (!isOverView || !viewRT.rect.Contains(localPointInView))
            {
                hoverPositionText.text = "---";
                return;
            }

            Vector2 localPointInMap;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                mapRT, Input.mousePosition, null, out localPointInMap
            );

            Rect mapRect = mapRT.rect;

            Vector2 pivotOffset = new Vector2(
                mapRect.width * (mapRT.pivot.x - 0.5f),
                mapRect.height * (mapRT.pivot.y - 0.5f)
            );

            Vector2 centerBasedPoint = localPointInMap - pivotOffset;

            float halfWidth = mapRect.width * 0.5f;
            float halfHeight = mapRect.height * 0.5f;

            float u = (centerBasedPoint.x + halfWidth) / mapRect.width;
            float v = (centerBasedPoint.y + halfHeight) / mapRect.height;

            if (u < 0f || u > 1f || v < 0f || v > 1f)
            {
                hoverPositionText.text = "---";
                return;
            }

            float worldX = Mathf.Lerp(-currentWorldHalf, currentWorldHalf, u) + currentWorldCenter.x;
            float worldZ = Mathf.Lerp(-currentWorldHalfZ, currentWorldHalfZ, v) + currentWorldCenter.y;

            hoverPositionText.text = $"X: {worldX:F0} Z: {worldZ:F0}";
        }

        void UpdateMarkersScale()
        {
            float inverseScale = 1f / currentZoom;
            float minScale = 0.025f;
            float clampedScale = Mathf.Max(inverseScale, minScale);

            foreach (var kvp in activeMarkers)
            {
                if (kvp.Value.obj == null)
                    continue;

                MarkerScale scale = kvp.Value.obj.GetComponent<MarkerScale>();
                if (scale != null)
                    kvp.Value.obj.transform.localScale = Vector3.one * clampedScale * scale.baseScale;
            }
        }

        public Vector3 GetHoverWorldPosition()
        {
            Vector2 mapSize = mapRect.rect.size;
            float worldX = (mapLocalMousePos.x / mapSize.x) * (ServerEntityTracker.singleton?.GetMarkersForPlayer(null).Count ?? 1);
            float worldZ = (mapLocalMousePos.y / mapSize.y) * (ServerEntityTracker.singleton?.GetMarkersForPlayer(null).Count ?? 1);

            return new Vector3(Mathf.Clamp(worldX, -currentWorldHalf, currentWorldHalf), 0f,
                Mathf.Clamp(worldZ, -currentWorldHalf, currentWorldHalf));
        }

        public void PortPlayerToStartZone()
        {
            if (NetworkClient.localPlayer == null)
                return;

            battlescripts battleScripts = NetworkClient.localPlayer.GetComponent<battlescripts>();
            if (battleScripts != null)
                battleScripts.CmdPortPlayerToRaceStart();
        }

        public string GetCurrentMapInfo()
        {
            return $"Instance ID: {currentInstanceId} | Category: {currentMapCategory} | Size: {currentWorldSize} | Z Scale: {currentPlotterScaleZ}";
        }

        private void ApplyMapAlignment(MapEntry mapEntry)
        {
            currentPlotterOffset = mapEntry.mapOffset;
            currentPlotterScale = mapEntry.mapScale;
            currentPlotterScaleZ = mapEntry.mapScaleZ;
            currentMapAxisMode = mapEntry.axisMode;
            currentInvertVertical = mapEntry.invertVertical;

            markerLayer.anchoredPosition = currentPlotterOffset;
            markerLayer.localScale = Vector3.one * currentPlotterScale;

            if (mapImage != null)
            {
                mapImage.rectTransform.localScale = Vector3.one;
            }

            if (mapNameText != null)
                mapNameText.text = mapEntry.mapName;
            if (mapCategoryText != null)
                mapCategoryText.text = $"[{mapEntry.category.ToString().ToUpper()}]";
        }
    }

    public class MarkerScale : MonoBehaviour
    {
        public float baseScale = 1f;
    }
}
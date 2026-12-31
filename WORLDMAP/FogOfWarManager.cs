using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
using Mirror;
using uMMORPG;

namespace GameZero
{
    public class FogOfWarManager : MonoBehaviour
    {
        const float WORLD_SIZE = 30000f;
        const float WORLD_HALF = WORLD_SIZE * 0.5f;

        [Header("Fog Settings")]
        [SerializeField] private RawImage fogOverlay;
        [SerializeField] private RectTransform mapRect;

        [Header("Fog Colors")]
        [SerializeField] private Color unexploredColor = new Color(0, 0, 0, 1f); // Black - never seen
        [SerializeField] private Color exploredColor = new Color(0, 0, 0, 0.5f); // Gray - seen but not visible
        [SerializeField] private Color visibleColor = new Color(0, 0, 0, 0f); // Clear - currently visible

        [Header("Visibility Configuration")]
        [Tooltip("Current vision radius around player (in world units)")]
        [SerializeField] private float visionRadius = 2000f;

        [Tooltip("Exploration radius - how far you reveal permanently")]
        [SerializeField] private float explorationRadius = 1500f;

        [Tooltip("Softness of vision edge (0 = hard, 1 = very soft)")]
        [SerializeField, Range(0f, 1f)] private float visionSoftness = 0.4f;

        [Tooltip("How often to update fog (seconds)")]
        [SerializeField] private float updateInterval = 0.1f;

        [Header("Grid Configuration")]
        [Tooltip("Size of each fog cell in world units")]
        [SerializeField] private float cellSize = 500f;

        [Header("Visual")]
        [SerializeField] private int textureResolution = 512;

        private Texture2D fogTexture;
        private HashSet<Vector2Int> exploredCells = new HashSet<Vector2Int>();
        private int gridWidth;
        private int gridHeight;
        private float lastUpdateTime;
        private Vector3 lastPlayerPosition;
        private bool isDirty = true;

        void Awake()
        {
            // Calculate grid dimensions
            gridWidth = Mathf.CeilToInt(WORLD_SIZE / cellSize);
            gridHeight = Mathf.CeilToInt(WORLD_SIZE / cellSize);

            // Create fog texture
            fogTexture = new Texture2D(textureResolution, textureResolution, TextureFormat.RGBA32, false);
            fogTexture.filterMode = FilterMode.Bilinear;
            fogTexture.wrapMode = TextureWrapMode.Clamp;

            if (fogOverlay)
            {
                fogOverlay.texture = fogTexture;
                fogOverlay.raycastTarget = false;

                // Match map size if reference provided
                if (mapRect)
                {
                    RectTransform fogRect = fogOverlay.GetComponent<RectTransform>();
                    fogRect.anchorMin = mapRect.anchorMin;
                    fogRect.anchorMax = mapRect.anchorMax;
                    fogRect.offsetMin = mapRect.offsetMin;
                    fogRect.offsetMax = mapRect.offsetMax;
                }
            }

            // Initialize with full fog
            InitializeFog();
        }

        void InitializeFog()
        {
            Color[] pixels = new Color[textureResolution * textureResolution];
            for (int i = 0; i < pixels.Length; i++)
            {
                pixels[i] = unexploredColor;
            }
            fogTexture.SetPixels(pixels);
            fogTexture.Apply();
        }

        void Update()
        {
            Player player = Player.localPlayer;
            if (!player) return;

            Vector3 playerPos = player.transform.position;

            // Update exploration periodically
            if (Time.time >= lastUpdateTime + updateInterval)
            {
                UpdateExploration(playerPos);
                lastUpdateTime = Time.time;
            }

            // Update fog if player moved or cells changed
            if (isDirty || Vector3.Distance(playerPos, lastPlayerPosition) > 50f)
            {
                UpdateFog(playerPos);
                lastPlayerPosition = playerPos;
                isDirty = false;
            }
        }

        void UpdateExploration(Vector3 playerPos)
        {
            // Get player's grid cell
            Vector2Int playerCell = WorldToGridCell(playerPos);

            // Calculate exploration radius in grid cells
            int cellRadius = Mathf.CeilToInt(explorationRadius / cellSize);

            bool hasNewCells = false;

            // Reveal cells in exploration radius (permanent)
            for (int x = -cellRadius; x <= cellRadius; x++)
            {
                for (int y = -cellRadius; y <= cellRadius; y++)
                {
                    Vector2Int cell = new Vector2Int(playerCell.x + x, playerCell.y + y);

                    // Check if within circular radius
                    Vector3 cellWorldPos = GridCellToWorld(cell);
                    float distance = Vector3.Distance(
                        new Vector3(playerPos.x, 0, playerPos.z),
                        new Vector3(cellWorldPos.x, 0, cellWorldPos.z)
                    );

                    if (distance <= explorationRadius)
                    {
                        if (IsValidCell(cell) && !exploredCells.Contains(cell))
                        {
                            exploredCells.Add(cell);
                            hasNewCells = true;
                        }
                    }
                }
            }

            if (hasNewCells)
            {
                isDirty = true;
                SaveExplorationData();
            }
        }

        void UpdateFog(Vector3 playerPos)
        {
            Color[] pixels = new Color[textureResolution * textureResolution];

            // Convert player position to texture coordinates
            Vector2 playerTexCoord = WorldToTexture(playerPos);
            float playerTexX = playerTexCoord.x * textureResolution;
            float playerTexY = playerTexCoord.y * textureResolution;

            // Calculate vision radius in texture space
            float worldToTexScale = textureResolution / WORLD_SIZE;
            float visionRadiusInTex = visionRadius * worldToTexScale;
            float softRadius = visionRadiusInTex * visionSoftness;

            // Fill texture with three states
            for (int y = 0; y < textureResolution; y++)
            {
                for (int x = 0; x < textureResolution; x++)
                {
                    int index = y * textureResolution + x;

                    // Convert texture coord to world position
                    float u = (float)x / textureResolution;
                    float v = (float)y / textureResolution;
                    Vector3 worldPos = TextureToWorld(new Vector2(u, v));
                    Vector2Int cell = WorldToGridCell(worldPos);

                    // Check if this cell has been explored
                    bool isExplored = exploredCells.Contains(cell);

                    // Distance from this pixel to player
                    float dx = x - playerTexX;
                    float dy = y - playerTexY;
                    float distanceToPlayer = Mathf.Sqrt(dx * dx + dy * dy);

                    if (!isExplored)
                    {
                        // UNEXPLORED - full black
                        pixels[index] = unexploredColor;
                    }
                    else if (distanceToPlayer <= visionRadiusInTex - softRadius)
                    {
                        // IN VISION - clear/visible
                        pixels[index] = visibleColor;
                    }
                    else if (distanceToPlayer >= visionRadiusInTex)
                    {
                        // EXPLORED BUT NOT VISIBLE - gray
                        pixels[index] = exploredColor;
                    }
                    else
                    {
                        // TRANSITION ZONE - fade between visible and explored
                        float t = (distanceToPlayer - (visionRadiusInTex - softRadius)) / softRadius;
                        pixels[index] = Color.Lerp(visibleColor, exploredColor, t);
                    }
                }
            }

            fogTexture.SetPixels(pixels);
            fogTexture.Apply();
        }

        Vector2Int WorldToGridCell(Vector3 worldPos)
        {
            int x = Mathf.FloorToInt((worldPos.x + WORLD_HALF) / cellSize);
            int y = Mathf.FloorToInt((worldPos.z + WORLD_HALF) / cellSize);
            return new Vector2Int(x, y);
        }

        Vector3 GridCellToWorld(Vector2Int cell)
        {
            float worldX = (cell.x * cellSize) - WORLD_HALF + (cellSize * 0.5f);
            float worldZ = (cell.y * cellSize) - WORLD_HALF + (cellSize * 0.5f);
            return new Vector3(worldX, 0, worldZ);
        }

        Vector2 WorldToTexture(Vector3 worldPos)
        {
            float u = (worldPos.x + WORLD_HALF) / WORLD_SIZE;
            float v = (worldPos.z + WORLD_HALF) / WORLD_SIZE;
            return new Vector2(Mathf.Clamp01(u), Mathf.Clamp01(v));
        }

        Vector3 TextureToWorld(Vector2 texCoord)
        {
            float worldX = (texCoord.x * WORLD_SIZE) - WORLD_HALF;
            float worldZ = (texCoord.y * WORLD_SIZE) - WORLD_HALF;
            return new Vector3(worldX, 0, worldZ);
        }

        bool IsValidCell(Vector2Int cell)
        {
            return cell.x >= 0 && cell.x < gridWidth && cell.y >= 0 && cell.y < gridHeight;
        }

        void SaveExplorationData()
        {
            Player player = Player.localPlayer;
            if (!player) return;

            List<int> cellData = new List<int>();
            foreach (Vector2Int cell in exploredCells)
            {
                int packed = (cell.y << 16) | (cell.x & 0xFFFF);
                cellData.Add(packed);
            }

            string json = JsonUtility.ToJson(new ExplorationData { cells = cellData.ToArray() });
            PlayerPrefs.SetString($"FogOfWar_{player.name}", json);
            PlayerPrefs.Save();
        }

        public void LoadExplorationData()
        {
            Player player = Player.localPlayer;
            if (!player) return;

            string key = $"FogOfWar_{player.name}";
            if (PlayerPrefs.HasKey(key))
            {
                string json = PlayerPrefs.GetString(key);
                ExplorationData data = JsonUtility.FromJson<ExplorationData>(json);

                exploredCells.Clear();
                foreach (int packed in data.cells)
                {
                    int x = packed & 0xFFFF;
                    int y = packed >> 16;
                    exploredCells.Add(new Vector2Int(x, y));
                }

                isDirty = true;
                Debug.Log($"[FogOfWar] Loaded {exploredCells.Count} explored cells for {player.name}");
            }
        }

        public void ClearExploration()
        {
            exploredCells.Clear();
            InitializeFog();
            Player player = Player.localPlayer;
            if (player)
            {
                PlayerPrefs.DeleteKey($"FogOfWar_{player.name}");
            }
            isDirty = true;
        }

        public bool IsPositionVisible(Vector3 worldPos)
        {
            Player player = Player.localPlayer;
            if (!player) return false;

            float distance = Vector3.Distance(
                new Vector3(player.transform.position.x, 0, player.transform.position.z),
                new Vector3(worldPos.x, 0, worldPos.z)
            );

            return distance <= visionRadius;
        }

        public bool IsPositionExplored(Vector3 worldPos)
        {
            Vector2Int cell = WorldToGridCell(worldPos);
            return exploredCells.Contains(cell);
        }

        public float GetExplorationPercentage()
        {
            int totalCells = gridWidth * gridHeight;
            return (float)exploredCells.Count / totalCells * 100f;
        }

        [System.Serializable]
        private class ExplorationData
        {
            public int[] cells;
        }
    }
}
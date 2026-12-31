using System.Collections.Generic;
using UnityEngine;

public class DPSPanelUI : MonoBehaviour
{
    public static DPSPanelUI Instance;

    [Header("UI References")]
    public Transform dpsListParent;   // VerticalLayoutGroup parent
    public GameObject dpsRowPrefab;   // Prefab for rows
    public int topN = 5;              // Number of rows to show

    // private dictionary to track rows
    private readonly Dictionary<string, DPSRowUI> rowMap = new();

    // Public getter to allow other scripts to access rows
    public Dictionary<string, DPSRowUI> RowMap => rowMap;

    void Awake()
    {
        Instance = this;
    }


    public void SetPlayerDPS(string playerName, float dps, float totalDamage)
    {
        // Create row if it doesn't exist
        if (!rowMap.TryGetValue(playerName, out var row))
        {
            var go = Instantiate(dpsRowPrefab, dpsListParent);
            row = go.GetComponent<DPSRowUI>();
            rowMap[playerName] = row;
            Debug.Log($"Instantiated DPSRowUI for {playerName}");
        }

        // Update values
        row.SetValues(playerName, dps, totalDamage);

        // Sort by DPS descending
        var sorted = new List<DPSRowUI>(rowMap.Values);
        sorted.Sort((a, b) => b.CurrentDPS.CompareTo(a.CurrentDPS));

        // Set sibling index and visibility
        for (int i = 0; i < sorted.Count; i++)
        {
            sorted[i].transform.SetSiblingIndex(i);
            sorted[i].gameObject.SetActive(i < topN);
        }
    }

    // Optional: Remove all rows (for Reset)
    public void ClearAllRows()
    {
        foreach (var row in rowMap.Values)
            Destroy(row.gameObject);
        rowMap.Clear();
    }
}
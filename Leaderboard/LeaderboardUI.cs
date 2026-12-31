using UnityEngine;
using UnityEngine.UI;
using Mirror;
using Heathen;
using TMPro;
using System.Collections;
using Heathen.SteamworksIntegration;
using Heathen.SteamworksIntegration.API;
using Heathen.SteamworksIntegration.UI;

public class LeaderboardUI : MonoBehaviour
{
    public Transform container;
    public GameObject rowPrefab;
    [SerializeField] Button buttonClose;
    public GameObject panel;
    private IEnumerator subscribeCoroutine;

    private void Awake()
    {
        buttonClose.onClick.AddListener(Close);
    }

    void Close()
    {
        panel.SetActive(false);
    }

    void OnEnable()
    {
        if (!NetworkClient.active) return;

        LeaderboardManager.OnReady += Subscribe;
    }

    void Subscribe()
    {
        LeaderboardManager.instance.entries.Callback += OnLeaderboardChanged;
        Refresh();
        LeaderboardManager.OnReady -= Subscribe;
    }

    IEnumerator WaitForLeaderboardManager()
    {
        while (true)
        {
            foreach (var ni in NetworkClient.spawned.Values)
            {
                var lb = ni.GetComponent<LeaderboardManager>();
                if (lb != null)
                {
                    LeaderboardManager.instance = lb;
                    LeaderboardManager.instance.entries.Callback += OnLeaderboardChanged;
                    Refresh();
                    yield break;
                }
            }

            yield return null; // wait a frame
        }
    }


    void OnDisable()
    {
        if (subscribeCoroutine != null)
        {
            StopCoroutine(subscribeCoroutine);
            subscribeCoroutine = null;
        }

        if (LeaderboardManager.instance != null)
            LeaderboardManager.instance.entries.Callback -= OnLeaderboardChanged;
    }

    void OnLeaderboardChanged(SyncList<LeaderboardManager.Entry>.Operation op, int index,
                              LeaderboardManager.Entry oldItem, LeaderboardManager.Entry newItem)
    {
        Debug.Log($"[LB UI] Leaderboard changed! Operation: {op}, Index: {index}");
        Refresh();
    }

    public void Refresh()
    {
        Debug.Log($"[LB UI] CLIENT REFRESH called");

        if (!NetworkClient.active)
        {
            Debug.Log("[LB UI] Not a client, skipping refresh");
            return;
        }

        if (LeaderboardManager.instance == null)
        {
            Debug.LogWarning("[LB UI] LeaderboardManager.instance is NULL!");
            return;
        }

        Debug.Log($"[LB UI] Refreshing with {LeaderboardManager.instance.entries.Count} entries");

        // Clear existing rows
        for (int i = container.childCount - 1; i >= 0; i--)
            Destroy(container.GetChild(i).gameObject);

        int rowNum = 0;
        foreach (var e in LeaderboardManager.instance.entries)
        {
            // ✅ REMOVED THE steamId == 0 CHECK - now shows ALL players
            Debug.Log($"[LB UI] Creating row for: {e.name} (SteamID: {e.steamId}, CharID: {e.characterId})");

            GameObject row = Instantiate(rowPrefab, container);
            if (row == null)
            {
                Debug.LogError("[LB UI] Failed to instantiate row prefab!");
                continue;
            }

            // --- Set Steam avatar (only if they have a Steam ID) ---
            if (e.steamId != 0)
            {
                var avatarComponent = row.GetComponentInChildren<SteamUserAvatar>();
                if (avatarComponent != null)
                {
                    var user = Heathen.SteamworksIntegration.UserData.Get(e.steamId);
                    if (user != null)
                    {
                        user.LoadAvatar((tex) =>
                        {
                            if (tex != null && avatarComponent.image != null)
                                avatarComponent.image.texture = tex;
                        });
                    }
                    else
                    {
                        Debug.Log($"[LB UI] No Steam user data for {e.name}");
                    }
                }
            }
            else
            {
                Debug.Log($"[LB UI] Player {e.name} has no Steam ID - showing without avatar");
            }

            // --- Set Text Fields ---
            SetText(row, "Name", e.name);
            SetText(row, "Rank", e.rank.ToString());
            SetText(row, "Level", e.level.ToString());
            SetText(row, "Deaths", e.deaths.ToString());
            SetText(row, "PlayerKills", e.playerKills.ToString());
            SetText(row, "GoonKills", e.goonKills.ToString());
            SetText(row, "BossKills", e.bossKills.ToString());

            rowNum++;
        }

        Debug.Log($"[LB UI] ✅ Refresh complete. Created {rowNum} rows");
    }

    private void SetText(GameObject parent, string childName, string text)
    {
        Transform t = parent.transform.Find(childName);
        if (t == null)
        {
            Debug.LogWarning($"[LB UI] Could not find child '{childName}' in row prefab");
            return;
        }

        var tmp = t.GetComponent<TextMeshProUGUI>();
        if (tmp == null)
        {
            Debug.LogWarning($"[LB UI] Child '{childName}' has no TextMeshProUGUI component");
            return;
        }

        tmp.text = text;
    }
}
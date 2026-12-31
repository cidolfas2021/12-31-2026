using UnityEngine;
using UnityEngine.UI;

public class DPSRowUI : MonoBehaviour
{
    public Text playerNameText;   // Column 1
    public Text dpsText;          // Column 2
    public Text totalDamageText;  // Column 3

    [HideInInspector] public float CurrentDPS;
    [HideInInspector] public float TotalDamage;

    public void SetValues(string playerName, float dps, float totalDamage)
    {
        playerNameText.text = playerName;
        dpsText.text = $"{dps:F1}";
        totalDamageText.text = $"{totalDamage:F0}";

        CurrentDPS = dps;
        TotalDamage = totalDamage;
    }
}

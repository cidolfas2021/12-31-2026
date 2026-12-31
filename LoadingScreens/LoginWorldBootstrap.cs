using UnityEngine;

public class LoginWorldBootstrap : MonoBehaviour
{
    public static LoginWorldBootstrap Instance;

    [Header("Disable Until Player Spawn")]
    
    public GameObject worlduiRoot;
    
    bool worldEnabled;

    void Awake()
    {
        Debug.Log("LoginWorldBootstrap Awake");

        if (Instance != null)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        DisableWorld();
    }

    void DisableWorld()
    {
        if (worldEnabled) return;

        
        if (worlduiRoot) worlduiRoot.SetActive(false);
        
    }

    public void EnableWorld()
    {
        worldEnabled = true;

        
        if (worlduiRoot) worlduiRoot.SetActive(true);
       
    }
}
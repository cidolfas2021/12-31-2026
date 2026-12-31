using uMMORPG;
using UnityEngine;

public class BarberStyleDatabaseProvider : MonoBehaviour
{
    public static BarberStyleDatabase Instance { get; private set; }

    [SerializeField] private BarberStyleDatabase database;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }
        Instance = database ?? Resources.Load<BarberStyleDatabase>("scriptables/BarberStyleDatabase");

        if (Instance == null)
            Debug.LogError("BarberStyleDatabase could not be found in Resources!");
    }
}

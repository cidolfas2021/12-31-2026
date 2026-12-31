using UnityEngine;
using Mirror;

public class NetworkChair : NetworkBehaviour
{
    public Transform sitPoint; // Where the player should move to and face

    private void Awake()
    {
        // make sure there is a collider for raycast detection
        if (GetComponent<Collider>() == null)
            gameObject.AddComponent<BoxCollider>();
    }
}

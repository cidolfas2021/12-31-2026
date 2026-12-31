using UnityEngine;
using uMMORPG;

public class CapeRotationOverride : MonoBehaviour
{
    [Header("References")]
    public PlayerCharacterControllerMovement pccm;

    [Header("Rotation Offset")]
    public Vector3 idleRotationOffset = new Vector3(120f, 0f, 0f);
    public Vector3 activeRotationOffset = new Vector3(75f, 0f, 0f);

    [Header("Smoothing")]
    public float blendSpeed = 8f;

    Vector3 currentOffset;

    void Awake()
    {
        if (pccm == null)
            pccm = GetComponentInParent<PlayerCharacterControllerMovement>();
    }

    void LateUpdate()
    {
        if (pccm == null)
            pccm = GetComponentInParent<PlayerCharacterControllerMovement>();

        if (pccm == null) return;

        uMMORPG.MoveState state = (uMMORPG.MoveState)pccm.state;
        bool isActive = state == uMMORPG.MoveState.RUNNING ||
                        state == uMMORPG.MoveState.AIRBORNE ||
                        state == uMMORPG.MoveState.SNEAKING ||
                        state == uMMORPG.MoveState.WALKING;

        Vector3 targetOffset = isActive ? activeRotationOffset : idleRotationOffset;
        currentOffset = Vector3.Lerp(currentOffset, targetOffset, Time.deltaTime * blendSpeed);
        transform.localRotation = Quaternion.Euler(currentOffset);
    }
}
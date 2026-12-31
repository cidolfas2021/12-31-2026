using Controller2k;
using Mirror;
using uMMORPG;
using UnityEngine;

public enum MoveState : byte { IDLE, RUNNING, AIRBORNE, SWIMMING, MOUNTED, MOUNTED_AIRBORNE, MOUNTED_SWIMMING, MOUNTED_SWIMMINGextended, SWIMMINGextended, DEAD, ANGELMOUNTED, ANGELMOUNTED_AIRBORNE, ANGELMOUNTED_SWIMMING, CRAWLING, CLIMBING, WALKING, CROUCHING, SNEAKING, ANTIGRAVITY }



// This script requires a Rigidbody component on the same GameObject.
// The CharacterController2k component is intentionally omitted to avoid conflict.
[RequireComponent(typeof(Rigidbody))]
public class SimplePlayerMovement : MonoBehaviour
{
    // Public fields for configuration in the Unity Editor
    public float moveSpeed = 5f;
    public float jumpForce = 5f;
    public Transform groundCheck; // A child object positioned at the character's feet
    public LayerMask groundLayer; // The layer(s) considered "ground"

    // Private component references
    private Rigidbody rb;
    private bool isGrounded;

    // A flag to indicate if a script like 'thetube' is taking over rotation
    public bool isTubeEffectActive = false;

    /// <summary>
    /// Called when the script instance is being loaded.
    /// Used to get a reference to the Rigidbody and configure its properties.
    /// </summary>
    void Start()
    {
        // Get the Rigidbody component from this GameObject
        rb = GetComponent<Rigidbody>();
        
        // This is crucial. We freeze the rotation to prevent the Rigidbody from tumbling on its own
        // We will only unfreeze it (or set a flag) when the 'thetube' script takes over.
        rb.freezeRotation = true;
    }

    /// <summary>
    /// Update is called once per frame. We use it to check for input.
    /// </summary>
    void Update()
    {
        // Check if the character is grounded
        isGrounded = Physics.CheckSphere(groundCheck.position, 0.4f, groundLayer);

        // Handle jump input. We can only jump if we are grounded.
        if (Input.GetButtonDown("Jump") && isGrounded)
        {
            rb.AddForce(Vector3.up * jumpForce, ForceMode.Impulse);
        }
    }

    /// <summary>
    /// FixedUpdate is called at a fixed interval and is used for physics calculations.
    /// </summary>
    void FixedUpdate()
    {
        // Get input for horizontal and vertical movement
        float h = Input.GetAxis("Horizontal");
        float v = Input.GetAxis("Vertical");

        // Calculate the movement direction based on camera and player orientation
        Vector3 moveDirection = (transform.forward * v + transform.right * h).normalized;

        // Apply a linear velocity to the Rigidbody. This moves the player.
        // We use MovePosition for a smoother, physics-safe movement.
        Vector3 newPosition = rb.position + moveDirection * moveSpeed * Time.fixedDeltaTime;
        rb.MovePosition(newPosition);

        // If the tube effect is NOT active, we make sure the player stays upright.
        // This is a simple way to manage the state between the two scripts.
        if (!isTubeEffectActive)
        {
            // You could also do this in the tube script's OnTriggerExit
            rb.angularVelocity = Vector3.zero;
        }
    }
}

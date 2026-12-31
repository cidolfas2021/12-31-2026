using System.Collections.Generic;
using uMMORPG;
using UnityEngine;
using UnityEngine.UIElements;

namespace uMMORPG
{

    public class thetube : MonoBehaviour
    {
        readonly List<Rigidbody> rigidBodies = new();
        public IReadOnlyList<Rigidbody> RigidBodies => rigidBodies;
        public Transform tubeCenter;


        void FixedUpdate()
        {
            for (int i = 0; i < RigidBodies.Count; i++)
            {
                Rigidbody rb = RigidBodies[i];

                // Project player's position onto tube axis
                Vector3 toRb = rb.position - transform.position;
                Vector3 alongAxis = Vector3.Project(toRb, transform.forward);
                Vector3 tubeCenterPoint = transform.position + alongAxis;

                // Radial vector from tube axis to player
                Vector3 radial = rb.position - tubeCenterPoint;

                if (radial.sqrMagnitude > 0.0001f)
                {
                    // Correct position to exact tube radius
                    radial = radial.normalized * 30f; // inner tube radius
                    Vector3 correctedPos = tubeCenterPoint + radial;
                    rb.position = correctedPos; // directly set, do NOT add MovePosition from outside
                }

                // Rotate to face tube center
                RotateRigidbody(rb, tubeCenterPoint - rb.position);
            }
        }

        void OnTriggerExit(Collider col)
        {
            if (col.TryGetComponent(out Rigidbody rb))
            {
                battlescripts bs = col.GetComponent<battlescripts>();
                bs.isInTube = false;
                rigidBodies.Remove(col.attachedRigidbody);

                // Reset rotation
                RotateRigidbody(rb, Vector3.up);
                var eulerAngles = rb.rotation.eulerAngles;
                eulerAngles.x = 0f;
                eulerAngles.z = 0f;
                rb.MoveRotation(Quaternion.Euler(eulerAngles));

                // Reset any tube velocities to prevent conflicts
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
            }
        }

        void RotateRigidbody(Rigidbody rb, Vector3 targetDirection)
        {
            targetDirection.Normalize();

            var rotationDifference = Quaternion.FromToRotation(rb.transform.up, targetDirection);
            var finalRotation = rotationDifference * rb.transform.rotation;

            rb.MoveRotation(finalRotation);
        }
        void OnTriggerEnter(Collider col)
        {
            if (col.attachedRigidbody != null)
            {
                battlescripts bs = col.GetComponent<battlescripts>();
                bs.isInTube = true;
                rigidBodies.Add(col.attachedRigidbody);

                //FlipDirection(transform.forward, col.transform);
            }
        }

        void FlipDirection(Vector3 newUpDirection, Transform tr)
        {
            var angleBetweenUpDirections = Vector3.Angle(newUpDirection, tr.up);
            var angleThreshold = 0.001f;

            if (angleBetweenUpDirections < angleThreshold)
            {
                return;
            }

            var rotationDifference = Quaternion.FromToRotation(tr.up, newUpDirection);
            tr.rotation = rotationDifference * tr.rotation;
        }


    }
}
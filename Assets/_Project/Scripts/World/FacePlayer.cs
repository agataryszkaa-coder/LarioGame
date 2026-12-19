using UnityEngine;

namespace CleanWaters.World
{
    /// <summary>
    /// Turns this object (around its vertical axis only) to face the player's head, smoothly.
    /// Used for Sebastian sitting on a statue or roof in the levels, like he does in the Intro.
    /// </summary>
    public class FacePlayer : MonoBehaviour
    {
        [Tooltip("The player's head. Empty = the main camera.")]
        [SerializeField] Transform target;
        [Tooltip("How fast he turns, degrees per second.")]
        [SerializeField, Min(1f)] float turnSpeed = 120f;

        void LateUpdate()
        {
            if (target == null)
            {
                var cam = Camera.main;
                if (cam == null) return;
                target = cam.transform;
            }

            Vector3 dir = target.position - transform.position;
            dir.y = 0f;
            if (dir.sqrMagnitude < 1e-4f) return;
            var want = Quaternion.LookRotation(dir);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, want, turnSpeed * Time.deltaTime);
        }
    }
}

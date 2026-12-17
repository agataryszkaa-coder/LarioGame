using System.Collections;
using UnityEngine;

namespace CleanWaters.Intro
{
    /// <summary>
    /// Scene 1, point 2: the game logo rises slowly from behind the mountains, in the direction
    /// the player is looking (or in a fixed direction), and stays in the sky.
    /// </summary>
    public class LogoRiser : MonoBehaviour
    {
        [SerializeField] Transform logo;
        [SerializeField, Min(10f)] float distance = 120f;
        [SerializeField] float startHeight = -25f;
        [SerializeField] float endHeight = 55f;
        [SerializeField, Min(0.1f)] float riseSeconds = 7f;

        [Header("Direction")]
        [Tooltip("On: always rise in the direction below, wherever the player looks. Off: where the player looks.")]
        [SerializeField] bool useFixedDirection;
        [Tooltip("Compass direction from the player, degrees. Same numbers as the kayak's Rotation Y.")]
        [SerializeField] float directionDegrees;

        public bool HasRisen { get; private set; }

        void Awake() => logo.gameObject.SetActive(false);

        /// <summary>Rise in front of a viewer (only the horizontal direction counts).</summary>
        public IEnumerator Rise(Vector3 viewerPosition, Vector3 viewerForward)
        {
            if (HasRisen) yield break;
            Place(viewerPosition, viewerForward, startHeight);
            logo.gameObject.SetActive(true);
            for (float t = 0f; t < riseSeconds && !HasRisen; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / riseSeconds);
                Place(viewerPosition, viewerForward, Mathf.Lerp(startHeight, endHeight, k));
                yield return null;
            }
            ShowRisen(viewerPosition, viewerForward);
        }

        /// <summary>Jump to the end (skip, returning players). Keeps the direction if it was already rising.</summary>
        public void ShowRisen(Vector3 viewerPosition, Vector3 viewerForward)
        {
            if (HasRisen) return;
            if (logo.gameObject.activeSelf)
            {
                var p = logo.position;
                p.y = endHeight;
                logo.position = p;
            }
            else
            {
                Place(viewerPosition, viewerForward, endHeight);
            }
            logo.gameObject.SetActive(true);
            HasRisen = true;
        }

        void Place(Vector3 viewer, Vector3 forward, float height)
        {
            if (useFixedDirection) forward = Quaternion.Euler(0f, directionDegrees, 0f) * Vector3.forward;
            forward.y = 0f;
            if (forward.sqrMagnitude < 1e-4f) forward = Vector3.forward;
            forward.Normalize();
            var p = viewer + forward * distance;
            p.y = height;
            // A text reads correctly when its forward points away from the viewer.
            logo.SetPositionAndRotation(p, Quaternion.LookRotation(forward));
        }
    }
}

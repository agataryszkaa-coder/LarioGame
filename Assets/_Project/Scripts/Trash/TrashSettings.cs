using UnityEngine;

namespace CleanWaters.Trash
{
    /// <summary>Tuning numbers for floating trash, autofocus and pickup.</summary>
    [CreateAssetMenu(fileName = "TrashSettings", menuName = "Clean Waters/Trash Settings")]
    public class TrashSettings : ScriptableObject
    {
        [Header("Floating")]
        [Min(0f)] public float bobHeight = 0.04f;
        [Min(0f)] public float bobSpeed = 1.3f;
        [Tooltip("Gentle rocking, degrees.")]
        [Min(0f)] public float bobTilt = 6f;

        [Header("Autofocus (outline)")]
        [Tooltip("Trash closer than this to the kayak gets its outline, m. GDD: about 4.")]
        [Min(0.5f)] public float focusRadius = 4.5f;
        [Tooltip("How often the distance check runs, seconds. A few times per second is plenty.")]
        [Min(0.02f)] public float focusCheckInterval = 0.2f;

        [Header("Pointing")]
        [Tooltip("Longest aim line, m.")]
        [Min(1f)] public float maxPointDistance = 10f;
        [Tooltip("Thickness of the invisible aim ray, m. Bigger = easier to hit small items.")]
        [Min(0f)] public float pointRadius = 0.15f;
        [Tooltip("Only outlined (focused) items can be pulled, like in the tutorial text.")]
        public bool requireFocusToPick = true;

        [Header("Pulling into the kayak")]
        [Min(0.05f)] public float flightDuration = 0.5f;
        [Tooltip("How high the item arcs while flying, m.")]
        [Min(0f)] public float flightArcHeight = 0.6f;
        [Tooltip("Size of an item once stored in the kayak, relative to its floating size.")]
        [Range(0.1f, 1f)] public float storedScale = 0.6f;

        [Header("Feedback")]
        [Range(0f, 1f)] public float pickHapticAmplitude = 0.3f;
        [Min(0f)] public float pickHapticDuration = 0.06f;
    }
}

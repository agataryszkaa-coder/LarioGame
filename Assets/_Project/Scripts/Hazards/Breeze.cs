using CleanWaters.Core;
using CleanWaters.Kayak;
using UnityEngine;

namespace CleanWaters.Hazards
{
    /// <summary>
    /// Colico's light breeze (GDD Level 4): it slowly turns the kayak, a little stronger and weaker over time.
    /// Off with waves off (GDD: "The breeze can be turned off with waves").
    /// </summary>
    public class Breeze : MonoBehaviour
    {
        [SerializeField] KayakMover kayak;
        [Tooltip("Turning push, N·m. About 10 turns the kayak a few degrees per second.")]
        [SerializeField] float torque = 10f;
        [Tooltip("Seconds for one 'stronger, then weaker' cycle.")]
        [SerializeField, Min(1f)] float gustCycleSeconds = 40f;

        public bool IsPushing { get; private set; }

        void FixedUpdate()
        {
            IsPushing = kayak != null && ComfortSettings.WavesOn && !kayak.IsFrozen && enabled;
            if (!IsPushing) return;
            float k = 0.6f + 0.4f * Mathf.Sin(Time.time * Mathf.PI * 2f / gustCycleSeconds);
            kayak.AddLakeForce(Vector3.zero, torque * k);
        }
    }
}

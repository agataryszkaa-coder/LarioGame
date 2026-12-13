using UnityEngine;

namespace CleanWaters.Story
{
    /// <summary>A flag on a stall: sways gently; flutters hard when the wind is up (the Lario).</summary>
    public class FlagFlutter : MonoBehaviour
    {
        [SerializeField, Range(0f, 1f)] float calmWind = 0.15f;
        [SerializeField, Min(0f)] float maxAngle = 35f;
        [SerializeField, Min(0.1f)] float windChangeSeconds = 1.2f;

        float wind;
        float targetWind;
        float phase;
        Quaternion rest;

        public float Wind => wind;

        void Awake()
        {
            rest = transform.localRotation;
            wind = targetWind = calmWind;
            phase = transform.position.x * 1.7f + transform.position.z;
        }

        /// <summary>0 = still, 1 = the strongest wind.</summary>
        public void SetWind(float value) => targetWind = Mathf.Clamp01(value);

        void Update()
        {
            wind = Mathf.MoveTowards(wind, targetWind, Time.deltaTime / windChangeSeconds);
            float speed = Mathf.Lerp(1.5f, 9f, wind);
            float angle = Mathf.Sin(Time.time * speed + phase) * maxAngle * wind
                          + Mathf.Sin(Time.time * speed * 2.3f + phase) * maxAngle * 0.3f * wind;
            transform.localRotation = rest * Quaternion.Euler(0f, angle, 0f);
        }
    }
}

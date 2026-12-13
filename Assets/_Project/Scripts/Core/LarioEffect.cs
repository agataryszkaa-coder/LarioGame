using System.Collections;
using UnityEngine;

namespace CleanWaters.Core
{
    /// <summary>
    /// The Lario moment (GDD "The Lario hint"): the lake "breathes".
    /// A ring of ripples moves slowly outward from the kayak, a gust of light particles blows past,
    /// a warm wind sound rises and fades, and both controllers vibrate softly in the same rhythm
    /// (the vibration is skipped when haptics are off).
    /// One reusable effect: every Lario moment calls <see cref="Play"/>, a little stronger and longer each time.
    /// Nothing moves the kayak: the ripples are only a picture.
    /// </summary>
    public class LarioEffect : MonoBehaviour
    {
        [Tooltip("Centre of the ripple ring (the kayak).")]
        [SerializeField] Transform center;
        [Tooltip("Material for the ring line (uses vertex colours so it can fade).")]
        [SerializeField] Material ringMaterial;
        [SerializeField] Color ringColor = new Color(0.85f, 0.95f, 1f, 0.8f);
        [SerializeField, Min(1f)] float ringEndRadius = 25f;
        [SerializeField, Min(0.01f)] float ringWidth = 0.35f;
        [Tooltip("Wind sound (D). Missing clip = silent, no error.")]
        [SerializeField] AudioSource wind;
        [SerializeField, Range(0f, 1f)] float windVolume = 0.6f;
        [Tooltip("Gust of light particles blowing past the kayak.")]
        [SerializeField] ParticleSystem gust;

        const int RingPoints = 64;

        LineRenderer ring;
        Vector3[] points;

        public bool IsPlaying { get; private set; }
        /// <summary>How many times it has played (tests).</summary>
        public int PlayCount { get; private set; }

        void Awake()
        {
            if (center == null) center = transform;
            var go = new GameObject("Lario Ring");
            go.transform.SetParent(transform, false);
            ring = go.AddComponent<LineRenderer>();
            ring.useWorldSpace = true;
            ring.loop = true;
            ring.positionCount = RingPoints;
            ring.sharedMaterial = ringMaterial;
            ring.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ring.receiveShadows = false;
            ring.enabled = false;
            points = new Vector3[RingPoints];
        }

        /// <param name="strength">Vibration strength 0..1 (GDD: low).</param>
        /// <param name="seconds">How long the breath lasts (GDD: about 2 s, a little longer each time).</param>
        /// <param name="sweep">The vibration rolls from the left hand to the right one (a wave passing).</param>
        public IEnumerator Play(float strength, float seconds, bool sweep = false)
        {
            IsPlaying = true;
            PlayCount++;
            SoundCues.Raise(SoundCues.Wind); // the wind is the Lario's only voice: show it too (hearing)
            seconds = Mathf.Max(0.2f, seconds);
            if (wind != null && wind.clip != null)
            {
                wind.volume = 0f;
                wind.Play();
            }
            ring.enabled = true;
            if (gust != null) gust.Play();

            const float hapticStep = 0.1f;
            float nextHaptic = 0f;
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                float k = t / seconds;
                float breath = Mathf.Sin(k * Mathf.PI); // rises, then fades
                DrawRing(Mathf.Lerp(1.5f, ringEndRadius, k), breath);
                if (wind != null) wind.volume = windVolume * breath * SoundMix.Volume(SoundChannel.Effects);
                if (t >= nextHaptic)
                {
                    if (sweep)
                    {
                        Haptics.Pulse(Hand.Left, strength * breath * (1f - k), hapticStep + 0.02f);
                        Haptics.Pulse(Hand.Right, strength * breath * k, hapticStep + 0.02f);
                    }
                    else
                    {
                        Haptics.PulseBoth(strength * breath, hapticStep + 0.02f);
                    }
                    nextHaptic += hapticStep;
                }
                yield return null;
            }

            StopEffects();
        }

        /// <summary>Stop at once (skip). Call after stopping the coroutine that runs <see cref="Play"/>.</summary>
        public void Stop() => StopEffects();

        void StopEffects()
        {
            ring.enabled = false;
            if (wind != null) wind.Stop();
            if (gust != null) gust.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            IsPlaying = false;
        }

        void DrawRing(float radius, float alpha)
        {
            Vector3 c = center.position;
            c.y = Lake.WaterHeight + 0.03f;
            for (int i = 0; i < RingPoints; i++)
            {
                float a = i / (float)RingPoints * Mathf.PI * 2f;
                points[i] = c + new Vector3(Mathf.Cos(a) * radius, 0f, Mathf.Sin(a) * radius);
            }
            ring.SetPositions(points);
            var color = ringColor;
            color.a *= alpha;
            ring.startColor = ring.endColor = color;
            ring.widthMultiplier = ringWidth * (0.5f + alpha);
        }
    }
}

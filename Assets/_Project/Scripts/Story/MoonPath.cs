using System.Collections;
using UnityEngine;

namespace CleanWaters.Story
{
    /// <summary>
    /// The moonlight on the water: a row of pale strips from the kayak toward the north (Colico).
    /// <see cref="Brightness"/> sets them all; <see cref="Wave"/> runs a brighter band along the row
    /// ("the moonlight draws a path on the water", GDD interlude).
    /// </summary>
    public class MoonPath : MonoBehaviour
    {
        [Tooltip("Ordered from the kayak outward.")]
        [SerializeField] Renderer[] segments;
        [SerializeField] Color color = new Color(0.85f, 0.9f, 1f, 1f);
        [SerializeField, Range(0f, 1f)] float startBrightness = 0.15f;

        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        MaterialPropertyBlock block;
        float[] waveBoost;

        public float Brightness { get; private set; }
        public int WaveCount { get; private set; }

        void Awake()
        {
            block = new MaterialPropertyBlock();
            waveBoost = new float[segments.Length];
            SetBrightness(startBrightness);
        }

        public void SetBrightness(float value)
        {
            Brightness = Mathf.Clamp01(value);
            Paint();
        }

        public IEnumerator FadeTo(float value, float seconds)
        {
            float from = Brightness;
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                SetBrightness(Mathf.Lerp(from, value, Mathf.SmoothStep(0f, 1f, t / seconds)));
                yield return null;
            }
            SetBrightness(value);
        }

        /// <summary>A bright band rolls from the kayak to the far end, and the path stays a little brighter.</summary>
        public IEnumerator Wave(float seconds, float afterBrightness)
        {
            WaveCount++;
            int n = segments.Length;
            float from = Brightness;
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                float k = t / seconds;
                float head = k * (n + 2) - 1f;
                for (int i = 0; i < n; i++) waveBoost[i] = Mathf.Clamp01(1f - Mathf.Abs(i - head) / 1.5f) * 0.6f;
                Brightness = Mathf.Lerp(from, afterBrightness, k);
                Paint();
                yield return null;
            }
            for (int i = 0; i < n; i++) waveBoost[i] = 0f;
            SetBrightness(afterBrightness);
        }

        void Paint()
        {
            if (block == null) return;
            for (int i = 0; i < segments.Length; i++)
            {
                if (segments[i] == null) continue;
                // Fades out toward the far end.
                float far = 1f - 0.6f * i / Mathf.Max(1, segments.Length - 1);
                var c = color;
                c.a = Mathf.Clamp01((Brightness + waveBoost[i]) * far);
                segments[i].GetPropertyBlock(block);
                block.SetColor(BaseColor, c);
                segments[i].SetPropertyBlock(block);
            }
        }
    }
}

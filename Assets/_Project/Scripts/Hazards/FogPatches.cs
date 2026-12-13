using CleanWaters.Level;
using UnityEngine;

namespace CleanWaters.Hazards
{
    /// <summary>
    /// Colico's 3 light fog patches (GDD Level 4): they hide items from the eye but never from the
    /// mini-map, and focused items glow through them (the focus material draws after the fog).
    /// After a won level the Lario wind blows them away.
    /// </summary>
    public class FogPatches : MonoBehaviour
    {
        [SerializeField] Renderer[] patches;
        [SerializeField] LevelFlow flow;
        [SerializeField, Min(0.1f)] float clearSeconds = 4f;

        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        MaterialPropertyBlock block;
        Color[] baseColors;
        float clearT = -1f;

        public bool IsCleared { get; private set; }
        public bool IsClearing => clearT >= 0f && !IsCleared;

        void Awake()
        {
            block = new MaterialPropertyBlock();
            baseColors = new Color[patches.Length];
            for (int i = 0; i < patches.Length; i++)
                baseColors[i] = patches[i].sharedMaterial.GetColor(BaseColor);
        }

        void OnEnable()
        {
            if (flow != null) flow.OutcomeDecided += OnOutcome;
        }

        void OnDisable()
        {
            if (flow != null) flow.OutcomeDecided -= OnOutcome;
        }

        void OnOutcome(LevelResult result)
        {
            if (result.Won) Clear();
        }

        /// <summary>The wind sweeps the fog away.</summary>
        public void Clear()
        {
            if (clearT < 0f) clearT = 0f;
        }

        void Update()
        {
            if (clearT < 0f || IsCleared) return;
            clearT += Time.deltaTime / clearSeconds;
            float k = Mathf.Clamp01(1f - clearT);
            for (int i = 0; i < patches.Length; i++)
            {
                patches[i].GetPropertyBlock(block);
                var c = baseColors[i];
                c.a *= k;
                block.SetColor(BaseColor, c);
                patches[i].SetPropertyBlock(block);
                patches[i].transform.localScale *= 1f + Time.deltaTime * 0.15f; // spreads as it thins
            }
            if (k > 0f) return;
            foreach (var p in patches) p.gameObject.SetActive(false);
            IsCleared = true;
        }
    }
}

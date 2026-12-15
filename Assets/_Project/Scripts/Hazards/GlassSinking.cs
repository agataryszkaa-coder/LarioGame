using System.Collections.Generic;
using CleanWaters.Core;
using CleanWaters.Dialogue;
using CleanWaters.Trash;
using UnityEngine;

namespace CleanWaters.Hazards
{
    /// <summary>
    /// Como's glass (GDD Level 3): after floating for a while, each glass item starts to sink. Its look turns
    /// orange, and it goes down slowly over 60 s; it can still be picked while sinking. At the bottom it is out
    /// of reach, and after 30 s it comes back up, so nothing is ever lost. Only items whose type "sinks".
    /// </summary>
    public class GlassSinking : MonoBehaviour
    {
        enum Phase
        {
            Floating,
            Sinking,
            Sunk,
            Rising,
        }

        class Entry
        {
            public TrashItem item;
            public Phase phase;
            public float timer;
        }

        [Tooltip("Floats this long (random between the two) before it starts to sink, s.")]
        [SerializeField, Min(0f)] float floatMinSeconds = 20f;
        [SerializeField, Min(0f)] float floatMaxSeconds = 50f;
        [SerializeField, Min(1f)] float sinkSeconds = 60f;
        [Tooltip("Depth at the bottom, m. The water is opaque: small numbers already look 'deep'.")]
        [SerializeField, Min(0.05f)] float maxDepth = 0.4f;
        [SerializeField, Min(0f)] float sunkSeconds = 30f;
        [SerializeField, Min(0.1f)] float riseSeconds = 4f;
        [SerializeField] string firstSinkLine = "SEB_L3_GLASS_01";

        public const string FirstSinkFlag = "GLASS_LINE_SAID";

        readonly List<Entry> entries = new List<Entry>();

        public float SinkSeconds => sinkSeconds;
        public float SunkSeconds => sunkSeconds;

        void Start()
        {
            foreach (var item in TrashItem.Floating)
                if (item.Type != null && item.Type.sinks)
                    entries.Add(new Entry { item = item, phase = Phase.Floating, timer = Random.Range(floatMinSeconds, floatMaxSeconds) });
        }

        void Update()
        {
            float dt = Time.deltaTime;
            for (int i = entries.Count - 1; i >= 0; i--)
            {
                var e = entries[i];
                if (e.item == null || e.item.CurrentState != TrashItem.State.Floating)
                {
                    entries.RemoveAt(i); // collected
                    continue;
                }
                Step(e, dt);
            }
        }

        void Step(Entry e, float dt)
        {
            var item = e.item;
            switch (e.phase)
            {
                case Phase.Floating:
                    e.timer -= dt;
                    if (e.timer > 0f) break;
                    e.phase = Phase.Sinking;
                    item.SetWarning(true);
                    if (!string.IsNullOrEmpty(firstSinkLine) && GameSession.MarkFlag(FirstSinkFlag))
                        Narrator.Instance?.Say(firstSinkLine);
                    break;

                case Phase.Sinking:
                    item.Depth = Mathf.Min(maxDepth, item.Depth + maxDepth / sinkSeconds * dt);
                    if (item.Depth < maxDepth) break;
                    e.phase = Phase.Sunk;
                    e.timer = sunkSeconds;
                    item.IsSubmerged = true;
                    item.SetWarning(false);
                    item.SetFocused(false);
                    break;

                case Phase.Sunk:
                    e.timer -= dt;
                    if (e.timer <= 0f) e.phase = Phase.Rising;
                    break;

                case Phase.Rising:
                    item.Depth = Mathf.Max(0f, item.Depth - maxDepth / riseSeconds * dt);
                    if (item.Depth > 0f) break;
                    item.IsSubmerged = false;
                    e.phase = Phase.Floating;
                    e.timer = Random.Range(floatMinSeconds, floatMaxSeconds);
                    break;
            }
        }

        /// <summary>Start sinking this item now (tests, scripted moments).</summary>
        public void SinkNow(TrashItem item)
        {
            foreach (var e in entries)
                if (e.item == item && e.phase == Phase.Floating) e.timer = 0f;
        }
    }
}

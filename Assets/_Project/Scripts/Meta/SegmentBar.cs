using UnityEngine;
using UnityEngine.UI;

namespace CleanWaters.Meta
{
    /// <summary>A bar made of segments, e.g. 3 of 6 filled (character Speed / Overview).</summary>
    public class SegmentBar : MonoBehaviour
    {
        [SerializeField] Image[] segments;
        [SerializeField] Color filledColor = new Color(1f, 0.8f, 0.2f);
        [SerializeField] Color emptyColor = new Color(1f, 1f, 1f, 0.15f);

        public int Value { get; private set; }

        public void SetValue(int value)
        {
            Value = value;
            for (int i = 0; i < segments.Length; i++)
                segments[i].color = i < value ? filledColor : emptyColor;
        }
    }
}

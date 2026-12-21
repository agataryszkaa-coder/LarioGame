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
        [Tooltip("Optional pictures: when set, segments swap picture instead of colour.")]
        [SerializeField] Sprite filledSprite;
        [SerializeField] Sprite emptySprite;

        public int Value { get; private set; }

        public void SetValue(int value)
        {
            Value = value;
            bool pictures = filledSprite != null && emptySprite != null;
            for (int i = 0; i < segments.Length; i++)
            {
                bool filled = i < value;
                if (pictures)
                {
                    segments[i].sprite = filled ? filledSprite : emptySprite;
                    segments[i].color = Color.white;
                }
                else
                    segments[i].color = filled ? filledColor : emptyColor;
            }
        }
    }
}

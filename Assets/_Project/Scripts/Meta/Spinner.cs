using UnityEngine;

namespace CleanWaters.Meta
{
    /// <summary>Turns slowly around Y (character models on the characters screen).</summary>
    public class Spinner : MonoBehaviour
    {
        [SerializeField] float degreesPerSecond = 30f;

        void Update() => transform.Rotate(0f, degreesPerSecond * Time.unscaledDeltaTime, 0f, Space.Self);
    }
}

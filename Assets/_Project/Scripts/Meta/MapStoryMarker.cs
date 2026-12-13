using CleanWaters.Core;
using UnityEngine;

namespace CleanWaters.Meta
{
    /// <summary>
    /// A marker on the lake map that replays a story scene once it has been seen
    /// (GDD: the night interlude "can be watched again from the lake map"). A moon between Como and Colico.
    /// The collider sits on this object (Pointable layer); the visuals are a child on the Overlay layer.
    /// </summary>
    public class MapStoryMarker : MonoBehaviour, IPointerTarget
    {
        [SerializeField] LakeMap map;
        [SerializeField] string sceneName = "Interlude_Night";
        [SerializeField] GameObject visual;
        [SerializeField] GameObject hoverGlow;

        public bool IsAvailable => GameSession.HasFlag(GameSession.SeenFlag(sceneName));
        public bool IsPointable => IsAvailable && map != null && map.IsOpen && !map.IsBusy;
        public string SceneName => sceneName;

        void OnEnable()
        {
            if (map != null) map.Opened += Refresh;
            Refresh();
        }

        void OnDisable()
        {
            if (map != null) map.Opened -= Refresh;
        }

        public void Refresh()
        {
            if (visual != null) visual.SetActive(IsAvailable);
            if (hoverGlow != null) hoverGlow.SetActive(false);
        }

        public void OnPointerEnter(Hand hand)
        {
            if (hoverGlow != null) hoverGlow.SetActive(true);
        }

        public void OnPointerExit(Hand hand)
        {
            if (hoverGlow != null) hoverGlow.SetActive(false);
        }

        public void OnPointerClick(Hand hand)
        {
            if (IsPointable) map.LoadScene(sceneName);
        }
    }
}

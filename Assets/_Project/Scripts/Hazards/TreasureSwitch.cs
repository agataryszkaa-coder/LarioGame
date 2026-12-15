using System.Collections;
using CleanWaters.Core;
using CleanWaters.Level;
using UnityEngine;

namespace CleanWaters.Hazards
{
    /// <summary>
    /// Como's electric machine (GDD Level 3): once it has risen, point at it and press the trigger:
    /// it sparks and the lights along the lakefront switch on one by one. They stay on afterwards (saved).
    /// Needs a collider on the Pointable layer.
    /// </summary>
    public class TreasureSwitch : MonoBehaviour, IPointerTarget
    {
        [SerializeField] TreasureRiser treasure;
        [SerializeField] GameObject[] lights;
        [SerializeField] ParticleSystem sparks;
        [SerializeField, Min(0f)] float secondsBetweenLights = 0.35f;
        [SerializeField] string savedFlag = "COMO_LIGHTS_ON";

        public bool LightsOn { get; private set; }

        public bool IsPointable => treasure != null && treasure.HasRisen && !LightsOn && isActiveAndEnabled;

        void Start()
        {
            LightsOn = GameSession.HasFlag(savedFlag);
            foreach (var l in lights) l.SetActive(LightsOn);
        }

        public void OnPointerEnter(Hand hand) { }

        public void OnPointerExit(Hand hand) { }

        public void OnPointerClick(Hand hand) => SwitchOn();

        public void SwitchOn()
        {
            if (!IsPointable) return;
            LightsOn = true;
            GameSession.MarkFlag(savedFlag);
            if (sparks != null) sparks.Play();
            Haptics.Pulse(hand: Hand.Right, amplitude: 0.3f, duration: 0.15f);
            StartCoroutine(LightUp());
        }

        IEnumerator LightUp()
        {
            foreach (var l in lights)
            {
                l.SetActive(true);
                yield return new WaitForSeconds(secondsBetweenLights);
            }
        }
    }
}

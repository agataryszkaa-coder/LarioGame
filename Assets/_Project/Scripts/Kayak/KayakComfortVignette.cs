using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Comfort;

namespace CleanWaters.Kayak
{
    /// <summary>
    /// Darkens the edges of the view while the kayak turns (or moves fast), using the
    /// XRI Tunneling Vignette. Helps against motion sickness (PLAN Step 1.7).
    /// The XRI vignette normally listens to locomotion providers; the kayak is not one,
    /// so this script tells the vignette controller directly when to start and stop.
    /// </summary>
    public class KayakComfortVignette : MonoBehaviour, ITunnelingVignetteProvider
    {
        [SerializeField] KayakMover kayak;
        [SerializeField] TunnelingVignetteController vignette;

        [Tooltip("Look of the vignette while it is on.")]
        [SerializeField] VignetteParameters parameters = new VignetteParameters();

        bool showing;

        public VignetteParameters vignetteParameters => parameters;

        void Update()
        {
            if (vignette == null || kayak == null) return;

            var s = kayak.Settings;
            bool shouldShow = Mathf.Abs(kayak.TurnSpeed) > s.vignetteTurnThreshold
                              || Mathf.Abs(kayak.ForwardSpeed) > s.vignetteSpeedThreshold;

            if (shouldShow == showing) return;
            showing = shouldShow;
            if (showing) vignette.BeginTunnelingVignette(this);
            else vignette.EndTunnelingVignette(this);
        }

        void OnDisable()
        {
            if (showing && vignette != null)
                vignette.EndTunnelingVignette(this);
            showing = false;
        }
    }
}

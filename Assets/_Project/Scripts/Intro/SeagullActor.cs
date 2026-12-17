using System.Collections;
using CleanWaters.Core;
using UnityEngine;

namespace CleanWaters.Intro
{
    /// <summary>
    /// Sebastian's body in the scene: flies in, lands on a spot, takes off again,
    /// ruffles his feathers, faces the player. The script moves him along the path;
    /// the Animator (optional) plays the matching clip. Without an Animator he moves as before.
    /// The Animator Controller needs three states called Idle, Landing and TakeOff,
    /// and one transition: Landing → Idle (with exit time).
    /// </summary>
    public class SeagullActor : MonoBehaviour
    {
        static readonly int IdleState = Animator.StringToHash("Idle");
        static readonly int LandingState = Animator.StringToHash("Landing");
        static readonly int TakeOffState = Animator.StringToHash("TakeOff");

        [Tooltip("Gull cry when he arrives (D). Missing clip = silent.")]
        [SerializeField] AudioSource cry;
        [SerializeField] Transform body;

        [Header("Animation (optional)")]
        [Tooltip("The Animator on the animated model. Empty = he only moves, no clips.")]
        [SerializeField] Animator animator;
        [Tooltip("Second in the Landing clip when the feet touch (frame 91 at 30 fps = 3 s).")]
        [Min(0.1f)] [SerializeField] float landingTouchSeconds = 3f;
        [Tooltip("Length of the TakeOff clip, s. He leaves the spot when it ends.")]
        [Min(0f)] [SerializeField] float takeOffSeconds = 3.2f;
        [Tooltip("Blend from TakeOff into the flight, s.")]
        [Min(0.01f)] [SerializeField] float takeOffBlendSeconds = 0.3f;

        /// <summary>The spot he is sitting on (he follows it, e.g. the moving kayak).</summary>
        public Transform Perch { get; private set; }
        public bool IsMoving { get; private set; }

        Transform lookTarget;
        Vector3 bodyScale = Vector3.one;

        void Awake()
        {
            if (body != null) bodyScale = body.localScale;
        }

        void LateUpdate()
        {
            if (IsMoving || Perch == null) return;
            transform.position = Perch.position;
            FaceTarget();
        }

        public void SetLookTarget(Transform target) => lookTarget = target;

        public void Cry()
        {
            SoundCues.Raise(SoundCues.Gull);
            if (cry != null && cry.clip != null) SoundMix.Play(cry, SoundChannel.Effects);
        }

        /// <summary>Fly (high arc) or hop (low arc) onto a perch and stay there.</summary>
        public IEnumerator MoveTo(Transform perch, float seconds, float arcHeight)
        {
            gameObject.SetActive(true);

            // Sitting somewhere: take off first. He still follows his old perch meanwhile.
            bool tookOff = Perch != null && HasState(TakeOffState);
            if (tookOff)
            {
                animator.speed = 1f;
                animator.CrossFadeInFixedTime(TakeOffState, 0.2f, 0, 0f);
                yield return new WaitForSeconds(takeOffSeconds);
            }

            IsMoving = true;
            Perch = null;
            if (HasState(LandingState))
            {
                // Stretch the clip so the feet touch exactly when he arrives.
                animator.speed = landingTouchSeconds / Mathf.Max(0.1f, seconds);
                if (tookOff) animator.CrossFadeInFixedTime(LandingState, takeOffBlendSeconds * animator.speed, 0, 0f);
                else animator.Play(LandingState, 0, 0f);
            }

            Vector3 from = transform.position;
            Quaternion startRotation = transform.rotation;
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / seconds);
                Vector3 to = perch.position; // the perch may move (kayak)
                var p = Vector3.Lerp(from, to, k) + Vector3.up * (Mathf.Sin(k * Mathf.PI) * arcHeight);
                var dir = to - transform.position;
                dir.y = 0f;
                if (dir.sqrMagnitude > 1e-4f)
                {
                    var look = Quaternion.LookRotation(dir);
                    // The TakeOff clip already turns him, so hand the turn over smoothly.
                    transform.rotation = tookOff
                        ? Quaternion.Slerp(startRotation, look, t / takeOffBlendSeconds)
                        : look;
                }
                transform.position = p;
                yield return null;
            }

            if (animator != null) animator.speed = 1f; // he folds his wings, then the controller goes to Idle
            Settle(perch);
        }

        /// <summary>Jump straight to a perch (skip, returning players).</summary>
        public void SitOn(Transform perch)
        {
            gameObject.SetActive(true);
            Settle(perch);
            if (!HasState(IdleState)) return;
            animator.speed = 1f;
            animator.Play(IdleState, 0, 0f);
        }

        void Settle(Transform perch)
        {
            IsMoving = false;
            Perch = perch;
            if (body != null) body.localScale = bodyScale; // a skip may stop a ruffle half-way
            transform.position = perch.position;
            FaceTarget();
        }

        /// <summary>Quick shake of the body (GDD: "Sebastian ruffles his feathers").</summary>
        public IEnumerator Ruffle(float seconds = 0.8f)
        {
            if (body == null) yield break;
            Vector3 baseScale = bodyScale;
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                float s = 1f + Mathf.Sin(t * 40f) * 0.08f * (1f - t / seconds);
                body.localScale = new Vector3(baseScale.x * s, baseScale.y, baseScale.z * s);
                yield return null;
            }
            body.localScale = baseScale;
        }

        bool HasState(int state) =>
            animator != null && animator.isActiveAndEnabled && animator.runtimeAnimatorController != null
            && animator.HasState(0, state);

        void FaceTarget()
        {
            if (lookTarget == null) return;
            var dir = lookTarget.position - transform.position;
            dir.y = 0f;
            if (dir.sqrMagnitude > 1e-4f) transform.rotation = Quaternion.LookRotation(dir);
        }
    }
}

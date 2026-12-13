using System.Collections;
using CleanWaters.Core;
using UnityEngine;

namespace CleanWaters.Intro
{
    /// <summary>
    /// Sebastian's body in the scene (greybox gull for now, E's model later):
    /// flies in, lands on a spot, hops to another, ruffles his feathers, faces the player.
    /// All moves are short arcs driven from code (no Animator needed yet).
    /// </summary>
    public class SeagullActor : MonoBehaviour
    {
        [Tooltip("Gull cry when he arrives (D). Missing clip = silent.")]
        [SerializeField] AudioSource cry;
        [SerializeField] Transform body;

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
            IsMoving = true;
            Perch = null;
            gameObject.SetActive(true);
            Vector3 from = transform.position;
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / seconds);
                Vector3 to = perch.position; // the perch may move (kayak)
                var p = Vector3.Lerp(from, to, k) + Vector3.up * (Mathf.Sin(k * Mathf.PI) * arcHeight);
                var dir = to - transform.position;
                dir.y = 0f;
                if (dir.sqrMagnitude > 1e-4f) transform.rotation = Quaternion.LookRotation(dir);
                transform.position = p;
                yield return null;
            }
            SitOn(perch);
        }

        /// <summary>Jump straight to a perch (skip, returning players).</summary>
        public void SitOn(Transform perch)
        {
            gameObject.SetActive(true);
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

        void FaceTarget()
        {
            if (lookTarget == null) return;
            var dir = lookTarget.position - transform.position;
            dir.y = 0f;
            if (dir.sqrMagnitude > 1e-4f) transform.rotation = Quaternion.LookRotation(dir);
        }
    }
}

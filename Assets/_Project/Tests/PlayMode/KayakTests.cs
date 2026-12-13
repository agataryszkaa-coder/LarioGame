using System.Collections;
using System.Reflection;
using CleanWaters.Kayak;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CleanWaters.Tests
{
    /// <summary>
    /// Checks the boat brain and the blade push without a headset.
    /// These answer "does the code do what the plan says", not "does it feel good"
    /// (that needs the headset).
    /// </summary>
    public class KayakTests
    {
        KayakSettings settings;
        KayakMover mover;
        GameObject kayakGo;

        [SetUp]
        public void SetUp()
        {
            settings = ScriptableObject.CreateInstance<KayakSettings>();

            kayakGo = new GameObject("Test Kayak");
            kayakGo.SetActive(false);
            kayakGo.AddComponent<Rigidbody>();
            var box = kayakGo.AddComponent<BoxCollider>();
            box.size = new Vector3(0.6f, 0.3f, 4f);
            mover = kayakGo.AddComponent<KayakMover>();
            SetPrivate(mover, "settings", settings);
            kayakGo.SetActive(true);
        }

        [TearDown]
        public void TearDown()
        {
            Object.Destroy(kayakGo);
            Object.Destroy(settings);
        }

        [UnityTest]
        public IEnumerator LeftStroke_MovesForward_AndTurnsRight()
        {
            yield return Push(left: true, right: false, force: 120f, seconds: 0.8f);

            Assert.Greater(mover.ForwardSpeed, 0.2f, "should move forward");
            Assert.Greater(mover.TurnSpeed, 1f, "should turn right (positive yaw)");
        }

        [UnityTest]
        public IEnumerator RightStroke_TurnsLeft()
        {
            yield return Push(left: false, right: true, force: 120f, seconds: 0.8f);

            Assert.Greater(mover.ForwardSpeed, 0.2f);
            Assert.Less(mover.TurnSpeed, -1f, "should turn left (negative yaw)");
        }

        [UnityTest]
        public IEnumerator SlowsDown_WhenNobodyPaddles()
        {
            yield return Push(left: true, right: true, force: 150f, seconds: 1f);
            float peak = mover.ForwardSpeed;

            yield return new WaitForSeconds(4f);

            Assert.Less(mover.ForwardSpeed, peak * 0.4f);
        }

        [UnityTest]
        public IEnumerator Speed_IsCapped()
        {
            yield return Push(left: true, right: true, force: 600f, seconds: 4f);

            Assert.LessOrEqual(mover.Body.linearVelocity.magnitude, settings.maxSpeed + 0.25f);
        }

        [UnityTest]
        public IEnumerator Turn_IsCapped_At30DegreesPerSecond()
        {
            // Opposite pushes at the bow: pure spin.
            for (float t = 0f; t < 2f; t += Time.fixedDeltaTime)
            {
                Vector3 bow = kayakGo.transform.position + kayakGo.transform.forward * 1.8f;
                mover.AddPaddleForce(bow, kayakGo.transform.right * 800f);
                yield return new WaitForFixedUpdate();
                Assert.LessOrEqual(Mathf.Abs(mover.TurnSpeed), settings.maxTurnSpeed + 1f);
            }
        }

        [UnityTest]
        public IEnumerator SidewaysSliding_IsRemoved()
        {
            mover.Body.linearVelocity = kayakGo.transform.right * 2f;
            yield return new WaitForSeconds(1f);

            float sideways = Vector3.Dot(mover.Body.linearVelocity, kayakGo.transform.right);
            Assert.Less(Mathf.Abs(sideways), 0.1f);
        }

        [UnityTest]
        public IEnumerator SimpleMode_StickForward_DrivesToTargetSpeed()
        {
            for (float t = 0f; t < 3f; t += Time.deltaTime)
            {
                mover.SetSimpleDrive(new Vector2(0f, 1f));
                yield return null;
            }

            Assert.Greater(mover.ForwardSpeed, 1f);
            Assert.LessOrEqual(mover.ForwardSpeed, settings.maxSpeed + 0.05f);
        }

        [UnityTest]
        public IEnumerator Blade_PulledBackOnLeft_InWater_MovesForward_AndTurnsRight()
        {
            var blade = MakeBlade();
            yield return SweepBlade(blade, new Vector3(-1f, -0.2f, 0.6f), new Vector3(-1f, -0.2f, -0.6f), 0.5f);

            Assert.Greater(mover.ForwardSpeed, 0.1f);
            Assert.Greater(mover.TurnSpeed, 0.5f);
        }

        [UnityTest]
        public IEnumerator Blade_PushedForward_IsABackStroke()
        {
            var blade = MakeBlade();
            yield return SweepBlade(blade, new Vector3(-1f, -0.2f, -0.6f), new Vector3(-1f, -0.2f, 0.6f), 0.5f);

            Assert.Less(mover.ForwardSpeed, -0.1f, "back stroke should move the boat backwards");
            Assert.Less(mover.TurnSpeed, -0.5f, "back stroke on the left turns left");
        }

        [UnityTest]
        public IEnumerator Blade_AboveWater_DoesNothing()
        {
            var blade = MakeBlade();
            yield return SweepBlade(blade, new Vector3(-1f, 0.3f, 0.6f), new Vector3(-1f, 0.3f, -0.6f), 0.5f);

            Assert.Less(mover.Body.linearVelocity.magnitude, 0.01f);
        }

        [UnityTest]
        public IEnumerator Blade_TinyShake_IsIgnored()
        {
            var blade = MakeBlade();
            // 3 cm in 0.5 s = 0.06 m/s, below the threshold.
            yield return SweepBlade(blade, new Vector3(-1f, -0.2f, 0.015f), new Vector3(-1f, -0.2f, -0.015f), 0.5f);

            Assert.Less(mover.Body.linearVelocity.magnitude, 0.01f);
        }

        // ------------------------------------------------------------ helpers

        IEnumerator Push(bool left, bool right, float force, float seconds)
        {
            for (float t = 0f; t < seconds; t += Time.fixedDeltaTime)
            {
                Transform k = kayakGo.transform;
                if (left) mover.AddPaddleForce(k.position - k.right * 1.1f, k.forward * force);
                if (right) mover.AddPaddleForce(k.position + k.right * 1.1f, k.forward * force);
                yield return new WaitForFixedUpdate();
            }
        }

        PaddleBlade MakeBlade()
        {
            var go = new GameObject("Blade");
            go.transform.SetParent(kayakGo.transform, false);
            var blade = go.AddComponent<PaddleBlade>();
            blade.Init(mover);
            blade.SetActive(true);
            return blade;
        }

        /// <summary>Move the blade tip from a to b (kayak-local) over some seconds, like PaddleController would.</summary>
        IEnumerator SweepBlade(PaddleBlade blade, Vector3 fromLocal, Vector3 toLocal, float seconds)
        {
            // Place first, sample once so the first real sample has a "last position".
            blade.transform.position = kayakGo.transform.TransformPoint(fromLocal);
            blade.Sample(Time.deltaTime);
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                yield return null;
                float k = Mathf.Clamp01(t / seconds);
                blade.transform.position = kayakGo.transform.TransformPoint(Vector3.Lerp(fromLocal, toLocal, k));
                blade.Sample(Time.deltaTime);
            }
            // Let the last forces apply.
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
        }

        static void SetPrivate(object target, string field, object value)
        {
            var f = target.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.NotNull(f, $"field {field}");
            f.SetValue(target, value);
        }
    }
}

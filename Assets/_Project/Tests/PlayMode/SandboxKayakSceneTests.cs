using System.Collections;
using CleanWaters.Dialogue;
using CleanWaters.Kayak;
using CleanWaters.Trash;
using CleanWaters.UI;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace CleanWaters.Tests
{
    /// <summary>
    /// Loads the real Sandbox_Kayak scene and checks that the pieces are wired together:
    /// trash floats, autofocus outlines near items, picking lands items in the kayak,
    /// the event fires and the debug counter updates.
    /// </summary>
    public class SandboxKayakSceneTests
    {
        const string SceneName = "Sandbox_Kayak";

        KayakMover kayak;
        KayakCargo cargo;
        int collectedEvents;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            // No headset in CI/Linux: XR start-up may log errors we don't care about here.
            LogAssert.ignoreFailingMessages = true;

            yield return SceneManager.LoadSceneAsync(SceneName, LoadSceneMode.Single);
            yield return null;

            kayak = Object.FindFirstObjectByType<KayakMover>();
            cargo = Object.FindFirstObjectByType<KayakCargo>();
            collectedEvents = 0;
            TrashEvents.OnTrashCollected += CountEvent;
        }

        [TearDown]
        public void TearDown() => TrashEvents.OnTrashCollected -= CountEvent;

        void CountEvent(TrashItem _) => collectedEvents++;

        [UnityTest]
        public IEnumerator Scene_HasKayak_Paddle_AndTenTrashItems()
        {
            Assert.NotNull(kayak, "KayakMover");
            Assert.NotNull(cargo, "KayakCargo");
            Assert.NotNull(Object.FindFirstObjectByType<PaddleController>(), "PaddleController");
            Assert.AreEqual(10, TrashItem.Floating.Count, "Lecco test layout has 10 items");
            yield return null;
        }

        [UnityTest]
        public IEnumerator Sebastian_StartsTheIntro_WithSubtitles()
        {
            yield return null;
            var narrator = Narrator.Instance;
            Assert.NotNull(narrator, "Narrator in scene");
            Assert.AreEqual("SEB_INTRO_01", narrator.CurrentLineId);
            var view = Object.FindFirstObjectByType<SubtitleView>();
            Assert.IsTrue(view.IsShowing);
            StringAssert.Contains("Ce l'hai fatta", view.CurrentText);
            Assert.AreEqual("SEB_TUT_01", narrator.CurrentInstructionId);
        }

        [UnityTest]
        public IEnumerator KayakStaysStill_WhenNothingHappens()
        {
            Vector3 start = kayak.transform.position;
            yield return new WaitForSeconds(1f);
            Assert.Less(Vector3.Distance(start, kayak.transform.position), 0.01f);
            Assert.AreEqual(0f, kayak.transform.position.y, 0.001f, "kayak must not fall");
        }

        [UnityTest]
        public IEnumerator Autofocus_OutlinesOnlyNearbyTrash()
        {
            var target = TrashItem.Floating[0];
            Vector3 near = target.transform.position - kayak.transform.forward * 2f;
            near.y = 0f;
            kayak.Body.position = near;
            kayak.transform.position = near;

            yield return new WaitForSeconds(0.5f);

            Assert.IsTrue(target.IsFocused, "item 2 m away should be outlined");
            foreach (var item in TrashItem.Floating)
            {
                Vector3 d = item.transform.position - near;
                d.y = 0f;
                if (d.magnitude > 6f)
                    Assert.IsFalse(item.IsFocused, $"{item.name} is {d.magnitude:0.0} m away and should not be outlined");
            }
        }

        [UnityTest]
        public IEnumerator Picking_FliesItemIntoKayak_RaisesEvent_AndUpdatesCounter()
        {
            var item = TrashItem.Floating[0];
            int before = TrashItem.Floating.Count;

            Assert.IsTrue(cargo.TryCollect(item));
            Assert.AreEqual(TrashItem.State.Flying, item.CurrentState);
            Assert.IsFalse(item.CanBePicked, "a flying item cannot be picked twice");
            Assert.IsFalse(cargo.TryCollect(item));

            yield return new WaitForSeconds(1f);

            Assert.AreEqual(TrashItem.State.Stored, item.CurrentState);
            Assert.AreEqual(1, cargo.Count);
            Assert.AreEqual(1, collectedEvents);
            Assert.AreEqual(before - 1, TrashItem.Floating.Count);
            Assert.IsTrue(item.transform.IsChildOf(kayak.transform), "stored item moves with the kayak");

            var label = Object.FindFirstObjectByType<TrashCounterDebug>().GetComponent<TMP_Text>();
            Assert.AreEqual("1 / 10", label.text);
        }

        [UnityTest]
        public IEnumerator StoredItems_MoveWithTheKayak()
        {
            var item = TrashItem.Floating[0];
            cargo.TryCollect(item);
            yield return new WaitForSeconds(1f);

            Vector3 offset = kayak.transform.InverseTransformPoint(item.transform.position);
            kayak.Body.linearVelocity = kayak.transform.forward * 2f;
            yield return new WaitForSeconds(1f);

            Vector3 offsetAfter = kayak.transform.InverseTransformPoint(item.transform.position);
            Assert.Less(Vector3.Distance(offset, offsetAfter), 0.01f);
        }

        [UnityTest]
        public IEnumerator CollectingAllTen_GivesTenOfTen()
        {
            while (TrashItem.Floating.Count > 0)
                cargo.TryCollect(TrashItem.Floating[0]);

            yield return new WaitForSeconds(1f);

            Assert.AreEqual(10, cargo.Count);
            var label = Object.FindFirstObjectByType<TrashCounterDebug>().GetComponent<TMP_Text>();
            Assert.AreEqual("10 / 10", label.text);
        }
    }
}

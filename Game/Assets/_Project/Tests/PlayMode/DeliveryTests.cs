using System.Collections;
using System.Linq;
using System.Reflection;
using Cinema.Game;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.TestTools;

namespace Cinema.Tests.PlayMode
{
    public class DeliveryTests : PlayTestBase
    {
        [UnityTest]
        public IEnumerator Bodies_ExactlyOne_AllSixAcrossSeeds_ElderUsesGreyHair()
        {
            yield return LoadCinema();
            var prefab = CinemaGame.Instance.Spawner.Layout.CustomerPrefab;
            var seen = new System.Collections.Generic.HashSet<string>();
            for (int seed = 0; seed < 128; seed++)
            {
                var go = Object.Instantiate(prefab);
                var look = go.GetComponent<CustomerVisual>();
                typeof(CustomerVisual).GetMethod("Initialize", BindingFlags.Instance | BindingFlags.NonPublic)
                    .Invoke(look, new object[] { new System.Random(seed) });
                var bodies = go.GetComponentsInChildren<SkinnedMeshRenderer>(true);
                Assert.AreEqual(6, bodies.Length);
                Assert.AreEqual(1, bodies.Count(r => r.gameObject.activeSelf));
                Assert.AreSame(look.ActiveBody, bodies.Single(r => r.gameObject.activeSelf));
                seen.Add(look.ActiveBody.name);
                if (look.ActiveBody.name == "Customer_Elder")
                    Assert.IsTrue(look.Look.name.EndsWith("_E") || look.Look.name.EndsWith("_J"));
                foreach (var r in bodies)
                    foreach (var shape in new[] { "Happy", "Angry", "Sad", "Surprised", "Bored", "Blink", "MouthOpen" })
                        Assert.GreaterOrEqual(r.sharedMesh.GetBlendShapeIndex(shape), 0, r.name + "/" + shape);
                Object.Destroy(go);
            }
            Assert.AreEqual(6, seen.Count);
        }

        [UnityTest]
        public IEnumerator Drawer_RestartsAndReturnsToClosedPose()
        {
            yield return LoadCinema();
            var drawer = Object.FindFirstObjectByType<CashDrawer>();
            Assert.IsNotNull(drawer);
            Vector3 closed = drawer.transform.localPosition;
            drawer.Sale();
            yield return new WaitForSeconds(.2f);
            Assert.AreEqual(.16f, drawer.transform.localPosition.z - closed.z, .01f);
            drawer.Sale();
            yield return new WaitForSeconds(.2f);
            Assert.AreEqual(.16f, drawer.transform.localPosition.z - closed.z, .01f);
            yield return WaitUntil(() => Vector3.Distance(closed, drawer.transform.localPosition) < .001f, 1.2f, "drawer closes");
        }

        [UnityTest]
        public IEnumerator PlacingMopDuringUse_CancelsUseAndLeavesNoItemInBone()
        {
            yield return LoadCinema();
            var hand = Object.FindFirstObjectByType<Hand>();
            var who = Object.FindFirstObjectByType<Interactor>();
            var mop = Tool(ToolType.Mop);
            Assert.IsTrue(hand.TryTake(mop));
            var player = hand.GetComponent<PlayerController>();
            player.TeleportTo(CinemaGame.Instance.Spawner.Layout.FoyerSpots[12].position, 0);
            var dirt = Dirt.Spawn(player.transform.position + player.transform.forward * 1.4f);
            player.LookAt(dirt.transform.position);
            yield return null;
            Press(mouse.leftButton);
            var arms = hand.GetComponent<PlayerArms>();
            yield return WaitUntil(() => arms.Playing == "MopUse", 1, "mopping clip");
            mop.DropAt(mop.HomePosition, 90);
            Release(mouse.leftButton);
            Assert.IsNull(hand.Current);
            Assert.IsFalse(hand.UsePressed);
            Assert.IsFalse(mop.transform.IsChildOf(arms.Animator.transform));
            yield return WaitUntil(() => arms.Playing == "Empty", 1, "empty after placing mid clip");
            Assert.AreEqual(GameLayers.ToolIndex, mop.gameObject.layer);
        }

        [UnityTest]
        public IEnumerator Flashlight_BeamStaysAtLensAndFollowsCamera()
        {
            yield return LoadCinema();
            var hand = Object.FindFirstObjectByType<Hand>();
            var tool = Tool(ToolType.Flashlight);
            Assert.IsTrue(hand.TryTake(tool));
            var camera = hand.GetComponentInChildren<Camera>();
            var beam = tool.GetComponentInChildren<Light>();
            camera.transform.localRotation = Quaternion.Euler(24, 0, 0);
            yield return null; yield return null;
            Assert.Less(Vector3.Distance(tool.transform.TransformPoint(new Vector3(0, .045f, .16f)), beam.transform.position), .001f);
            Assert.Less(Vector3.Angle(camera.transform.forward, beam.transform.forward), .01f);
            Assert.IsFalse(hand.GetComponent<PlayerArms>().Animator.GetComponentsInChildren<Collider>().Any(c => c.enabled), "arms and held items cannot block rays");
        }

        [UnityTest]
        public IEnumerator Arms_ItemsUseBoneAndDeliveryGrip_ClipsFollowHeldItem()
        {
            yield return LoadCinema();
            var hand = Object.FindFirstObjectByType<Hand>();
            var arms = hand.GetComponent<PlayerArms>();
            Assert.IsNotNull(arms);
            Assert.IsFalse(arms.Animator.isHuman);
            Assert.AreEqual(Vector3.zero, arms.Animator.transform.localPosition);
            foreach (var skin in arms.Animator.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                Assert.IsTrue(skin.updateWhenOffscreen);
                Assert.AreEqual(UnityEngine.Rendering.ShadowCastingMode.Off, skin.shadowCastingMode);
            }
            Object.FindFirstObjectByType<BucketStack>().Interact(Object.FindFirstObjectByType<Interactor>());
            hand.Current.ReturnHome();
            foreach (var type in new[] { ToolType.Flashlight, ToolType.Mop, ToolType.RepairKit, ToolType.Bucket })
            {
                if (type == ToolType.Bucket)
                    Object.FindFirstObjectByType<BucketStack>().Interact(Object.FindFirstObjectByType<Interactor>());
                else Assert.IsTrue(hand.TryTake(HeldTool.All.First(t => t.Type == type)));
                var tool = hand.Current;
                Assert.AreEqual("HandAnchor", tool.transform.parent.name);
                Assert.IsTrue(tool.transform.IsChildOf(arms.Animator.transform));
                Vector3 position = type == ToolType.Flashlight ? new Vector3(0, -.045f, -.05f) :
                    type == ToolType.Mop ? new Vector3(-.10f, -.17f, .20f) :
                    type == ToolType.RepairKit ? new Vector3(0, -.20f, .04f) : new Vector3(-.12f, -.15f, .02f);
                Assert.Less(Vector3.Distance(position, tool.transform.localPosition), .001f);
                Vector3 euler = type == ToolType.Mop ? new Vector3(36, -8, 0) :
                    type == ToolType.RepairKit ? new Vector3(0, 170, 0) : Vector3.zero;
                Assert.Less(Quaternion.Angle(Quaternion.Euler(euler), tool.transform.localRotation), .01f);
                yield return WaitUntil(() => arms.Playing == "Hold" + type, 1, "hold clip " + type);
                tool.ReturnHome();
                yield return null;
                Assert.IsNull(hand.Current);
                Assert.IsFalse(tool != null && tool.transform.IsChildOf(arms.Animator.transform));
            }
            var pipeline = (UniversalRenderPipelineAsset)UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline;
            Assert.AreEqual(25, pipeline.shadowDistance);
            Assert.AreEqual(4, pipeline.shadowCascadeCount);
        }
    }
}

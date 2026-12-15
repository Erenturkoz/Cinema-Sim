using System.Collections;
using System.Linq;
using Cinema.Game;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Cinema.Tests.PlayMode
{
    public class FoyerModelTests : PlayTestBase
    {
        private static IEnumerator Open()
        {
            void Configure(Scene scene, LoadSceneMode mode)
            {
                var config = CinemaGame.Instance.Config;
                config.BaseCustomers = new[] { 1, 1, 1 };
                config.PopcornShare = 0;
                config.SpawnWindowSeconds = 0;
                config.PatienceSeconds = 120;
            }
            SceneManager.sceneLoaded += Configure;
            try { yield return LoadCinema(); }
            finally { SceneManager.sceneLoaded -= Configure; }
        }
        private static Transform[] Named(string name) => Object.FindObjectsByType<Transform>(FindObjectsSortMode.None)
            .Where(t => t.name == name).ToArray();
        private static Transform[] Models(string name) => Named(name).Where(t => t.parent != null && t.parent.name == "Visual").ToArray();

        private static Bounds BoundsOf(Transform root)
        {
            var renderers = root.GetComponentsInChildren<Renderer>();
            Assert.IsNotEmpty(renderers, root.name);
            Bounds bounds = renderers[0].bounds;
            foreach (var r in renderers.Skip(1)) bounds.Encapsulate(r.bounds);
            return bounds;
        }

        [UnityTest]
        public IEnumerator Delivery_AllPartsUseMeshes_StaticPartsSharePalette_AndRestOnSurfaces()
        {
            yield return Open();
            foreach (var entry in new[] { ("DoorFrame", 1), ("ToolShelf", 1), ("QueueRope", 4),
                ("Bench", 2), ("Plant", 2), ("PosterFrame", 12), ("PosterArt", 12), ("HallSign", 1), ("EntranceSign", 1) })
            {
                Transform[] parts = Models(entry.Item1);
                Assert.AreEqual(entry.Item2, parts.Length, entry.Item1);
                foreach (var part in parts)
                {
                    var renderers = part.GetComponentsInChildren<Renderer>();
                    Assert.IsNotEmpty(renderers);
                    Assert.IsTrue(renderers.All(r => r.gameObject.layer == LayerMask.NameToLayer("Ignore Raycast")), "new looks do not alter the navigation bake");
                    Assert.IsEmpty(part.GetComponentsInChildren<Collider>(), "model adds no collision");
                    Assert.IsTrue(renderers.All(r => r.gameObject.isStatic), part.name + " batches");
                    Assert.IsTrue(part.GetComponentsInChildren<MeshFilter>().All(f =>
                        f.sharedMesh.name != "Cube" && f.sharedMesh.name != "Sphere" && f.sharedMesh.name != "Cylinder"), part.name);
                    if (new[] { "ToolShelf", "QueueRope", "Bench", "Plant", "DoorFrame" }.Contains(part.name))
                        Assert.AreEqual(0, BoundsOf(part).min.y, .025f, part.name + " floor contact");
                    if (new[] { "ToolShelf", "QueueRope", "Bench", "Plant", "DoorFrame", "PosterFrame" }.Contains(part.name))
                        Assert.IsTrue(renderers.All(r => r.sharedMaterial.name == "M_CinemaProps"), part.name + " shared material");
                }
            }
            foreach (string old in new[] { "Leaf", "Plate", "Toggle", "Post", "Rail", "BenchSeat", "BenchBase", "Pot", "Leaves", "SignFrame" })
                Assert.IsEmpty(Named(old), "greybox leftover: " + old);
            Assert.IsNull(GameObject.Find("NavigationBakeProxies"), "bake-only geometry is removed before saving");
            Assert.AreEqual(1, Named("CarpetEntrance").Length);
            Assert.AreEqual(1, Named("CarpetHall").Length);
            var shelf = Models("ToolShelf").Single();
            Assert.AreEqual(1, BoundsOf(shelf).max.y, .02f);
            Assert.Greater(Vector3.Dot(shelf.forward, Vector3.back), .99f, "shelf opening faces the depot");
            var shelfCollider = Object.FindObjectsByType<BoxCollider>(FindObjectsSortMode.None).Single(c => c.name == "ToolShelf");
            Assert.Less(Vector3.Distance(new Vector3(3.5f, .5f, 23.55f), shelfCollider.bounds.center), .001f);
            Assert.Less(Vector3.Distance(new Vector3(5.2f, 1, .6f), shelfCollider.bounds.size), .001f);
            foreach (var tool in HeldTool.All.Where(t => t.Type != ToolType.Bucket))
                Assert.AreEqual(1, BoundsOf(tool.transform.Find("Visual")).min.y, .025f, tool.name + " on shelf");
        }

        [UnityTest]
        public IEnumerator Posters_FourLitTextures_FoyerFacing_NearDoorAndSeparated()
        {
            yield return Open();
            var posters = Models("PosterArt");
            var materials = posters.Select(t => t.GetComponentInChildren<Renderer>().sharedMaterial).Distinct().ToArray();
            Assert.AreEqual(4, materials.Length);
            CollectionAssert.AreEquivalent(new[] { "Poster_Space", "Poster_Love", "Poster_Monster", "Poster_Desert" },
                materials.Select(m => m.GetTexture("_BaseMap").name));
            Assert.IsTrue(materials.All(m => m.shader.name == "Universal Render Pipeline/Lit"));
            foreach (var frame in Models("PosterFrame"))
            {
                Bounds b = BoundsOf(frame);
                if (frame.position.z > 15)
                {
                    Assert.Less(frame.forward.z, -.99f);
                    Assert.AreEqual(15.85f, b.max.z, .005f, "north wall contact");
                }
                else if (frame.position.z < 1)
                {
                    Assert.Greater(frame.forward.z, .99f);
                    Assert.AreEqual(.15f, b.min.z, .005f, "south wall contact");
                }
                else if (frame.position.x < 1)
                {
                    Assert.Greater(frame.forward.x, .99f);
                    Assert.AreEqual(.15f, b.min.x, .005f, "west wall contact");
                }
                else
                {
                    Assert.Less(frame.forward.x, -.99f);
                    Assert.AreEqual(31.85f, b.max.x, .005f, "east wall contact");
                }
            }
            var nearHall = posters.Where(t => t.position.z > 15 && t.position.x > 20).OrderBy(t => t.position.x).ToArray();
            Assert.AreEqual(4, nearHall.Length);
            for (int i = 0; i < nearHall.Length; i++)
            {
                var art = nearHall[i];
                Assert.Less(art.forward.z, -.99f, "readable from foyer");
                Assert.Less(art.position.x + .6f, 29.4f, "doorway stays clear");
                if (i > 0) Assert.Greater(art.position.x - nearHall[i - 1].position.x, 1.2f);
            }
            foreach (string name in new[] { "HallSign", "EntranceSign" })
            {
                var sign = Models(name).Single();
                Assert.Less(sign.forward.z, -.99f);
                var mat = sign.GetComponentInChildren<Renderer>().sharedMaterial;
                if (name == "EntranceSign")
                {
                    Assert.IsFalse(mat.IsKeywordEnabled("_EMISSION"));
                    continue;
                }
                Assert.IsTrue(mat.IsKeywordEnabled("_EMISSION"));
                Assert.AreSame(mat.GetTexture("_BaseMap"), mat.GetTexture("_EmissionMap"));
                Assert.AreEqual(.8f, mat.GetColor("_EmissionColor").r, .001f);
            }
        }

        [UnityTest]
        public IEnumerator Switch_TiltTracksManualAndFilmLightState_UpIsOn()
        {
            yield return Open();
            var lights = Object.FindFirstObjectByType<LightSwitch>();
            Assert.IsNotNull(lights.Toggle);
            Assert.AreEqual(new Vector3(0, .10f, .024f), lights.Toggle.localPosition);
            lights.SetOn(true);
            Assert.Less(Quaternion.Angle(Quaternion.identity, lights.Toggle.localRotation), .01f);
            float FrontDepth(float y)
            {
                var parent = lights.Toggle.parent;
                var ray = new Ray(parent.TransformPoint(lights.Toggle.localPosition + new Vector3(0, y, .2f)), -parent.forward);
                float depth = float.NegativeInfinity;
                foreach (var mesh in lights.Toggle.GetComponentsInChildren<MeshFilter>())
                {
                    var probe = mesh.gameObject.AddComponent<MeshCollider>();
                    try
                    {
                        probe.sharedMesh = mesh.sharedMesh;
                        Physics.SyncTransforms();
                        if (probe.Raycast(ray, out var hit, .4f)) depth = Mathf.Max(depth, parent.InverseTransformPoint(hit.point).z);
                    }
                    finally { Object.DestroyImmediate(probe); }
                }
                Assert.IsFalse(float.IsNegativeInfinity(depth), "ray reaches the actual toggle face");
                return depth;
            }
            Assert.Greater(FrontDepth(.03f), FrontDepth(-.03f), "upper edge projects for up/on");
            lights.Interact(null);
            Assert.IsFalse(lights.On);
            Assert.Less(FrontDepth(.03f), FrontDepth(-.03f), "lower edge projects for down/off");
            lights.Interact(null);
            Assert.IsTrue(lights.On);
            Object.FindFirstObjectByType<HallDoor>().Interact(null);
            Assert.IsTrue(Object.FindFirstObjectByType<Cinema.Game.Projector>().TryStart());
            Assert.IsFalse(lights.On);
            Assert.AreEqual(CinemaGame.Instance.Config.LightSwitchOffDegrees, Mathf.DeltaAngle(0, lights.Toggle.localEulerAngles.x), .01f);
        }

        [UnityTest]
        public IEnumerator QueueClearanceAndDoor_ArePreserved_CustomerWalksThroughWithoutRecovery()
        {
            yield return Open();
            foreach (var rope in Models("QueueRope"))
            {
                Bounds b = BoundsOf(rope);
                float queueX = rope.position.x < 10 ? 5 : 18;
                Assert.GreaterOrEqual(Mathf.Min(Mathf.Abs(b.min.x - queueX), Mathf.Abs(b.max.x - queueX)), .709f,
                    "at least original 1.42 m gap between post edges");
                Assert.AreEqual(3.85f, rope.position.z, .001f);
            }
            var queueBoxes = Object.FindObjectsByType<BoxCollider>(FindObjectsSortMode.None)
                .Where(c => c.name == "QueuePostCollision" || c.name == "QueueRailCollision").ToArray();
            Assert.AreEqual(12, queueBoxes.Length);
            foreach (var boxCollider in queueBoxes)
            {
                float queueX = boxCollider.transform.position.x < 10 ? 5 : 18;
                Assert.AreEqual(.75f, Mathf.Abs(boxCollider.transform.position.x - queueX), .001f);
            }
            foreach (float queueX in new[] { 5f, 18f })
            {
                Assert.IsTrue(NavMesh.SamplePosition(new Vector3(queueX, 0, 1.5f), out var start, .1f, NavMesh.AllAreas));
                Assert.IsTrue(NavMesh.SamplePosition(new Vector3(queueX, 0, 6.2f), out var end, .1f, NavMesh.AllAreas));
                Assert.IsFalse(NavMesh.Raycast(start.position, end.position, out _, NavMesh.AllAreas), "straight queue lane stays walkable");
                foreach (float z in new[] { 1.5f, 3.85f, 6.2f })
                    Assert.IsFalse(Physics.CheckCapsule(new Vector3(queueX, .35f, z), new Vector3(queueX, 1.45f, z), .3f,
                        1 << 0, QueryTriggerInteraction.Ignore), "customer capsule fits without touching queue collision");
            }
            var door = Object.FindFirstObjectByType<HallDoor>();
            Assert.IsNotNull(door.transform.Find("Visual/HallDoor"));
            var box = door.GetComponent<BoxCollider>();
            Assert.AreEqual(new Vector3(.6f, 1.1f, 0), box.center);
            Assert.AreEqual(new Vector3(1.2f, 2.2f, .1f), box.size);
            var frame = Models("DoorFrame").Single();
            Assert.AreEqual(new Vector3(30, 0, 16), frame.position);
            // Test mesh geometry, rather than a combined frame AABB which also contains the empty opening.
            foreach (var mesh in frame.GetComponentsInChildren<MeshFilter>())
            {
                var probe = mesh.gameObject.AddComponent<MeshCollider>();
                try
                {
                    probe.sharedMesh = mesh.sharedMesh;
                    Physics.SyncTransforms();
                    foreach (float x in new[] { 29.405f, 29.7f, 30f, 30.3f, 30.595f })
                    foreach (float y in new[] { .05f, 1f, 2.19f })
                        Assert.IsFalse(probe.Raycast(new Ray(new Vector3(x, y, 15), Vector3.forward), out _, 2), "original 1.2 x 2.2 opening");
                }
                finally { Object.DestroyImmediate(probe); }
            }
            Quaternion frameRotation = frame.rotation;
            var spawner = CinemaGame.Instance.Spawner;
            yield return WaitUntil(() => spawner.TicketQueue.FrontReady, 30, "first ticket");
            var customer = spawner.TicketQueue.Front;
            Assert.IsTrue(customer.TryGiveTicket());
            yield return WaitUntil(() => customer.State == CustomerState.WaitingDoor, 20, "waiting at closed door");
            var agent = customer.GetComponent<NavMeshAgent>();
            Assert.IsTrue(agent.Warp(spawner.Layout.HallDoorWait.position));
            Assert.IsTrue(customer.GetComponent<CustomerMover>().MoveTo(spawner.Layout.HallDoorWait.position));
            yield return new WaitForSeconds(CinemaGame.Instance.Config.CustomerTakeSeconds + .1f);
            float originalSpeed = agent.speed;
            door.Interact(null);
            Assert.IsFalse(box.enabled);
            yield return new WaitForSeconds(.7f);
            Assert.AreEqual(-90, Mathf.DeltaAngle(0, door.transform.localEulerAngles.y), .5f);
            Assert.AreEqual(-CinemaGame.Instance.Config.DoorVisualClearanceDegrees,
                Mathf.DeltaAngle(0, door.transform.Find("Visual").localEulerAngles.y), .1f);
            foreach (var mesh in door.transform.Find("Visual").GetComponentsInChildren<MeshFilter>())
            {
                var probe = mesh.gameObject.AddComponent<MeshCollider>();
                try
                {
                    probe.sharedMesh = mesh.sharedMesh;
                    Physics.SyncTransforms();
                    foreach (float x in new[] { 29.455f, 29.7f, 30f, 30.3f, 30.595f })
                    foreach (float y in new[] { .05f, .5f, 1.05f, 1.65f, 2.18f })
                        Assert.IsFalse(probe.Raycast(new Ray(new Vector3(x, y, 15), Vector3.forward), out _, 2.5f),
                            "open model/tutamak preserves the previous 1.15 m visual clearance");
                }
                finally { Object.DestroyImmediate(probe); }
            }
            Assert.AreEqual(frameRotation, frame.rotation);
            yield return WaitUntil(() => customer.transform.position.z > 16.6f, 4, "walks through before recovery can warp");
            Assert.IsFalse(customer.GetComponent<CustomerMover>().Repathed);
            Assert.AreEqual(originalSpeed, agent.speed, .01f);
            door.Close();
            yield return null;
            Assert.IsFalse(door.IsOpen);
            Assert.IsTrue(box.enabled);
            Assert.Less(Quaternion.Angle(Quaternion.identity, door.transform.localRotation), .01f);
            Assert.Less(Quaternion.Angle(Quaternion.identity, door.transform.Find("Visual").localRotation), .01f);
        }
    }
}

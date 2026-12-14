using System.IO;
using System.Linq;
using Cinema.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Cinema.Tests.EditMode
{
    public class VisualImporterTests
    {
        private GameObject made;
        private string tempFolder;

        [TearDown]
        public void Cleanup()
        {
            if (made != null) Object.DestroyImmediate(made);
            if (tempFolder != null && Directory.Exists(tempFolder)) Directory.Delete(tempFolder, true);
        }

        /// <summary>A cube-shaped stand-in: pivot at the base centre of a box of the given size, or shifted.</summary>
        private GameObject Box(Vector3 size, float lift = 0)
        {
            made = new GameObject("Model");
            GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.DestroyImmediate(cube.GetComponent<Collider>());
            cube.transform.SetParent(made.transform, false);
            cube.transform.localScale = size;
            cube.transform.localPosition = new Vector3(0, size.y * 0.5f - lift, 0);
            return made;
        }

        [Test]
        public void Validate_AcceptsExpectedSize()
        {
            Assert.IsEmpty(VisualImporter.Validate(Box(new Vector3(0.81f, 0.90f, 0.64f)), "Seat"));
        }

        [Test]
        public void Validate_Reports_WrongScale()
        {
            // Seat expected 0.81 x 0.64 x 0.90: this one is twice as tall.
            var problems = VisualImporter.Validate(Box(new Vector3(0.81f, 1.80f, 0.64f)), "Seat");
            Assert.IsTrue(problems.Any(p => p.Contains("wrong scale") && p.Contains("height")), string.Join("|", problems));
        }

        [Test]
        public void Validate_Reports_PivotNotAtBase()
        {
            var problems = VisualImporter.Validate(Box(new Vector3(0.81f, 0.90f, 0.64f), lift: -0.45f), "Seat");
            Assert.IsTrue(problems.Any(p => p.Contains("pivot")), string.Join("|", problems));
        }

        [Test]
        public void UnknownName_IsReportedNotImported()
        {
            tempFolder = Path.Combine(Path.GetTempPath(), "cinema-import-" + System.Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempFolder);
            File.WriteAllText(Path.Combine(tempFolder, "Banana.fbx"), "not a model");
            var report = VisualImporter.ImportFolder(tempFolder);
            Assert.AreEqual(1, report.Count);
            StringAssert.StartsWith("unknown", report[0]);
            Assert.IsFalse(File.Exists("Assets/_Project/Art/CinemaAssets/Props/Banana.fbx"));
            Assert.IsEmpty(VisualImporter.Validate(Box(Vector3.one), "Banana").Where(p => !p.Contains("unknown")));
            Assert.IsNotEmpty(VisualImporter.Validate(Box(Vector3.one), "Banana"));
        }

        [Test]
        public void MissingModel_KeepsGreybox()
        {
            made = new GameObject("Root");
            var visual = new GameObject("Visual");
            visual.transform.SetParent(made.transform, false);
            var greybox = GameObject.CreatePrimitive(PrimitiveType.Cube);
            greybox.name = "Greybox";
            greybox.transform.SetParent(visual.transform, false);

            Assert.IsFalse(GreyboxModels.Swap(visual.transform, "NoSuchModel"));
            Assert.AreEqual(1, visual.transform.childCount);
            Assert.AreEqual("Greybox", visual.transform.GetChild(0).name);
        }

        [Test]
        public void ModelSwap_KeepsColliderAndScripts()
        {
            var root = new GameObject("Root");
            var collider = root.AddComponent<BoxCollider>();
            collider.center = new Vector3(0, 0.45f, 0);
            collider.size = new Vector3(0.8f, 0.9f, 0.64f);
            root.AddComponent<Cinema.Game.Seat>();
            var visual = new GameObject("Visual");
            visual.transform.SetParent(root.transform, false);
            GameObject.CreatePrimitive(PrimitiveType.Cube).transform.SetParent(visual.transform, false);

            GameObject model = Box(new Vector3(0.81f, 0.9f, 0.64f));
            model.transform.SetParent(null);
            Assert.IsTrue(GreyboxModels.Swap(visual.transform, model));

            Assert.AreSame(collider, root.GetComponent<BoxCollider>());
            Assert.AreEqual(new Vector3(0.8f, 0.9f, 0.64f), collider.size);
            Assert.IsNotNull(root.GetComponent<Cinema.Game.Seat>());
            Assert.AreEqual(1, visual.transform.childCount);
            Assert.IsNull(visual.GetComponentInChildren<Collider>(), "models bring no colliders");
            Object.DestroyImmediate(root);
        }

        [Test]
        public void Customer_IsValidHumanWithAllClipsAndSlots()
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Art/CinemaAssets/Customer/Customer.fbx");
            Assert.IsNotNull(model, "Customer.fbx is not imported");
            Assert.IsEmpty(VisualImporter.Validate(model, "Customer"));
        }

        [Test]
        public void DeliveredModels_PassValidation()
        {
            foreach (AssetSpec spec in VisualImporter.Table.Where(s => s.Kind == AssetKind.Model && s.Delivered))
            {
                var model = AssetDatabase.LoadAssetAtPath<GameObject>(VisualImporter.ProjectPath(spec));
                Assert.IsNotNull(model, spec.Name + " is not imported");
                Assert.IsEmpty(VisualImporter.Validate(model, spec.Name), spec.Name);
            }
        }

        [Test]
        public void Table_HasUniqueNamesAndEveryDeliveredFileExists()
        {
            Assert.AreEqual(VisualImporter.Table.Count, VisualImporter.Table.Select(s => s.Name).Distinct().Count());
            foreach (AssetSpec spec in VisualImporter.Table.Where(s => s.Delivered))
                Assert.IsTrue(File.Exists(VisualImporter.ProjectPath(spec)), spec.Name);
        }
    }
}

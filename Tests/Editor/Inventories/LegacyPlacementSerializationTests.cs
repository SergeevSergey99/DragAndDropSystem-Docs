using System.IO;
using NUnit.Framework;
using UDND.Core;
using UDND.Examples.ShapedItems;
using UDND.Inventories;
using UnityEditor;
using UnityEngine;

namespace UDND.Tests.Inventories
{
    [TestFixture]
    [Category("TopologyRegression")]
    public class LegacyPlacementSerializationTests
    {
        private const string GridFixtureGuid = "b9d93c14483248549067757880f1bdf3";
        private const string ShapeFixtureGuid = "6e5e61fb1fdd4eafbf773698f66e59fa";
        private string _temporaryFolder;

        [TearDown]
        public void RemoveImportedFixture()
        {
            if (!string.IsNullOrEmpty(_temporaryFolder))
            {
                Assert.IsTrue(AssetDatabase.DeleteAsset(_temporaryFolder),
                    "Failed to remove the temporary legacy fixture: " + _temporaryFolder);
                _temporaryFolder = null;
            }
        }

        [Test]
        public void V104GridPrefab_PreservesItsAuthoredDimensions()
        {
            var path = ImportFixture(GridFixtureGuid, "LegacyGrid.prefab");
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var inventory = root.GetComponent<UniversalInventory>();
                Assert.IsNotNull(inventory, "The original script GUID must still resolve.");
                Assert.IsTrue(inventory.UsesGridTopology, "This is a spatial inventory, not a slot list.");
                Assert.AreEqual(new GridTopology(8, 8), inventory.GridDimensions,
                    "The v1.0.4 _gridTopology dimensions must survive loading into the new configuration.");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        [Test]
        public void V104ComplexItem_PreservesItsOccupiedCells()
        {
            var path = ImportFixture(ShapeFixtureGuid, "LegacyAxe.asset");
            var item = AssetDatabase.LoadAssetAtPath<ComplexShapedItemExampleSO>(path);
            Assert.IsNotNull(item, "The original script GUID must still resolve.");
            Assert.AreEqual("Axe", item.ItemName);
            var shape = new ShapedItemAdapter(item).PlacementShape;
            CollectionAssert.AreEquivalent(new[]
            {
                new Vector2Int(0, 0), new Vector2Int(1, 0),
                new Vector2Int(0, 1), new Vector2Int(1, 1),
                new Vector2Int(1, 2)
            }, new RectGridTopology(8, 8).GetPlacementOffsets(shape, 0),
                "The old 2x3 Axe mask has five cells and an empty bottom-left cell.");
        }

        private string ImportFixture(string fixtureGuid, string fileName)
        {
            // Resolve by GUID so relocating the package does not break these tests. Keep the
            // legacy YAML as text: otherwise an editor save could upgrade the fixture itself
            // and turn a migration regression into a false pass.
            var fixturePath = AssetDatabase.GUIDToAssetPath(fixtureGuid);
            Assert.IsFalse(string.IsNullOrEmpty(fixturePath), "Missing legacy text fixture: " + fixtureGuid);
            var parent = Path.GetDirectoryName(fixturePath).Replace('\\', '/');
            var generatedPath = AssetDatabase.GenerateUniqueAssetPath(parent + "/TemporaryLegacyImport");
            var folderGuid = AssetDatabase.CreateFolder(parent, Path.GetFileName(generatedPath));
            _temporaryFolder = AssetDatabase.GUIDToAssetPath(folderGuid);
            Assert.IsFalse(string.IsNullOrEmpty(_temporaryFolder), "Could not create a fixture import folder.");
            var destination = _temporaryFolder + "/" + fileName;
            File.Copy(fixturePath, destination);
            AssetDatabase.ImportAsset(destination, ImportAssetOptions.ForceSynchronousImport);
            return destination;
        }
    }
}

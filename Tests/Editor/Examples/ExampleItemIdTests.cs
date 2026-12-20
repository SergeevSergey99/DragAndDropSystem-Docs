using System;
using System.Collections.Generic;
using NUnit.Framework;
using UDND.Core;
using UDND.Examples;
using UDND.Examples.Craft;
using UDND.Examples.General;
using UDND.Examples.ShapedItems;
using UDND.Examples.Trading;
using UnityEngine;
using Object = UnityEngine.Object;

namespace UDND.Tests.Examples
{
    public class ExampleItemIdTests
    {
        private readonly List<ScriptableObject> _assets = new List<ScriptableObject>();

        [TearDown]
        public void TearDown()
        {
            for (int i = 0; i < _assets.Count; i++)
                Object.DestroyImmediate(_assets[i]);
            _assets.Clear();
        }

        private static IEnumerable<TestCaseData> Adapters()
        {
            yield return Case<ItemExampleSO>(item => new ItemAdapterSoAdapter(item));
            yield return Case<ItemExampleWith3DSO>(item => new ItemAdapterSoWith3DAdapter(item));
            yield return Case<CraftItemSO>(item => new CraftItemAdapterAdapter(item));
            yield return Case<TradableItemSO>(item => new TradableSoAdapter(item));
            yield return Case<RectShapedItemExampleSO>(item => new ShapedItemAdapter(item));
        }

        private static TestCaseData Case<TItem>(Func<TItem, IItemAdapter> wrap) where TItem : ScriptableObject
        {
            Func<ScriptableObject> create = ScriptableObject.CreateInstance<TItem>;
            Func<ScriptableObject, IItemAdapter> wrapAsset = asset => wrap((TItem)asset);
            return new TestCaseData(create, wrapAsset).SetName($"{{m}}({typeof(TItem).Name})");
        }

        [TestCaseSource(nameof(Adapters))]
        public void SameAsset_GivesSameItemId(
            Func<ScriptableObject> create,
            Func<ScriptableObject, IItemAdapter> wrap)
        {
            var asset = Track(create());
            var first = wrap(asset);
            var second = wrap(asset);

            Assert.IsFalse(string.IsNullOrEmpty(first.ItemId));
            Assert.AreEqual(first.ItemId, second.ItemId);
        }

        [TestCaseSource(nameof(Adapters))]
        public void DifferentAssets_GiveDifferentItemIds(
            Func<ScriptableObject> create,
            Func<ScriptableObject, IItemAdapter> wrap)
        {
            var first = wrap(Track(create()));
            var second = wrap(Track(create()));

            Assert.AreNotEqual(first.ItemId, second.ItemId);
        }

        private ScriptableObject Track(ScriptableObject asset)
        {
            _assets.Add(asset);
            return asset;
        }
    }
}

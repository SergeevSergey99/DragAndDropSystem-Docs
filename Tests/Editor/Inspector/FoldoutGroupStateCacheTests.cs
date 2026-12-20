using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UDND.Tools.Inspector;
using UnityEngine;

namespace UDND.Tests.Inspector
{
    public class FoldoutGroupStateCacheTests
    {
        public sealed class Target : ScriptableObject { }

        private readonly List<Object> _targets = new List<Object>();
        private MethodInfo _get;
        private MethodInfo _set;

        [SetUp]
        public void SetUp()
        {
            var cache = Assembly.Load("UDND.Editor").GetType("UDND.Tools.Inspector.Editor.FoldoutGroupStateCache", true);
            _get = cache.GetMethod("Get");
            _set = cache.GetMethod("Set");
        }

        [TearDown]
        public void TearDown()
        {
            for (int i = 0; i < _targets.Count; i++)
                Object.DestroyImmediate(_targets[i]);
            _targets.Clear();
        }

        [Test]
        public void UnknownGroup_StartsFromAttributeDefault()
        {
            var target = CreateTarget();

            Assert.IsTrue(Get(target, "Expanded", true));
            Assert.IsFalse(Get(target, "Collapsed", false));
        }

        [Test]
        public void State_IsKeptPerTarget()
        {
            var first = CreateTarget();
            var second = CreateTarget();

            Set(first, "Group", false);

            Assert.IsFalse(Get(first, "Group", true));
            Assert.IsTrue(Get(second, "Group", true));
        }

        [Test]
        public void State_IsKeptPerGroup()
        {
            var target = CreateTarget();

            Set(target, "First", false);

            Assert.IsFalse(Get(target, "First", true));
            Assert.IsTrue(Get(target, "Second", true));
        }

        [Test]
        public void NullTarget_HasItsOwnState()
        {
            var target = CreateTarget();
            string group = nameof(NullTarget_HasItsOwnState);

            Set(null, group, false);

            Assert.IsFalse(Get(null, group, true));
            Assert.IsTrue(Get(target, group, true));
        }

        private Target CreateTarget()
        {
            var target = ScriptableObject.CreateInstance<Target>();
            _targets.Add(target);
            return target;
        }

        private bool Get(Object target, string group, bool expanded)
            => (bool)_get.Invoke(null, new object[] { target, new FoldoutGroupAttribute(group, expanded) });

        private void Set(Object target, string group, bool expanded)
            => _set.Invoke(null, new object[] { target, group, expanded });
    }
}

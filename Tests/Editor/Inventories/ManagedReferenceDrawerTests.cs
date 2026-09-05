using System;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UDND.Tools.Inspector;

namespace UDND.Tests.Inventories
{
    public class ManagedReferenceDrawerTests
    {
        public sealed class Host : ScriptableObject
        {
            [SerializeReference, ManagedReferencePicker] public Value first = new Value();
            [SerializeReference, ManagedReferencePicker] public Value second = new Value();
            [SerializeReference, ManagedReferencePicker] public ExactBase exact = new ExactChild();
            [SerializeReference, ManagedReferencePicker] public InheritedBase inherited = new InheritedChild();
        }

        [Serializable] public class Value { public int number; }
        [Serializable] public class ExactBase { public int number; }
        [Serializable] public class ExactChild : ExactBase { }
        [Serializable] public class InheritedBase { public int number; }
        [Serializable] public class InheritedChild : InheritedBase { }

        [CustomPropertyDrawer(typeof(Value))]
        public class ValueDrawer : PropertyDrawer
        {
            public override float GetPropertyHeight(SerializedProperty property, GUIContent label) => 75f;
        }

        // Inheritance must be decided per registration, not by another attribute on this drawer.
        [CustomPropertyDrawer(typeof(ExactBase), false)]
        [CustomPropertyDrawer(typeof(InheritedBase), true)]
        public class MultipleTargetsDrawer : ValueDrawer { }

        private Host _host;
        private SerializedObject _serialized;
        private Type _helper;

        [SetUp]
        public void SetUp()
        {
            _host = ScriptableObject.CreateInstance<Host>();
            _serialized = new SerializedObject(_host);
            _helper = Assembly.Load("UDND.Editor").GetType("UDND.Tools.Inspector.Editor.ManagedReferenceTypeDrawers", true);
        }

        [TearDown]
        public void TearDown()
        {
            _serialized.Dispose();
            UnityEngine.Object.DestroyImmediate(_host);
        }

        private object Drawer(SerializedProperty property)
        {
            var args = new object[] { property, null };
            _helper.GetMethod("TryGetDrawer").Invoke(null, args);
            return args[1];
        }

        [Test]
        public void FieldsAndInspectorsHaveIndependentDrawerInstances()
        {
            var first = Drawer(_serialized.FindProperty("first"));
            Assert.IsNotNull(first);
            Assert.AreSame(first, Drawer(_serialized.FindProperty("first")));
            Assert.AreNotSame(first, Drawer(_serialized.FindProperty("second")));
            using var anotherInspector = new SerializedObject(_host);
            Assert.AreNotSame(first, Drawer(anotherInspector.FindProperty("first")));
        }

        [Test]
        public void ReplacingValueDoesNotReuseItsDrawerState()
        {
            var property = _serialized.FindProperty("first");
            var before = Drawer(property);
            property.managedReferenceValue = new Value();
            _serialized.ApplyModifiedProperties();
            Assert.AreNotSame(before, Drawer(_serialized.FindProperty("first")));
        }

        [Test]
        public void InheritanceUsesTheMatchingRegistration()
        {
            Assert.IsNull(Drawer(_serialized.FindProperty("exact")));
            Assert.IsNotNull(Drawer(_serialized.FindProperty("inherited")));
        }

#if !ODIN_INSPECTOR
        [Test]
        public void PickerReservesHeaderAboveCustomDrawer()
        {
            var pickerType = _helper.Assembly.GetType("UDND.Tools.Inspector.Editor.ManagedReferencePickerPropertyDrawer", true);
            var picker = (PropertyDrawer)Activator.CreateInstance(pickerType);
            Assert.AreEqual(75f + EditorGUIUtility.singleLineHeight + EditorGUIUtility.standardVerticalSpacing,
                picker.GetPropertyHeight(_serialized.FindProperty("first"), GUIContent.none));
        }
#endif
    }
}

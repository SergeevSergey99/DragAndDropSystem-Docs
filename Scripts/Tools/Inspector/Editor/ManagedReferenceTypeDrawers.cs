using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using UnityEditor;
using UnityEngine;

namespace UDND.Tools.Inspector.Editor
{
    /// <summary>
    /// Finds the <see cref="PropertyDrawer"/> a managed reference's concrete type declares for itself.
    ///
    /// The managed-reference picker draws its own header — label, type name, type menu, list controls —
    /// and then has to render the value's body. Enumerating the value's child properties is the easy
    /// way to do that and is wrong for any type that brings a drawer of its own: the fields appear but
    /// everything the drawer adds is silently dropped. A footprint data record is exactly that case, and
    /// its clickable cell sheet is the whole point of the type.
    ///
    /// Handing the property back to <see cref="EditorGUI.PropertyField(Rect, SerializedProperty, bool)"/>
    /// is not an option: the picker attribute is still on the field, so Unity would resolve the picker
    /// again and recurse. The type's drawer is therefore instantiated and invoked directly.
    /// </summary>
    internal static class ManagedReferenceTypeDrawers
    {
        // Drawers may retain field state. Never share an instance (or a failure) across properties.
        // The weak owner also releases the cache when an inspector's SerializedObject is collected.
        private static readonly ConditionalWeakTable<SerializedObject, Dictionary<string, DrawerEntry>> Drawers =
            new ConditionalWeakTable<SerializedObject, Dictionary<string, DrawerEntry>>();

        private sealed class DrawerEntry
        {
            public object Value;
            public PropertyDrawer Drawer;
        }

        private static Dictionary<Type, (Type drawer, bool children)> _drawerTypesByTargetType;

        /// <summary>
        /// The drawer declared for the property's current value, or null when the value has none and
        /// the caller should fall back to walking its children.
        /// </summary>
        public static bool TryGetDrawer(SerializedProperty property, out PropertyDrawer drawer)
        {
            drawer = null;
            if (property == null || property.propertyType != SerializedPropertyType.ManagedReference)
                return false;

            var valueType = property.managedReferenceValue?.GetType();
            if (valueType == null)
                return false;

            var entries = Drawers.GetOrCreateValue(property.serializedObject);
            var value = property.managedReferenceValue;
            if (!entries.TryGetValue(property.propertyPath, out var entry) ||
                !ReferenceEquals(entry.Value, value))
            {
                entry = new DrawerEntry { Value = value, Drawer = CreateDrawer(valueType) };
                entries[property.propertyPath] = entry;
            }
            drawer = entry.Drawer;
            return drawer != null;
        }

        /// <summary>
        /// Height the type's own drawer wants, or -1 when there is no such drawer. A drawer that
        /// throws is treated as absent so a broken third-party drawer degrades to the field list
        /// instead of breaking the whole inspector.
        /// </summary>
        public static float GetHeight(SerializedProperty property, GUIContent label)
        {
            if (!TryGetDrawer(property, out var drawer))
                return -1f;

            try
            {
                return drawer.GetPropertyHeight(property, label);
            }
            catch (ExitGUIException)
            {
                throw;
            }
            catch (Exception exception)
            {
                Disable(property, exception);
                return -1f;
            }
        }

        /// <summary>Draws the value with its own drawer. Returns false if it has none, or threw.</summary>
        public static bool TryDraw(Rect position, SerializedProperty property, GUIContent label)
        {
            if (!TryGetDrawer(property, out var drawer))
                return false;

            try
            {
                drawer.OnGUI(position, property, label);
                return true;
            }
            catch (ExitGUIException)
            {
                // Raised by controls that restart the layout; it must travel, not be swallowed.
                throw;
            }
            catch (Exception exception)
            {
                Disable(property, exception);
                return false;
            }
        }

        private static void Disable(SerializedProperty property, Exception exception)
        {
            var valueType = property.managedReferenceValue?.GetType();
            if (Drawers.TryGetValue(property.serializedObject, out var entries) &&
                entries.TryGetValue(property.propertyPath, out var entry))
                entry.Drawer = null;

            Debug.LogWarning(
                $"[UDND] Drawer for {valueType?.Name ?? "managed reference"} failed and was ignored; " +
                $"falling back to its fields. {exception.GetType().Name}: {exception.Message}");
        }

        private static PropertyDrawer CreateDrawer(Type valueType)
        {
            var drawerType = FindDrawerType(valueType);
            if (drawerType == null)
                return null;

            try
            {
                // The drawer is constructed by hand, so Unity has not populated its fieldInfo or
                // attribute. Drawers that read those are the reason every call above is guarded.
                return Activator.CreateInstance(drawerType) as PropertyDrawer;
            }
            catch (Exception)
            {
                return null;
            }
        }

        private static Type FindDrawerType(Type valueType)
        {
            EnsureScanned();

            for (var type = valueType; type != null; type = type.BaseType)
            {
                if (!_drawerTypesByTargetType.TryGetValue(type, out var registration))
                    continue;

                // An exact match always applies; an inherited one only if it opted into children.
                if (type == valueType || registration.children)
                    return registration.drawer;
            }

            return null;
        }

        private static void EnsureScanned()
        {
            if (_drawerTypesByTargetType != null)
                return;

            _drawerTypesByTargetType = new Dictionary<Type, (Type drawer, bool children)>();
            foreach (var drawerType in TypeCache.GetTypesWithAttribute<CustomPropertyDrawer>())
            {
                if (!typeof(PropertyDrawer).IsAssignableFrom(drawerType))
                    continue;

                foreach (var attribute in drawerType.GetCustomAttributes(typeof(CustomPropertyDrawer), false))
                {
                    var targetType = GetTargetType(attribute as CustomPropertyDrawer);
                    // Attribute drawers are Unity's business; only drawers bound to a value type can
                    // stand in for the child list.
                    if (targetType == null || typeof(PropertyAttribute).IsAssignableFrom(targetType))
                        continue;

                    _drawerTypesByTargetType[targetType] = (drawerType, UsesForChildren(attribute));
                }
            }
        }

        private static FieldInfo _targetTypeField;
        private static FieldInfo _useForChildrenField;

        private static Type GetTargetType(CustomPropertyDrawer attribute)
        {
            if (attribute == null)
                return null;

            _targetTypeField ??= typeof(CustomPropertyDrawer)
                .GetField("m_Type", BindingFlags.Instance | BindingFlags.NonPublic);
            return _targetTypeField?.GetValue(attribute) as Type;
        }

        private static bool UsesForChildren(object attribute)
        {
            _useForChildrenField ??= typeof(CustomPropertyDrawer)
                .GetField("m_UseForChildren", BindingFlags.Instance | BindingFlags.NonPublic);
            return _useForChildrenField?.GetValue(attribute) is true;
        }
    }
}

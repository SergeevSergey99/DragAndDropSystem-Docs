using UnityEngine;

namespace UDND.Examples.ShapedItems
{
    /// <summary>
    /// What every shaped item has: a name and an icon. How much room it takes is left to the
    /// concrete types, because the two answer it differently and neither should carry the other's
    /// field: <see cref="RectShapedItemExampleSO"/> states a size,
    /// <see cref="ComplexShapedItemExampleSO"/> draws a mask per lattice.
    ///
    /// Authoring data only. Turning any of it into a footprint the inventory understands is
    /// <see cref="ShapedItemAdapter"/>'s job, and it is the only place in the example that knows the
    /// placement system exists.
    ///
    /// This base exists so one inventory binding can seed both kinds from a single list.
    /// </summary>
    public abstract class ShapedItemExampleSO : ScriptableObject
    {
        [SerializeField] private string _itemName;
        [SerializeField] private Sprite _icon;

        public string ItemName => string.IsNullOrEmpty(_itemName) ? name : _itemName;
        public Sprite Icon => _icon;
    }
}

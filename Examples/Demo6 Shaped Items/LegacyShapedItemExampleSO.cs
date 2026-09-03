namespace UDND.Examples.ShapedItems
{
    /// <summary>
    /// Compatibility type for plain ShapedItemExampleSO assets from v1.0.4. This script retains
    /// that concrete type's original MonoScript GUID; the shared base is now abstract. Deriving
    /// from the current rectangle preserves the old width/height fields and adapter behavior
    /// without rewriting user assets or their GUIDs on import.
    /// </summary>
    public sealed class LegacyShapedItemExampleSO : RectShapedItemExampleSO
    {
    }
}

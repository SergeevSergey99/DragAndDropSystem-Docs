namespace UDND.Inventories
{
    /// <summary>
    /// Cell shape of an inventory's placement grid. Both kinds index their slots row-major and
    /// share the whole placement pipeline; they differ in how a footprint covers neighbouring cells
    /// and in how many steps a full turn takes (4 for squares, 6 for hexes).
    /// </summary>
    public enum PlacementGridKind
    {
        Rectangular = 0,
        Hexagonal = 1
    }
}

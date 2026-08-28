namespace UDND.Inventories
{
    /// <summary>
    /// Cell shape of an inventory's placement grid, as it was authored before the lattice became a
    /// serialized reference. Superseded by <see cref="PlacementTopologyProviderBase"/>, which can
    /// also describe lattices this enum has no name for; it survives only so that inventories saved
    /// against it keep their cell shape when they are next loaded.
    /// </summary>
    public enum PlacementGridKind
    {
        Rectangular = 0,
        Hexagonal = 1
    }
}

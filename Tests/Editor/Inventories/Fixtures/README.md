# Placement regression fixtures

These fixtures preserve the serialization format shipped in **v1.0.4**
(commit `b30c20ea56641240e030d38a792af7faa63aca69`), before hex inventory support.

- `V1_0_4Grid.prefab.txt`: minimal prefab using the inventory script GUID,
  `_useGridTopology`, and `_gridTopology` fields from Demo6's 8x8 inventory
  (component `782000759` in `Examples/Demo6 Shaped Items/Shaped Items.unity`).
  The unrelated canvas, slots, strategies and demo references are omitted.
  Its slot container points to the fixture's own RectTransform.
- `V1_0_4Axe.asset.txt`: the release's
  `Examples/Demo6 Shaped Items/SO/ComplexShapes/Axe ComplexShapedItemExampleSO.asset`,
  with the icon reference cleared to remove the artwork dependency. The script GUID,
  dimensions and mask are unchanged: five occupied cells in a 2x3 sheet.

The `.txt` extension is intentional: Unity must not reserialize the golden input
into the current schema. The tests locate it by GUID, import a temporary copy as a
prefab or asset, and delete that copy in teardown. They require neither Git nor a
fixed package installation path. Do not regenerate these fixtures with current types
or replace them with JSON overwrites: the native Unity import is part of the test.

## Tests

Both `LegacyPlacementSerializationTests` and `TopologyRegressionTests` have the
`TopologyRegression` category. They assert the intended behavior and are ordinary,
enabled EditMode tests. They are expected to fail until the defects are fixed;
do not invert the assertions to make the broken behavior pass.

Run them from Unity Test Runner's EditMode tab, or add
`-runTests -testPlatform EditMode -testCategory TopologyRegression` to a Unity
batchmode command with the project's `-projectPath` and an explicit `-testResults`
XML output path. Do not combine `-quit` with `-runTests`.

Coverage:
- legacy inventory dimensions and the complete legacy item mask;
- explicit rect-to-hex drop anchoring in all four offset layouts;
- all four quarter-turn transitions of an independent rect footprint variant;
- existing adapter invalidation after row/column sheet layout changes;
- allocation-free warmed coordinate queries through rect and hex configuration wrappers.

Allocation tests use Unity's `GC.Alloc` recorder, with an allocating positive control
and an allocation-free raw-topology control. They do not require string interning or
a particular implementation of `Fingerprint`.

These are regression tests for existing behavior, not an implementation of a triangle
topology or a test of authoring UI/documentation.

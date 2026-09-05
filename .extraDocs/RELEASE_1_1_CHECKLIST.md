# 1.1 release verification

Updated: 2026-09-06. These are preparation notes; no release tag or publication was created.

## Completed

- Full Unity 6000.0.68f1 EditMode run: **459 passed, 0 failed, 0 skipped**.
  Runtime, editor, examples and test assemblies compiled in this run.
- Six new regression cases cover live topology/dimension changes, target-aware shapes and
  orientation projection, drawer isolation/replacement, inherited registrations and picker height.
- Changelog and custom topology documentation describe the configuration-change behavior.
- Layout validation is diagnostic only; it does not synchronize or mutate settings.
- Future stack/geometry/inspector proposals are in [POST_1_1_IDEAS.md](POST_1_1_IDEAS.md).

## Manual checks before publishing

- Inspect managed-reference fields and lists in the standard Inspector: custom drawer body below
  the picker, expand/collapse, type replacement, list reorder, Undo/Redo and multiple inspectors.
- Repeat relevant Inspector checks with Odin installed. The automated run does not certify Odin.
- Test a clean import/compile on Unity 2021.3 LTS, the declared minimum. Only Unity 6 was run here.
- Visually check Demo6 square/hex drag, rotation, clipped preview, swap and Validate Layout messages.

## Accepted limitations

- No migration of old scene dimensions or Demo6 item assets: there are no released users to migrate.
- Runtime topology changes retain anchor indices; they do not repack items that no longer fit.
  Those placements are warned about and skipped as before. DataBinding reload preserves external data.
- Managed-reference type drawers are still constructed by the compatibility helper, without Unity's
  fieldInfo/attribute initialization. State is now isolated per property/inspector, and registrations
  respect their own inheritance flag. Native drawer dispatch remains a separate follow-up.

The XML/log for this run are in the local temp directory as `udnd-release-tests.xml` and
`udnd-release-tests.log`; they are not package assets.

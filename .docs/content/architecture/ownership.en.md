# What The Asset Owns

The most common integration question is some version of *"do I hand my items over to this
thing, or does it work on top of what I already have?"*

It works on top. The asset owns the interface and the movement of items through it. Your
data stays where it is, in the form it is already in.

## The division

| Belongs to you | Belongs to the asset |
|---|---|
| The items themselves — a list, a dictionary, a save file, a server response | Slots, drag visuals, hover and drop feedback |
| What an item *is*: name, icon, stats, rarity, whatever your game needs | Which slot an item is in, and what happens when the player moves it |
| When items are created, destroyed, saved and loaded | Stacking, swapping, splitting, quick transfer, multi-selection |
| The rules of your game | Enforcing the rules you declare, and refusing drops that break them |

Two classes sit on the line between the columns:

- an **adapter** (`IItemAdapter`) — one per item, holding a reference to your data and
  exposing an id, an icon and a name
- a **data binding** — one per inventory, telling the system where your items live and
  writing changes back when the player moves something

## Your data is the source of truth

The asset never copies your items into a storage of its own. When a transfer commits, the
binding calls back into your data — `AddToData` on the receiving side, `RemoveFromData` on
the sending side — and the UI is a view of the result.

The one rule that follows: **when you change your data yourself, tell the UI**. Adding an
item from a loot script, loading a save, granting a quest reward — none of that passes
through the asset, so call `ReloadUI()` on the binding afterwards. A UI that shows stale
items almost always means a data change that skipped this step.

## Can I keep my own inventory system?

Yes, if it owns data. Point a data binding at it, write an adapter for its item type, and
you keep your item definitions, stack rules, saving and networking exactly as they are —
the asset only draws them and moves them around.

It can conflict if the other system also owns *dragging*: a second drag-and-drop manager,
its own pointer handling on the slots, or its own UI event routing. Two managers fighting
over the same pointer is the one combination that does not work. Everything else — item
definitions, inventory containers, persistence — coexists fine.

## What the asset deliberately does not do

- define what an item is, or generate item assets
- save or load anything
- decide how many of an item you own; it shows what your data says
- create or destroy your item objects, beyond calling your binding when a transfer commits

If you need one of those, it lives in your project, and the binding is where the two meet.

See also:

- [Data Binding](data-binding.md) — lifecycle, overrides and extension points
- [Binding Templates](binding-templates.md) — ready-made bindings for common data shapes
- [Quick Start](../getting-started/quick-start.md) — the smallest working setup

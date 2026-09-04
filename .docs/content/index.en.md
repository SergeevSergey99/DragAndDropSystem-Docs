# Introduction

A Unity asset for adding inventory and drag-and-drop systems to any project with any
kind of data.

It solves tasks such as:

- displaying data in inventory UI
- moving items between inventories
- stacking, swap, and quick transfer
- synchronizing UI changes with your game data
- adding checks and rules for whether transfer is allowed
- creating custom inventory actions
- context menu
- multi-selection and multi-transfer
- working with complex-shaped items

It works for simple UI inventories and equipment scenarios, as well as more complex
logic such as trading and server-side validation.

## How It Fits Together

Two small classes connect your game to the asset, and they divide the work like this:

- **the adapter** says *"here is how to show one of my items"*
- **the data binding** says *"here is where my items live, and what to do when one moves"*
- **everything between those two** — dragging, stacking, swapping, transfers, rules,
  events — is the asset's job

Your data stays where it is. The asset never takes ownership of it and never asks you to
store items in its own format: your list, dictionary, save file or server response remains
the single source of truth, and the data binding is a two-way bridge to it.

```mermaid
flowchart LR
    Inventory@{ shape: rounded, label: "<b>Universal Inventory</b>\nhandles UI states, transfers, and item distribution across slots" }

    Slot@{ shape: rounded, label: "<b>Universal Slot</b>\nContains an adapter and item count in the slot" }

    Adapter@{ shape: rounded, label: "<b>IItem Adapter</b>\nStores a reference to item data" }
    style Adapter fill:#FF44

    Binding@{ shape: rounded, label: "<b>Data Binding</b><br/>syncs your data with UI" }
    style Binding fill:#FF44

    Data@{ shape: rounded, label: "Your data models" }

    Inventory --> Slot
    Slot --> Adapter
    Binding <--> Data
    Inventory <--> Binding
```

!!! info Do I have to use ScriptableObjects?
    No. Every demo defines items as `ScriptableObject` because that is the easiest thing to
    ship inside an example scene, not because the asset needs it. A plain C# class, a
    runtime model, a row loaded from a server — anything works, as long as an adapter can
    hand the system an id, an icon and a name for it.

The two classes are covered step by step in [Quick Start](getting-started/quick-start.md),
and in more depth in [Data Binding](architecture/data-binding.md).

## What This Asset Is

This is not just a set of UI slots. Unlike many alternatives that require your data to
match a specific type, it lets you visualize almost any data in an inventory:

- `ScriptableObject`
- runtime models
- lists, dictionaries, and fixed fields
- different representations of the same item in different inventories

The key idea is that the visual inventory is separated from your game model.

The system has many extension points, so it can grow gradually:

- start with a simple backpack and chest
- reserve some slots for equipment
- add rules that block dragging from or dropping into a slot under certain conditions
- convert item types between inventories
- implement trading, crafting, server checks, and similar logic

The asset is designed not only for quick start, but also for scaling without rewriting
the whole inventory logic.

!!! warning Price of flexibility
    Accepting any data type means the asset cannot guess how to read yours. For your own
    types you write the two classes above: usually one small adapter and one data binding.
    The more complex your data model, the thicker that layer — but dragging, swapping,
    stacking, transfers and event flow stay the asset's job.

For common data shapes — a list, a list with remembered positions, a fixed set of named
slots, an amount per entry — a template data binding is already provided, so the binding
comes down to four short overrides. See
[Binding Templates](architecture/binding-templates.md).

## Dependencies

- Required package: `Unity.ugui`
- Optional package: `com.unity.inputsystem`

The base asset compiles and works without `com.unity.inputsystem`.
The new Input System is required only for features built around `InputAction`.
Pointer/navigation modality tracking also works in legacy-input projects.

## Subsystems

| Subsystem | Where to read |
|---|---|
| Displaying data in inventory | [Data Binding](architecture/data-binding.md), [Binding Templates](architecture/binding-templates.md) |
| Transfer between inventories | [Transfer Pipeline](architecture/transfer-pipeline.md) |
| Drop areas | [Drop Areas](architecture/drop-areas.md) |
| Rule system | [Rules](architecture/rules.md) |
| Configurable actions and input bindings | [Input and Interaction](systems/interaction.md) |
| Auto-transfer | [Transfer Pipeline](architecture/transfer-pipeline.md) |
| Multi-selection and multi-transfer | [Selection](systems/selection.md) |
| Context menu | [Context Menu](systems/context-menu.md) |
| Filtering and sorting | [Filter and Sort](systems/filter-sort.md) |
| Tooltip example | [Tooltips](systems/tooltips.md) |
| Type conversion during transfer | [Item Conversion](architecture/item-conversion-cookbook.md) |
| Nested inventory example | [Demo5 Containers](examples/demo5-containers.md) |
| Grid inventories, multi-cell and hex items | [Grids and Shaped Items](systems/grids.md) |
| Cell shapes of your own | [Custom Lattices](architecture/custom-topologies.md) |
| Complex-shaped item example | [Demo6 Shaped Items](examples/demo6-shaped-items.md) |

See also:

- [Quick Start](getting-started/quick-start.md) — first working inventory
- [What The Asset Owns](architecture/ownership.md) — what stays yours, and what the asset takes over
- [Examples](examples/index.md) — overview of all 6 demos and their architecture
- [Data Binding](architecture/data-binding.md) — where to write sync, rules, and business hooks
- [Upgrading](reference/upgrading.md) — what changed in 1.1 and what to do about it
- [Feedback](more/feedback.md) — where to report bugs, ideas, and integration issues

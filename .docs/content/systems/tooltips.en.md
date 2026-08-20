# Tooltips

Tooltips --- popup cards with item information that appear when hovering the cursor over an inventory slot. The system is optional and only works if `TooltipManager` is present in the scene.

---

## How It Works

```mermaid
flowchart TD
    A["Hovered cursor\nover slot"] --> B{"Slot\nnot empty?"}
    B -->|No| Z["Show\nnothing"]
    B -->|Yes| C["Wait for delay"]
    C --> D["Create tooltip\nfrom prefab"]
    D --> E["Fill in:\nicon + name +\ndescription"]
    E --> F["Position\naccounting for\nscreen edges"]

```

The system automatically adapts the tooltip position: if the card does not fit on the right --- it shows on the left, if it does not fit below --- it shows above. The cursor is never overlapped by the card.

---

## Setup

1. **Add `TooltipManager`** to the scene. Assign the Canvas and tooltip prefab.
2. **Configure parameters** in the inspector:
    - `Show Delay` --- delay before appearing (default 0.5 sec).
    - `Offset` --- offset from the cursor.
    - `Anchor` --- anchor to the cursor or to a slot corner.
3. **Make sure** that the slots have a `SlotInputAdapter` component --- it generates hover events.

---

## Standard Tooltip

The built-in `DefaultTooltipView` shows:

- **Icon** of the item (`IItemAdapter.Icon`)
- **Name** (`IItemAdapter.DisplayName`)
- **Description** (if the item implements `IDescribable`)
- **Fade animation** for appearing and disappearing (configurable)

`IDescribable` here is an optional adapter extension for UI.
The core inventory does not depend on it. See [Optional Interfaces](../reference/optional-interfaces.md) for details.

By default, the package uses regular `UnityEngine.UI.Text` components, so there is no hard dependency on TextMeshPro.

If TextMeshPro is installed (package `com.unity.textmeshpro`, or `com.unity.ugui` 2.0+), the asmdefs raise the `UDND_TMP` define and every UI component exposes an extra TMP field next to its `Text` field, suffixed with `TMP` — for example `_itemNameTextTMP` and `_itemDescriptionTextTMP` on `DefaultTooltipView`, `_countTextTMP` on `UniversalSlot` and the drag visuals, `labelTMP` on the menus. Both fields work in parallel: assign the one you use (or both) in the Inspector and the component writes the text into every assigned label.

---

## Custom Tooltip

Create your own class by inheriting from `BaseTooltipView`:

```csharp
using UnityEngine.UI;

public class RPGTooltipView : BaseTooltipView
{
    [SerializeField] private Text _nameText;
    [SerializeField] private Text _statsText;
    [SerializeField] private Image _rarityBorder;

    public override void SetContent(IItemAdapter item)
    {
        _nameText.text = item.DisplayName;

        if (item is IDescribable describable)
            _statsText.text = describable.Description;

        if (item is IFilterable filterable)
            _rarityBorder.color = GetRarityColor(filterable.Rarity);
    }
}
```

A custom tooltip gets TMP the same way: declare the TMP field under `#if UDND_TMP` next to the regular `Text` field, exactly as the built-in UI views do.

Assign your prefab in `TooltipManager` instead of the default one.

---

## Positioning

| Mode | Description |
|------|-------------|
| **Cursor** | Tooltip follows the cursor (updated every frame), but still avoids overlapping the hovered slot |
| **SlotPivot** | Tooltip is anchored to a normalized point inside the hovered slot (`Pivot`: 0,0 = bottom-left; 1,1 = top-right) |

In all modes, adaptive flipping works: if the card goes beyond the screen boundaries or overlaps the hovered slot, it automatically chooses a better side.

---

## Class Reference

| Class | Role |
|-------|------|
| `TooltipManager` | Manages the tooltip lifecycle |
| `BaseTooltipView` | Base class for the view (inherit for custom ones) |
| `DefaultTooltipView` | Standard implementation: icon + name + description |
| `IDescribable` | Example of an optional adapter interface for UI descriptions |

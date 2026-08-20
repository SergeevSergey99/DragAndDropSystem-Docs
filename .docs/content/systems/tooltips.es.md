# Tooltips

Los tooltips son tarjetas emergentes con información del item que aparecen al pasar el cursor sobre un slot del inventario. El sistema es opcional y solo funciona si `TooltipManager` está presente en la escena.

---

## Cómo funciona

```mermaid
flowchart TD
    A["Hovered cursor\nover slot"] --> B{"Slot\nnot empty?"}
    B -->|No| Z["Show\nnothing"]
    B -->|Yes| C["Wait for delay"]
    C --> D["Create tooltip\nfrom prefab"]
    D --> E["Fill in:\nicon + name +\ndescription"]
    E --> F["Position\naccounting for\nscreen edges"]

```

El sistema adapta automáticamente la posición del tooltip: si la tarjeta no cabe a la derecha, se muestra a la izquierda; si no cabe debajo, se muestra arriba. El cursor nunca queda tapado por la tarjeta.

---

## Configuración

1. **Añade `TooltipManager`** a la escena. Asígnale el Canvas y el prefab del tooltip.
2. **Configura parámetros** en el inspector:
    - `Show Delay` — retraso antes de aparecer (por defecto 0.5 s).
    - `Offset` — desplazamiento respecto al cursor.
    - `Anchor` — anclaje al cursor o a una esquina del slot.
3. **Asegúrate** de que los slots tienen un componente `SlotInputAdapter`: es quien genera los hover events.

---

## Tooltip estándar

La implementación integrada `DefaultTooltipView` muestra:

- **Icon** del item (`IItemAdapter.Icon`)
- **Name** (`IItemAdapter.DisplayName`)
- **Description** (si el item implementa `IDescribable`)
- **Fade animation** al aparecer y desaparecer (configurable)

Aquí `IDescribable` es una extensión opcional del adapter para la UI.
El inventario principal no depende de ello. Consulta [Optional Interfaces](../reference/optional-interfaces.md) para más detalles.

Por defecto, el paquete usa componentes `UnityEngine.UI.Text` normales, así que no hay dependencia fuerte con TextMeshPro.

Si TextMeshPro está instalado (paquete `com.unity.textmeshpro`, o `com.unity.ugui` 2.0+), los asmdef activan el define `UDND_TMP` y cada componente de UI expone un campo TMP adicional junto a su campo `Text`, con el sufijo `TMP`: por ejemplo `_itemNameTextTMP` e `_itemDescriptionTextTMP` en `DefaultTooltipView`, `_countTextTMP` en `UniversalSlot` y en los visuales de arrastre, `labelTMP` en los menús. Ambos campos funcionan en paralelo: asigna en el Inspector el que uses (o los dos) y el componente escribe el texto en todas las etiquetas asignadas.

---

## Tooltip personalizado

Crea tu propia clase heredando de `BaseTooltipView`:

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

Un tooltip propio consigue TMP igual: declara el campo TMP bajo `#if UDND_TMP` junto al campo `Text` normal, tal como hacen las vistas integradas.

Asigna tu prefab en `TooltipManager` en lugar del prefab por defecto.

---

## Posicionamiento

| Modo | Descripción |
|------|-------------|
| **Cursor** | El tooltip sigue al cursor (se actualiza cada frame), pero evita solaparse con el slot hovered |
| **SlotPivot** | El tooltip se ancla a un punto normalizado dentro del slot hovered (`Pivot`: 0,0 = esquina inferior izquierda; 1,1 = esquina superior derecha) |

En todos los modos funciona el adaptive flipping: si la tarjeta sale de los límites de la pantalla o se solapa con el slot hovered, el manager elige un lado más adecuado.

---

## Referencia de clases

| Clase | Rol |
|-------|------|
| `TooltipManager` | Gestiona el lifecycle del tooltip |
| `BaseTooltipView` | Clase base de la vista (hereda de ella para crear la tuya) |
| `DefaultTooltipView` | Implementación estándar: icono + nombre + descripción |
| `IDescribable` | Ejemplo de interface opcional del adapter para descripciones de UI |


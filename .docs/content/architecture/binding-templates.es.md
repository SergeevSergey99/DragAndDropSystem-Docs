# Binding Templates

Esta página describe las plantillas ya preparadas de las que hereda tu DataBinding. Cada plantilla implementa automáticamente la carga de UI, el manejo de eventos add/remove y la sincronización de datos; tú solo necesitas definir unos pocos métodos primitivos.

Para una visión general de DataBinding y su papel dentro del pipeline, consulta [Data Binding](data-binding.md).

---

## Qué plantilla elegir

```mermaid
flowchart TD
    A["What data structure\nbacks your inventory?"] --> B{"Dynamic list?"}
    B -->|Yes| I{"One entry per item,\nor an amount per entry?"}
    I -->|One per item| C["ListInventoryDataBinding\nBackpack, chest, loot"]
    I -->|Amount per entry| J["StackedListInventoryDataBinding\nItem + count rows"]
    B -->|No| D{"Slots with numeric index?"}
    D -->|Yes| E["SlotIndexedInventoryDataBinding\nHotbar, slot array"]
    D -->|No| F{"Need to persist\nshape/anchor/orientation?"}
    F -->|Yes| G["PlacementInventoryDataBinding\nShaped items, grid"]
    F -->|No| H["MappedSlotInventoryDataBinding\nEquipment, named slots"]
```

| Plantilla | Estructura de datos | Patrón de sync | Cuándo usarla |
|---|---|---|---|
| `ListInventoryDataBinding` | Lista dinámica, una entrada por objeto | Por adapter (cada adapter por separado) | Mochila, cofre, loot, comerciante |
| `StackedListInventoryDataBinding` | Lista dinámica con una cantidad por entrada | Por stack (todo el stack movido de una vez) | Filas `{Objeto, Cantidad}`, listas de recursos |
| `SlotIndexedInventoryDataBinding` | Array/dict por índice | Por slot, con lista de adapters | Hotbar, array de slots de equipamiento |
| `MappedSlotInventoryDataBinding` | Propiedades con nombre | Por slot + validación por slot | Equipamiento del personaje (cabeza, cuerpo, arma) |
| `PlacementInventoryDataBinding` | Colocaciones con anchor/orientation | Por colocación, con todas las instancias del item | Items con forma, inventarios grid |

---

## ListInventoryDataBinding

Para inventarios donde los datos se almacenan como una **lista**: `List<T>`, array, colección de base de datos.

### Qué implementar

```csharp
public class BackpackBinding : ListInventoryDataBinding<ItemSO, ItemSOAdapter>
{
    [SerializeField] private List<ItemSO> _items;

    // 1. De dónde leer los datos al cargar la UI
    protected override IReadOnlyList<ItemSO> GetItems() => _items;

    // 2. Cómo crear un adapter a partir de un elemento de datos
    protected override ItemSOAdapter CreateAdapter(ItemSO item) => new(item);

    // 3. Cómo añadir a los datos (se llama por CADA adapter del stack)
    protected override void AddToData(ItemSOAdapter adapter) => _items.Add(adapter.Data);

    // 4. Cómo eliminar de los datos (se llama por CADA adapter del stack)
    protected override void RemoveFromData(ItemSOAdapter adapter) => _items.Remove(adapter.Data);
}
```

### Cómo funciona automáticamente

**Al cargar** (`ReloadUI`): itera `GetItems()`, crea un adapter por cada elemento y lo añade a la UI.

**Al añadir un item** (drag & drop): itera todos los adapters del stack y llama a `AddToData` para cada uno:

```
Stack of 3 items → AddToData(adapter[0]), AddToData(adapter[1]), AddToData(adapter[2])
```

**Al eliminar un item**: mismo patrón, `RemoveFromData` para cada adapter.

!!! note "Why per-adapter?"
    Cada adapter dentro de un stack puede contener datos runtime únicos (número de serie, timestamp de compra). El procesamiento por adapter garantiza que las instancias exactas se añadan y eliminen de tus datos.

---

## StackedListInventoryDataBinding

Para el caso muy habitual en que tu lista **no** guarda una entrada por objeto, sino un objeto
junto con una cantidad:

```csharp
[Serializable]
public struct ItemEntry
{
    public ItemSO Item;
    public int Count;      // {Tabla de madera, 33}, {Mineral de hierro, 12}
}
```

`ListInventoryDataBinding` espera 33 entradas separadas para 33 tablas. Esta plantilla espera una
entrada que dice 33, la expande en un único stack en la UI y te devuelve stacks completos cuando el
jugador mueve algo.

### Qué implementar

```csharp
public class ResourcesBinding : StackedListInventoryDataBinding<ItemSO, ItemSOAdapter>
{
    [SerializeField] private List<ItemEntry> _entries;

    // 1. Tus filas, cada una como datos más cuántos hay
    protected override IEnumerable<StackedItemData<ItemSO>> GetStacks()
    {
        foreach (var entry in _entries)
            yield return new StackedItemData<ItemSO>(entry.Item, entry.Count);
    }

    // 2. Cómo crear un adapter a partir de un elemento de datos
    protected override ItemSOAdapter CreateAdapter(ItemSO item) => new(item);

    // 3. El stack movido llega entero: la cantidad es adapters.Count
    protected override void AddToData(IReadOnlyList<ItemSOAdapter> adapters)
    {
        var item = adapters[0].Data;
        int index = _entries.FindIndex(entry => entry.Item == item);
        if (index < 0)
            _entries.Add(new ItemEntry { Item = item, Count = adapters.Count });
        else
            _entries[index] = new ItemEntry
            {
                Item = item,
                Count = _entries[index].Count + adapters.Count
            };
    }

    // 4. Lo mismo, a la inversa
    protected override void RemoveFromData(IReadOnlyList<ItemSOAdapter> adapters)
    {
        var item = adapters[0].Data;
        int index = _entries.FindIndex(entry => entry.Item == item);
        if (index < 0)
            return;

        int left = _entries[index].Count - adapters.Count;
        if (left > 0)
            _entries[index] = new ItemEntry { Item = item, Count = left };
        else
            _entries.RemoveAt(index);
    }
}
```

`StackedItemData<TData>` tiene dos constructores: `(item, count)` cuando todas las unidades son
los mismos datos, y `(IReadOnlyList<TData> items)` cuando las unidades de un stack son instancias
distintas que aun así deben mostrarse como un solo stack.

### Qué hace automáticamente

**Al cargar** (`ReloadUI`): cada entrada se convierte en un stack, que puede repartirse entre varios
slots si supera el tamaño máximo de stack del inventario.

**Al añadir o eliminar**: se llama **una vez por stack movido**, no una vez por unidad — así que
`adapters.Count` es la cantidad y tus datos conservan su forma `{Objeto, Cantidad}` en lugar de
expandirse en filas individuales.

### Diferencia con la plantilla de lista

| | `ListInventoryDataBinding` | `StackedListInventoryDataBinding` |
|---|---|---|
| Forma de los datos | una entrada por objeto | una entrada por tipo de objeto, con cantidad |
| Llamadas a `AddToData` | una por unidad | una por stack movido |
| Cantidad | número de entradas coincidentes | `adapters.Count` en una sola llamada |

Requiere una estrategia de stacking en el inventario (`StackableItemStrategy` o
`SeparableStacksStrategy`) y valores de `ItemId` coincidentes; si no, cada unidad acabará en su
propio slot.

---

## SlotIndexedInventoryDataBinding

Para inventarios donde los datos están ligados a **slots por índice numérico**: array de tamaño fijo, diccionario `int → Item`.

### Qué implementar

```csharp
public class HotbarBinding : SlotIndexedInventoryDataBinding<ItemSO, ItemSOAdapter>
{
    [SerializeField] private ItemSO[] _slots = new ItemSO[8];

    // 1. Qué slots están ocupados (omitir vacíos)
    protected override IEnumerable<(int index, IReadOnlyList<ItemSO> items)> GetOccupiedSlots()
    {
        for (int i = 0; i < _slots.Length; i++)
            if (_slots[i] != null)
                yield return (i, new[] { _slots[i] });
    }

    // 2. Cómo crear un adapter a partir de un elemento de datos
    protected override ItemSOAdapter CreateAdapter(ItemSO item) => new(item);

    // 3. Cómo escribir datos en un slot (lista completa de adapters del stack)
    protected override void AddToSlotData(int index, IReadOnlyList<ItemSOAdapter> adapters)
        => _slots[index] = adapters[0].Data;

    // 4. Cómo limpiar datos del slot (lista completa de adapters del stack)
    protected override void RemoveFromSlotData(int index, IReadOnlyList<ItemSOAdapter> adapters)
        => _slots[index] = null;
}
```

### Cómo funciona automáticamente

**Al cargar**: itera `GetOccupiedSlots()`, crea un adapter para cada item de `items`, construye un stack y lo añade a la UI en el índice de slot correspondiente.

**Al añadir/quitar**: se llama **una sola vez** para todo el stack y pasa todos los typed adapters de ese stack:

```
Stack of 3 items into slot #2 → AddToSlotData(2, adapters[0..2])
```

Esto conserva los datos de cada instancia dentro del stack. Si tres items parecen iguales pero tienen datos runtime distintos, el binding recibe los tres adapters.

### Diferencia con la plantilla List

| | List | SlotIndexed |
|---|---|---|
| Sync | Por adapter | Una llamada por slot con lista de adapters |
| Identidad del slot | Ninguna | Índice numérico |
| Tamaño | Dinámico | Normalmente fijo |

---

## MappedSlotInventoryDataBinding

Para inventarios donde cada slot es una **propiedad con nombre separada** con su propia lógica de lectura, escritura y validación. Soporta tanto items individuales como stacks: ambos tipos de slot pueden mezclarse dentro del mismo `CreateBindingMap()`.

### Qué implementar

```csharp
public class EquipmentBinding : MappedSlotInventoryDataBinding<ItemModel, ItemModelAdapter>
{
    [SerializeField] private UniversalSlot _weaponSlot;
    [SerializeField] private UniversalSlot _armorSlot;
    [SerializeField] private UniversalSlot _potionSlot;
    [SerializeField] private CharacterData _data;

    // 1. Mapa declarativo: slot → cómo leer, escribir, limpiar y validar
    protected override Dictionary<BaseSlot, SlotBinding<ItemModel, ItemModelAdapter>> CreateBindingMap() => new()
    {
        // Single item (simple constructor)
        [_weaponSlot] = new(
            get: () => _data.Weapon,
            set: adapter => _data.Weapon = adapter.Model,
            clear: () => _data.Weapon = null,
            canDrop: adapter => adapter.Model.Type == ItemType.Weapon
                ? RuleResult.Success()
                : RuleResult.Failure("Weapons only")),

        [_armorSlot] = new(
            get: () => _data.Armor,
            set: adapter => _data.Armor = adapter.Model,
            clear: () => _data.Armor = null),

        // Stacking slot (list constructor)
        [_potionSlot] = new(
            getAll: () => _data.Potions,
            add: adapters => _data.AddPotions(adapters),
            remove: adapters => _data.RemovePotions(adapters),
            clear: () => _data.ClearPotions(),
            canDrop: adapter => adapter.Model.Type == ItemType.Potion
                ? RuleResult.Success()
                : RuleResult.Failure("Potions only")),
    };

    // 2. Cómo crear un adapter a partir de un elemento de datos (para ReloadUI)
    protected override ItemModelAdapter CreateAdapter(ItemModel item) => new(item);
}
```

### Cómo funciona automáticamente

**Al cargar**: itera todas las entradas de `BindingMap`, llama a `GetAll()` para cada slot. Para cada item de la lista crea un adapter separado y los ensambla en un `ItemStack` mediante `ItemStack.TryCreate()`.

**Al añadir un item**: filtra del stack los adapters de tipo `TAdapter`, encuentra el binding del slot objetivo y llama a `Add(adapter_list)`.

**Al eliminar un item**: del mismo modo filtra adapters, encuentra el binding del slot de origen y llama a `Remove(adapter_list)`.

**En la comprobación de CanDrop/CanStartDrag**: llama automáticamente a `CanDrop(adapter)` / `CanStartDrag(adapter)` para el slot objetivo/origen usando `PrimaryAdapter`, si se ha proporcionado un validador.

### Dos constructores de SlotBinding

**Simple**: para items individuales (un item por slot):

```csharp
new SlotBinding<TData, TAdapter>(
    get: () => ...,              // read current value (TData)
    set: adapter => ...,         // write via adapter (TAdapter)
    clear: () => ...,            // clear
    canDrop: adapter => ...      // optional: validation on drop (TAdapter)
)
```

Internamente `get/set/clear` se envuelven dentro de la API basada en listas: `GetAll` devuelve un array de un solo elemento, `Add` llama a `set(adapters[0])` y `Remove` llama a `clear()`.

**Stacking**: para varios items idénticos dentro de un slot:

```csharp
new SlotBinding<TData, TAdapter>(
    getAll: () => ...,           // all items in the slot (IReadOnlyList<TData>)
    add: adapters => ...,        // add adapters (IReadOnlyList<TAdapter>)
    remove: adapters => ...,     // remove adapters (IReadOnlyList<TAdapter>)
    clear: () => ...,            // full clear
    canDrop: adapter => ...      // optional: validation on drop (TAdapter)
)
```

`add`/`remove` reciben las instancias concretas de adapter del stack. Igual que en `ListInventoryDataBinding`, esto te permite trabajar con datos de instancia individuales sin un paso intermedio de `ExtractData`.

!!! note "Both types in one BindingMap"
    Ambos constructores producen el mismo `SlotBinding<TData, TAdapter>`. Pueden mezclarse libremente dentro de un único diccionario; la clase base siempre trabaja a través de la API unificada basada en listas.

`canDrop` y `canStartDrag` son opcionales en ambos constructores. Si no se definen, el slot acepta cualquier cosa que supere las demás rules.

### Diferencia respecto a SlotIndexed

| | SlotIndexed | MappedSlot |
|---|---|---|
| Identidad del slot | Índice numérico | Referencia a objeto `BaseSlot` |
| Datos del slot | Mismo patrón para todos | `get/set/clear` individual por slot |
| Validación | Compartida mediante override de `CanDrop` | `canDrop` / `canStartDrag` individual por slot |
| Stacks | Mediante lista de adapters del slot | Mediante API basada en listas (cada adapter individualmente) |
| Número de slots | Puede ser grande | Normalmente < 10 |

---

## PlacementInventoryDataBinding

Para inventarios que necesitan persistir no solo el slot, sino también la colocación del item: anchor, orientation, celdas cubiertas y forma del item.

Normalmente se usa para items con forma, inventarios de grid y cualquier sistema donde un item puede ocupar varias celdas.

### Qué implementar

```csharp
public class ShapedItemsBinding
    : PlacementInventoryDataBinding<ItemModel, ItemModelAdapter>
{
    [SerializeField] private List<MyPlacementModel> _placements;

    protected override IEnumerable<PlacementData<ItemModel>> GetPlacements()
    {
        foreach (var placement in _placements)
            yield return new PlacementData<ItemModel>(
                placement.Items,
                placement.AnchorIndex,
                placement.Orientation);
    }

    protected override ItemModelAdapter CreateAdapter(ItemModel item) => new(item);
    protected override ItemModel ExtractData(ItemModelAdapter adapter) => adapter.Model;

    protected override void AddPlacementData(
        PlacementCommitContext<ItemModel, ItemModelAdapter> context)
    {
        _placements.Add(new MyPlacementModel(
            context.Data,
            context.AnchorIndex,
            context.Orientation));
    }

    protected override void RemovePlacementData(
        PlacementCommitContext<ItemModel, ItemModelAdapter> context)
    {
        RemovePlacementAt(context.AnchorIndex);
    }
}
```

### Qué cambió en la API actual

`PlacementData<TData>` ahora guarda `Items`, la lista completa de instancias del item en la colocación.

`PlacementCommitContext<TData, TAdapter>` ahora expone:

- `Data` — datos de cada adapter en el stack transferido
- `Adapters` — todos los typed adapters del stack transferido
- `PrimaryData` / `Adapter` — el primer item, solo como comodidad para casos de un solo item

Usa `context.Data` cuando un stack puede contener instancias distintas. Usa `PrimaryData` solo cuando el slot realmente guarda un item o tus items son completamente homogéneos.

---

## Clase base: InventoryDataBindingBase

Todas las plantillas heredan de `InventoryDataBindingBase`. Normalmente no heredas de ella directamente, pero conviene saber qué métodos virtuales están disponibles para override:

| Método | Por defecto | Cuándo sobreescribir |
|---|---|---|
| `CanStartDrag(context, entry)` | `Success` | Bloquear coger items de este inventario |
| `CanDrop(context, entry)` | `Success` | Añadir comprobaciones de drop (MappedSlot lo sobrescribe automáticamente) |
| `CanSwap(args)` | `Success` | Validación extra de swap |
| `OnSwapCompleted(args)` | No-op | Reaccionar a un swap completado |
| `OnDropCompletedFrom(context)` | No-op | Reaccionar después de un drop completado donde este inventario fue el **source** |
| `OnDropCompletedTo(context)` | No-op | Reaccionar después de un drop completado donde este inventario fue el **target** |
| `CreateItemConverter()` | `null` | Conversión de items entre inventarios con formatos distintos |

El manejo de drop sobre slot ocupado ya no es un método virtual de `InventoryDataBindingBase`. Implementa `IPreRuleOccupiedSlotDropHandler` o `IPostRuleOccupiedSlotDropHandler` en tu binding. Consulta [Interfaces opcionales](../reference/optional-interfaces.md).

También hay métodos helper disponibles:

- `ReloadUI()` — resincronización completa de la UI con los datos
- `ClearUI()` — limpiar todos los slots
- `AddToUIQuiet(adapter, count, slotIndex)` — añadir item sin generar eventos
- `BeginSync()` — iniciar un scope de sync (suprime eventos y evita feedback loops)

---

## Deferred Processing: OnDropCompletedFrom / OnDropCompletedTo

`OnItemAddedToUI` y `OnItemRemovedFromUI` se llaman **por allocation** durante una transferencia. Si una transferencia se divide entre varios slots objetivo (batch transfer), recibirás varias llamadas para una sola operación de drag.

Cuando eso sea un problema, usa `OnDropCompletedFrom` / `OnDropCompletedTo`. Se llaman **una sola vez** después de que termine toda la operación de drop.

### Ejemplo: Craft Result Slot

Receta `3×A → 6×B`. El slot contiene 384×B. El jugador arrastra a un inventario con stack máximo 64.

- La transferencia se reparte en 6 slots: `64+64+64+64+64+64 = 384`
- `OnItemRemovedFromUI` se dispara 6 veces con `Count = 64`
- `64 / 6 = 10` (división entera): se pierde el resto en cada llamada

Solución: acumular los items retirados y consumir ingredientes una sola vez:

```csharp
public class CraftResultDataBinding : InventoryDataBindingBase
{
    private int _pendingRemovedItems;

    protected override void OnItemRemovedFromUI(InventoryItemEventContext context)
    {
        // Only accumulate, don't consume yet
        _pendingRemovedItems += context.Stack.Count;
    }

    protected override void OnDropCompletedFrom(DragContext context)
    {
        // Called once after the entire transfer
        int craftsConsumed = _pendingRemovedItems / resultCount;
        _pendingRemovedItems = 0;
        manager.ConsumeCraftIngredients(craftsConsumed);
    }
}
```

### DragAmountStep

La transferencia respeta el `DragAmountStep` del inventario de origen: el número **total** de items transferidos se redondea hacia abajo a un múltiplo del step. Esto garantiza que la suma de todas las colocaciones sea divisible por el step, aunque las colocaciones individuales no lo sean.

```csharp
// In the source inventory:
_inventory.SetDragAmountStep(recipe.ResultCount, DragAmountStepRounding.Ceil);
// Transferencia: total = floor(total / step) * step
```


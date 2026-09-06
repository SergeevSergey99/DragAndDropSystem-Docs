# Demo6 Shaped Items

<div class="showcase-video">
    <iframe
    src="https://www.youtube.com/embed/r6hML-y5wLg"
    title="Project showcase video"
    allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture; web-share"
    allowfullscreen>
    </iframe>
</div>

`Examples/Demo6 Shaped Items/Shaped Items.unity`

Este ejemplo muestra items que no ocupan un solo slot, sino un footprint de varias celdas en un
inventario de grid: en una rejilla cuadrada y en una hexagonal, con los mismos items en ambas.

## Qué muestra la demo

- items rectangulares como espada y escudo
- formas complejas mediante una máscara de celdas ocupadas, como hacha y guadaña
- un inventario hexagonal junto al cuadrado, con formas por rejilla para el mismo item
- `PlacementInventoryDataBinding` para datos item + anchor + orientation
- `IItemPlacementShapeProvider` en el adapter del item
- rotación del item durante drag mediante `RotateDragAction`
- preview de celdas ocupadas y comprobación de placement mediante topología
- dibujo de items sobre los slots
- compatibilidad con inventarios y estrategias normales
- correcciones de arte que rotan y recortan el sprite sobre las celdas que ocupa
- bonus: un inspector para dibujar máscaras de item, cuadradas y hexagonales

## Cómo está estructurada

Datos de item:

- `ShapedItemExampleSO.cs` — nombre e icono, comunes a ambos tipos de item
- `RectShapedItemExampleSO.cs` — un item que es un rectángulo `Width` × `Height`
- `ComplexShapedItemExampleSO.cs` — un item con una máscara de celdas por rejilla
- `FootprintMask.cs` — la máscara: columnas, filas, celdas ocupadas, correcciones de arte
- `SO/RectShapes/*`, `SO/ComplexShapes/*`

Binding y adapter:

- `Adapters/ShapedItemAdapter.cs`
- `DataBindings/ShapedItemsInventoryDataBinding.cs`

Utilidades de Editor:

- `Editor/FootprintMaskDrawer.cs` y sus subclases cuadrada y hexagonal — la hoja de celdas clicable

## Cómo funciona

Transferencia y rotación:

1. Durante la transferencia, el sistema guarda forma, slot ancla y orientación en `DragEntry`.
2. `Q` y `E` en el perfil de la demo llaman a `RotateDragAction` con pasos `-1` y `1`. Qué es un paso lo decide la rejilla de destino: 90 grados en la cuadrada, 60 en la hexagonal.
3. Tras una transferencia exitosa, el binding escribe item, anchor y orientación de vuelta a la lista.

## Formas rectangulares y complejas

`RectShapedItemExampleSO` es un rectángulo `Width` × `Height` sin más. No necesita nada por
rejilla: el inventario hexagonal deriva de él el grupo de hexágonos equivalente con su propio
escalonado.

`ComplexShapedItemExampleSO` lleva una máscara por rejilla — **Square Footprint** y
**Hex Footprint** — para formas L, T, cruz y otras donde algunas celdas del bounding box están
vacías, y para formas que en hexágonos se inclinan distinto que en cuadrados. Cada máscara guarda
además las correcciones de arte de su rejilla: un **Sprite Angle** y un **Sprite Padding** por
borde, que rotan y recortan el sprite dibujado sin mover las celdas que ocupa.

Los datos del item son solo datos. Quien reconoce el destino, lee la máscara que le corresponde,
construye la forma y la cachea es `ShapedItemAdapter.GetPlacementShape(targetTopology)`: la misma
costura que cualquier proyecto escribe para sus propios datos.

El drawer de la máscara pinta una hoja de celdas clicable sobre el icono del item: las celdas
activadas están ocupadas, las desactivadas vacías. La hoja hexagonal dibuja hexágonos encajados y
los prueba como tales, así que lo que clicas es lo que el item ocupa.

## Cuándo usar este ejemplo como base

- los items deben ocupar varias celdas en un inventory grid
- necesitas guardar posición y orientación del item en tus datos
- necesitas rotación de items durante drag
- necesitas formas personalizadas, no solo rectángulos
- tu rejilla es hexagonal, o de una forma propia

Ver también:

- [Rejillas y objetos de forma compleja](../systems/grids.md) — cómo montar esto en tu escena
- [Rejillas propias](../architecture/custom-topologies.md) — triángulos y otras formas de celda

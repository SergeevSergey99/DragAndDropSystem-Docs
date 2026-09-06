# Rejillas y objetos de forma compleja

Un inventario en rejilla es aquel donde un objeto ocupa más de un slot, puede rotarse y solo se
acepta un drop si todas las celdas que necesita están libres. Demo6 muestra los mismos objetos en
una rejilla cuadrada y en una hexagonal.

Todo lo de esta página es opcional. Un inventario sin topología de rejilla trata cada objeto como
una sola celda y nada de aquí le afecta.

## Cómo activarlo

En `UniversalInventory`, grupo **Placement**:

| Campo | Qué poner |
|---|---|
| **Use Grid Topology** | activado |
| **Placement Topology** | elige una rejilla del desplegable: `RectGridPlacementTopology` (celdas cuadradas, cuatro giros de 90°) o `HexGridPlacementTopology` (hexágonos, seis giros de 60°) |
| **Columns**, **Rows** | dimensiones — pertenecen a la rejilla, no al inventario |
| **Offset Layout** (solo hex) | qué línea se desplaza media celda: `OddRow` / `EvenRow` son hexágonos con punta arriba en filas escalonadas, `OddColumn` / `EvenColumn` son hexágonos planos arriba en columnas escalonadas |

La colocación en rejilla necesita un número fijo de slots; el inventario se encarga de ello. Pon el
número inicial de slots igual a Columns × Rows.

!!! warning El layout debe coincidir con la rejilla
    El layout group que ordena tus slots es uGUI corriente y no lee nada del inventario. Cada slot
    toma su celda del orden jerárquico, así que el slot `i` es la celda `i` **solo** si las columnas
    del layout —y, en hexágonos, su escalonado— coinciden con la rejilla. Si difieren, la rejilla
    seguirá viéndose bien y los objetos caerán en celdas equivocadas.

    - rejilla cuadrada: `Grid Layout Group` con `Constraint = Fixed Column Count` y el mismo
      `Constraint Count` que **Columns**
    - rejilla hexagonal: `HexGridLayoutGroup` con las mismas **Columns** y **Offset Layout**, y
      **Cell Size** igual a la caja envolvente del sprite hexagonal (el solapamiento de tres cuartos
      entre líneas lo aplica el propio componente)

Usa **Placement > Validate Layout** para comprobar la configuración de los layouts integrados.
Informa de posibles discrepancias en la consola y no cambia nada. Los layouts propios, la jerarquía
de slots, el arte y los filtros de raycast siguen requiriendo verificación manual.

## Los slots hexagonales necesitan un área de impacto

Los hexágonos encajan entre sí, así que los límites rectangulares de un slot se solapan con las
filas de arriba y abajo. Sin un área de impacto, las esquinas de un slot le roban el hover y los
clics a sus vecinos.

Añade `HexCellRaycastFilter` a cada slot, con el mismo **Offset Layout** que la rejilla. La prueba
es geométrica: no necesita nada del sprite, ni textura Read/Write ni umbral de alfa.

Para una rejilla propia, hereda de `CellShapeRaycastFilter` e implementa un único método que diga
si un punto local está dentro de la celda.

## Qué tamaño tiene un objeto

La forma la aporta el adaptador del objeto, a través de `IItemPlacementShapeProvider`:

```csharp
public class MyItemAdapter : IItemAdapter, IItemPlacementShapeProvider
{
    public IPlacementShape GetPlacementShape(IInventoryTopology targetTopology)
        => new RectPlacementShape(_item.Width, _item.Height);
}
```

La topología de destino se pasa porque el mismo objeto puede ocupar celdas distintas en rejillas
distintas —un rectángulo 1×2 son dos hexágonos inclinados hacia el sureste— y porque el destino se
conoce antes de colocar nada. Devuelve la forma que le convenga:

| Forma | Qué ocupa |
|---|---|
| `RectPlacementShape(w, h)` | un rectángulo simple; una rejilla hexagonal deriva de él el grupo de hexágonos equivalente |
| `ComplexPlacementShape(cells)` | un conjunto arbitrario de celdas cuadradas (una L, una T, un anillo) |
| `HexPlacementShape(axialCells)` | un conjunto arbitrario de celdas hexagonales, en coordenadas axiales |

Ignora el argumento por completo si tus objetos son iguales en todas partes. Los objetos de Demo6,
en cambio, definen una máscara de celdas por rejilla y dejan que el adaptador elija — ver
[Demo6 Shaped Items](../examples/demo6-shaped-items.md).

## Rotación

La orientación es un índice de paso, no un ángulo: cuatro pasos en una rejilla cuadrada, seis en una
hexagonal. El jugador rota con la acción de entrada configurada en `DragAndDropManager`, y la forma
decide qué orientaciones admite. Llevar un objeto de un inventario cuadrado a uno hexagonal proyecta
la orientación por su ángulo visual, de modo que media vuelta sigue siendo media vuelta.

## Alinear el arte con las celdas

Una forma que en hexágonos va en diagonal se sigue dibujando con un sprite hecho para una rejilla
cuadrada, así que el arte puede necesitar una corrección que no debe mover las celdas.
`PlacementSpriteTransform` lleva dos, ambas solo de presentación:

- **ángulo** — grados que rotar el arte, por encima de la orientación
- **padding** — recorta la caja en la que se dibuja el arte, borde a borde, medido en celdas: `0.5`
  a la izquierda empieza el dibujo en el centro de la celda más a la izquierda; los valores
  negativos dejan que se desborde

El padding se aplica donde el arte se dimensiona a partir de las celdas: el overlay de colocación y
`SourceSizedDragVisual`. `DefaultDragVisual` y `FancyDragVisual` dibujan al tamaño fijo del prefab y
solo usan el ángulo.

## Recordar dónde estaban los objetos

Las posiciones en la rejilla son datos. Para persistir anclas y orientaciones, respalda el inventario
con `PlacementInventoryDataBinding`, que informa de cada colocación con su ancla y su orientación en
lugar de con una lista plana. Ver
[Plantillas de DataBinding](../architecture/binding-templates.md).

Ver también:

- [Rejillas propias](../architecture/custom-topologies.md) — triángulos y cualquier otra forma
- [Demo6 Shaped Items](../examples/demo6-shaped-items.md) — el ejemplo resuelto
- [Estrategias de colocación](../architecture/strategies.md) — cómo se eligen los slots candidatos

# Actualización

## A 1.1 desde 1.0.x

La versión 1.1 convierte la forma de celda de un inventario en rejilla en algo que aporta el
proyecto, lo que cambió algunos contratos. A la mayoría de proyectos solo les afecta el primer
punto.

### Hay que volver a configurar las dimensiones de la rejilla

Antes, un inventario en rejilla guardaba sus dimensiones en un campo `Grid Topology` de
`UniversalInventory`. Ahora contiene una **Placement Topology**: un objeto que *es* la rejilla y
lleva sus propios ajustes, dimensiones incluidas.

No hay migración automática. Un inventario configurado en 1.0.x se carga sin rejilla y recae en una
rejilla rectangular de 1×1, así que los objetos dejan de caber.

**Qué hacer:** abre cada escena y prefab con **Use Grid Topology** activado, elige
`RectGridPlacementTopology` en el desplegable **Placement Topology** y pon **Columns** y **Rows**
como estaban. Ver [Rejillas y objetos de forma compleja](../systems/grids.md).

### La forma del objeto se elige por rejilla

`IItemPlacementShapeProvider.PlacementShape` pasó a ser un método:

```csharp
// 1.0.x
public IPlacementShape PlacementShape => new RectPlacementShape(2, 3);

// 1.1
public IPlacementShape GetPlacementShape(IInventoryTopology targetTopology)
    => new RectPlacementShape(2, 3);
```

Ignora el argumento si tus objetos tienen la misma forma en todas partes. Existe para que un objeto
pueda ocupar celdas distintas en rejillas distintas, y puede ser null cuando todavía no hay destino.

`PlacementShapeVariant`, `IPlacementShapeVariants` y `VariantPlacementShape` han desaparecido: los
objetos eligen una forma para el destino en lugar de registrar variantes bajo claves de texto.

### Las topologías propias implementan más miembros

`IInventoryTopology` incorporó los miembros que permiten a una rejilla proyectar formas según el
ancla (`GetPlacementCells`, `TryResolveAnchorCell`, `GetGrabOffset`, `ProjectGrabOffset`,
`ProjectRelativeCell`) y declara todos sus miembros sin implementación por defecto, así que una
topología propia de 1.0.x no compilará hasta implementarlos.

Para una rejilla cuyas celdas se trasladan, cada uno es una única línea que reenvía a
`InventoryTopologyDefaults`. Ver [Rejillas propias](../architecture/custom-topologies.md).

`PlacementGrabUtility` y `PlacementProjectionUtility` se fusionaron en `InventoryTopologyDefaults`.

### CoveredOffsets describe la colocación real

`Placement.CoveredOffsets` ahora registra las celdas que una colocación ocupa realmente, relativas a
su ancla, en lugar de las coordenadas locales canónicas de la forma. En una rejilla cuadrada son
idénticas; difieren donde la proyección depende del ancla. Si necesitas las coordenadas locales de
la forma, léelas de `IInventoryTopology.GetPlacementOffsets`.

### Miembros de conveniencia eliminados

`UniversalInventory.UsesHexGridTopology` y `UniversalInventory.HexOffsetLayout` han desaparecido.
Lee la rejilla mediante `PlacementTopology` y comprueba su tipo, o usa `GridDimensions` para las
columnas y filas configuradas.

### Requisitos

El asset ahora requiere **Unity 2021.3 LTS o superior** (usa C# 9).

La lista completa de cambios está en `CHANGELOG.md`, en la raíz del paquete.

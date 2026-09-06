# Rejillas propias

Las rejillas cuadrada y hexagonal vienen con el asset. Una rejilla de cualquier otra forma
—triángulos, rombos isométricos, un tablero con huecos— se escribe en tu propio ensamblado contra
`UDND.Runtime`. En el paquete no se registra nada: ni un enum que ampliar, ni una factoría, ni un
campo por rejilla en el inventario.

Aportas tres cosas:

1. una **configuración** serializable derivada de `PlacementTopologyBase` — es lo que muestra el
   inspector y lo que lleva tus ajustes (`GridPlacementTopologyBase` ya guarda columnas y filas si
   tus slots van en orden por filas)
2. una **topología** de runtime que implemente `IInventoryTopology` — la geometría en sí
3. un **layout** para los slots, más un área de impacto si las celdas no son rectangulares (ver
   [Rejillas y objetos de forma compleja](../systems/grids.md))

Hay un ejemplo funcional en el ensamblado de tests:
`Tests/Editor/Inventories/AnchorDependentTopologyTests.cs` implementa una rejilla triangular
—triángulos alternos hacia arriba y hacia abajo, tres orientaciones, triángulos sueltos y rombos de
dos— usando solo contratos públicos, en unas noventa líneas.

## Dónde se configura

`UniversalInventory` la guarda en un campo `[SerializeReference] PlacementTopologyBase`, visible en
**Placement** mientras **Use Grid Topology** esté activo. El selector lista automáticamente todos
los tipos derivados de `PlacementTopologyBase` del proyecto.

Dos reglas mantienen sincronizados el valor del inspector y la geometría de runtime:

- **`Fingerprint` debe cambiar siempre que cambie cualquier valor configurado.** El inventario
  reconstruye su almacén de colocaciones cuando cambia la huella, y la configuración reconstruye su
  topología cacheada a partir de esa misma cadena. Un cambio de ajustes que deje la huella igual
  dejará las colocaciones resueltas contra la rejilla antigua. Cachea la cadena mientras los ajustes
  no cambien: la lee cada consulta geométrica.
- **`CreateTopology()` puede devolver una instancia nueva cada vez.** Solo se llama cuando la huella
  ha cambiado.

```csharp
[Serializable]
public sealed class TriangleTopologyConfiguration : GridPlacementTopologyBase
{
    public override string Fingerprint => $"triangle {Columns}x{Rows}";
    protected override IInventoryTopology CreateTopology() => new TriangleTopology(Columns, Rows);
}
```

## Cambiar la configuración

La configuración puede cambiar en runtime. Al reconstruir sus colocaciones activas, el inventario
conserva los índices de sus slots ancla, vuelve a elegir la forma de cada objeto para la nueva
topología y proyecta la orientación antigua a la nueva rejilla. Una recarga desde DataBinding, en
cambio, interpreta los índices y orientaciones persistidos en la topología actual, eligiendo también
las formas de nuevo.

Las colocaciones que ya no caben se avisan y se omiten. Reconstruir no es reempaquetar
automáticamente, y una recarga del binding no elimina de la fuente de datos externa los objetos que
no se colocaron.

## Celdas locales y celdas del inventario

La **forma local** de un objeto identifica las celdas que ocupa y cómo rotan esas identidades. No
dice nada de dónde está colocado el objeto. Las **celdas del inventario** identifican slots reales.
Los dos espacios de coordenadas no tienen por qué compartir geometría: eso es precisamente lo que
hace posible una rejilla no traslacional.

| Miembro | De qué responde |
| --- | --- |
| `GetPlacementOffsets(shape, orientation)` | Coordenadas locales orientadas de la forma; la primera es cero e identifica el ancla ocupada |
| `GetPlacementCells(anchor, shape, orientation)` | Celdas absolutas del inventario en esa ancla, en el mismo orden que las locales |
| `GetGrabOffset(anchor, grabbedCell, shape, orientation)` | Coordenada local de la celda agarrada |
| `TryResolveAnchorCell(hoveredCell, grabOffset, shape, orientation, out anchor)` | La inversa: qué ancla coloca la celda local agarrada bajo el puntero |
| `RotateOffset(offset, shape, from, to)` | Rotar una coordenada local sin tratarla como un desplazamiento en el inventario |
| `ProjectGrabOffset(...)` | Trasladar un agarre entre formas o rejillas de origen y destino |
| `ProjectRelativeCell(cell, sourceOrigin, sourceTopology, targetOrigin)` | Trasladar una posición relativa para el desplazamiento de un swap a la rejilla receptora |

## Todos los miembros son obligatorios

`IInventoryTopology` declara cada miembro y no implementa ninguno: no hay implementaciones por
defecto en la interfaz. Es deliberado: un miembro añadido a la interfaz más adelante debe detener en
compilación a todas las implementaciones, envoltorios incluidos, en vez de dejar que alguna responda
en silencio con un cuerpo heredado.

Los cuerpos que puede reutilizar una rejilla cuyas celdas se trasladan están en
`InventoryTopologyDefaults`, una línea de reenvío por miembro:

```csharp
public Vector2Int ProjectRelativeCell(Vector2Int cell, Vector2Int sourceOrigin,
    IInventoryTopology sourceTopology, Vector2Int targetOrigin)
    => InventoryTopologyDefaults.ProjectRelativeCell(cell, sourceOrigin, targetOrigin);
```

`GetPlacementCells` es aún más corto y se escribe directamente:

```csharp
public PlacementCells GetPlacementCells(Vector2Int anchorCell, IPlacementShape shape, int orientation)
    => new PlacementCells(anchorCell, GetPlacementOffsets(shape, orientation));
```

Las rejillas cuadrada y hexagonal usan exactamente eso: suman los desplazamientos locales al ancla.
Una rejilla triangular, en cambio, elige los desplazamientos según hacia dónde mira el ancla y la
orientación del objeto, y entonces **debe** implementar también `TryResolveAnchorCell`: el cuerpo
compartido solo describe una rejilla donde las formas se trasladan, y una proyección sin su inversa
hace que la vista previa salte bajo el puntero.

## Cómo devolver las celdas proyectadas

`PlacementCells` es una vista por valor de un origen más una lista de desplazamientos:

```csharp
public PlacementCells GetPlacementCells(Vector2Int anchor, IPlacementShape shape, int orientation)
{
    var offsets = ResolveOffsetsForAnchor(anchor, shape, orientation);
    return new PlacementCells(anchor, offsets);
}
```

`ResolveOffsetsForAnchor` es tu geometría: normalmente una máscara cacheada elegida por la paridad
del ancla. Si tu algoritmo ya produce celdas absolutas, pasa `Vector2Int.zero` como origen. Devuelve
`default(PlacementCells)` para un ancla u orientación que la forma no pueda ocupar.

El resultado debe:

- contener la propia ancla como primera celda, correspondiente a la coordenada local cero
- contener cada celda ocupada una sola vez, conservando el número y el orden de la forma local
- incluir celdas que caigan fuera del inventario, para que el núcleo distinga recorte de encaje
- permanecer estable mientras se lee: nunca un búfer temporal que sobrescriba la siguiente consulta
  anidada

`TryResolveAnchorCell` puede devolver un ancla fuera de límites: una vista previa rechazada sigue
dibujando sus celdas dentro de límites. Devuelve false solo cuando no hay solución geométrica, no
porque la colocación se solape con un objeto: la ocupación, los límites de slots, las reglas y las
decisiones de transferencia son trabajo del pipeline, no tuyo.

## Swaps

`ProjectRelativeCell` aporta el destino inicial de un objeto desplazado y los desplazamientos
sucesivos cuando las formas se solapan. El cuerpo compartido conserva una diferencia de coordenadas;
implementa el tuyo cuando la orientación o la paridad cambien la correspondencia, o cuando origen y
destino usen espacios de celdas distintos. Lo que devuelves es una sugerencia de posición: el
servicio de transferencia sigue comprobando la viabilidad y la política de swap activa.

## Objetos en tu rejilla

Un objeto elige su forma mediante
`IItemPlacementShapeProvider.GetPlacementShape(targetTopology)`, con el destino ya conocido.
Reconoce tu rejilla con `InventoryTopologyUtility.TryGet<TTopology>`, que ve a través de los
envoltorios que el inventario coloca alrededor:

```csharp
public IPlacementShape GetPlacementShape(IInventoryTopology targetTopology)
    => InventoryTopologyUtility.TryGet<TriangleTopology>(targetTopology, out _)
        ? BuildTriangleShape()
        : BuildSquareShape();
```

Decide qué debe hacer un objeto que no sabe nada de tu rejilla. Una rejilla hexagonal puede derivar
una forma de un rectángulo leyéndolo con su propio escalonado; una triangular normalmente no, así
que tratar esos objetos como de una sola celda suele ser la respuesta honesta.

Los datos del objeto siguen siendo solo datos: no necesitan nombrar una topología ni saber que la
colocación existe. Demo6 guarda una máscara de celdas por rejilla en campos serializados normales y
deja que su adaptador elija.

## Notas de rendimiento

Cachea tus máscaras locales. En rutas calientes accede a `PlacementCells` por índice en vez de
recorrerlo a través de la interfaz, que hace boxing del valor. Las proyecciones cuadrada y hexagonal
integradas no reservan arrays de celdas; si la tuya puede hacer lo mismo, el sondeo seguirá sin
reservar memoria.

## Probar una rejilla nueva

Ejecuta la categoría EditMode `AnchorDependentTopology` para ver qué cubre el ejemplo triangular y
escribe los equivalentes para tu geometría:

- ambas orientaciones o paridades del ancla
- agarre local y rotación alrededor de la celda agarrada
- idas y vueltas entre tu rejilla y una rectangular
- vista previa recortada en el borde y límites por número de slots
- restauración desde snapshot
- las tres políticas de solape parcial en swaps
- medición de los rectángulos de slot proyectados

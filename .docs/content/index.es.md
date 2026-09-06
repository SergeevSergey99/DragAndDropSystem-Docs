# Introducción

Asset para Unity que permite añadir un sistema de inventarios y drag and drop a
cualquier proyecto con cualquier tipo de datos.

Resuelve tareas como:

- mostrar datos en la UI del inventario
- mover objetos entre inventarios
- stacking, swap y transferencia rápida
- sincronizar cambios de UI con los datos del juego
- añadir comprobaciones y reglas para permitir o bloquear transferencias
- crear acciones especiales para inventarios
- menú contextual
- selección múltiple y transferencia múltiple
- trabajo con objetos de forma compleja

Sirve tanto para inventarios UI simples y escenarios como equipamiento, como para lógica
más compleja como comercio y comprobaciones de servidor.

## Cómo encaja todo

Dos clases pequeñas conectan tu juego con el asset, y se reparten el trabajo así:

- **el adaptador** dice *«así se muestra uno de mis objetos»*
- **el DataBinding** dice *«aquí viven mis objetos, y esto hay que hacer cuando uno se mueve»*
- **todo lo que hay entre ambos** — arrastrar, apilar, intercambiar, transferir, reglas,
  eventos — es trabajo del asset

Tus datos se quedan donde están. El asset nunca se apropia de ellos ni te pide guardar los
objetos en su propio formato: tu lista, diccionario, partida guardada o respuesta de servidor
sigue siendo la única fuente de verdad, y el DataBinding es un puente en ambos sentidos.

```mermaid
flowchart LR
    Inventory@{ shape: rounded, label: "<b>Universal Inventory</b>\ngestiona estados de UI, transferencias y reparto de objetos entre slots" }

    Slot@{ shape: rounded, label: "<b>Universal Slot</b>\nContiene un adaptador y la cantidad de objetos del slot" }

    Adapter@{ shape: rounded, label: "<b>IItem Adapter</b>\nGuarda una referencia a los datos del objeto" }
    style Adapter fill:#FF44

    Binding@{ shape: rounded, label: "<b>Data Binding</b><br/>sincroniza tus datos con la UI" }
    style Binding fill:#FF44

    Data@{ shape: rounded, label: "Tus modelos de datos" }

    Inventory --> Slot
    Slot --> Adapter
    Binding <--> Data
    Inventory <--> Binding
```

!!! info ¿Hay que usar ScriptableObjects?
    No. Todas las demos definen los objetos como `ScriptableObject` porque es lo más cómodo de
    incluir en una escena de ejemplo, no porque el asset lo necesite. Sirve una clase C# normal,
    un modelo runtime, una fila cargada de un servidor: cualquier cosa, siempre que un adaptador
    pueda entregar al sistema un id, un icono y un nombre.

Ambas clases se explican paso a paso en el [Inicio rápido](getting-started/quick-start.md) y con
más detalle en [Data Binding](architecture/data-binding.md).

## Qué es este asset

No es solo un conjunto de slots de UI. A diferencia de muchas alternativas que requieren
que tus datos tengan un tipo específico, permite visualizar casi cualquier dato en un
inventario:

- `ScriptableObject`
- modelos runtime
- listas, diccionarios y campos fijos
- distintas representaciones del mismo objeto en distintos inventarios

La idea clave es que el inventario visual está separado de tu modelo de juego.

El sistema tiene muchos puntos de extensión, por lo que puede crecer gradualmente:

- empezar con una mochila y un cofre simples
- reservar algunos slots para equipamiento
- añadir reglas que bloqueen el drag desde un slot o el drop en un slot bajo ciertas condiciones
- convertir tipos de objeto entre inventarios
- implementar comercio, crafting, comprobaciones de servidor y lógica similar

El asset está pensado no solo para empezar rápido, sino también para escalar sin
reescribir toda la lógica de inventario.

!!! warning Precio de la flexibilidad
    Para tus propios tipos de datos normalmente necesitas escribir algo de código de integración.

Aceptar cualquier tipo de dato implica que el asset no puede adivinar cómo leer el tuyo. Para tus
propios tipos escribes las dos clases de arriba: normalmente un adaptador pequeño y un
`DataBinding`. Cuanto más complejo sea tu modelo de datos, más gruesa será esa capa — pero drag
and drop, swap, stacking, transferencias y flujo de eventos siguen siendo trabajo del asset.

Para las formas de datos más habituales — una lista, una lista con posiciones recordadas, un
conjunto fijo de slots con nombre, una cantidad por entrada — ya existe una plantilla de
`DataBinding`, y la integración se reduce a cuatro overrides cortos. Consulta
[Plantillas de DataBinding](architecture/binding-templates.md).

## Dependencias

- Paquete obligatorio: `Unity.ugui`
- Paquete opcional: `com.unity.inputsystem`

La parte base del asset compila y funciona sin `com.unity.inputsystem`.
El nuevo Input System solo es necesario para funciones construidas alrededor de
`InputAction`.
El seguimiento de modalidad pointer/navigation también funciona en proyectos con input
legacy.

## Subsistemas

| Subsistema | Dónde leer |
|---|---|
| Visualización de datos en inventario | [Data Binding](architecture/data-binding.md), [Plantillas de DataBinding](architecture/binding-templates.md) |
| Transferencia entre inventarios | [Pipeline de transferencia](architecture/transfer-pipeline.md) |
| Áreas de drop | [Áreas de drop](architecture/drop-areas.md) |
| Sistema de reglas | [Reglas](architecture/rules.md) |
| Acciones configurables y bindings de entrada | [Entrada e interacción](systems/interaction.md) |
| Auto-transfer | [Pipeline de transferencia](architecture/transfer-pipeline.md) |
| Selección múltiple y transferencia múltiple | [Selección](systems/selection.md) |
| Menú contextual | [Menú contextual](systems/context-menu.md) |
| Filtrado y ordenación | [Filtros y ordenación](systems/filter-sort.md) |
| Ejemplo de tooltip | [Tooltips](systems/tooltips.md) |
| Conversión de tipos durante la transferencia | [Conversión de items](architecture/item-conversion-cookbook.md) |
| Ejemplo de inventarios anidados | [Demo5 Containers](examples/demo5-containers.md) |
| Inventarios en rejilla, objetos multicelda y hexagonales | [Rejillas y objetos de forma compleja](systems/grids.md) |
| Formas de celda propias | [Rejillas propias](architecture/custom-topologies.md) |
| Ejemplo de objetos de forma compleja | [Demo6 Shaped Items](examples/demo6-shaped-items.md) |

Ver también:

- [Quick Start](getting-started/quick-start.md) — primer inventario funcional
- [Qué asume el asset](architecture/ownership.md) — qué sigue siendo tuyo y qué hace el sistema
- [Ejemplos](examples/index.md) — resumen de las 6 demos y su arquitectura
- [Data Binding](architecture/data-binding.md) — dónde escribir sync, rules y business hooks
- [Actualización](reference/upgrading.md) — qué cambió en 1.1 y qué hacer al respecto
- [Feedback](more/feedback.md) — dónde enviar bugs, ideas y problemas de integración

# Qué asume el asset

La pregunta de integración más frecuente es alguna variante de *«¿le entrego mis objetos a esto, o
funciona encima de lo que ya tengo?»*

Funciona encima. El asset se encarga de la interfaz y del movimiento de objetos por ella. Tus datos
se quedan donde están, con la forma que ya tienen.

## El reparto

| Tuyo | Del asset |
|---|---|
| Los objetos en sí: una lista, un diccionario, una partida guardada, una respuesta de servidor | Slots, visuales de arrastre, feedback de hover y drop |
| Qué *es* un objeto: nombre, icono, estadísticas, rareza, lo que necesite tu juego | En qué slot está un objeto y qué ocurre cuando el jugador lo mueve |
| Cuándo se crean, destruyen, guardan y cargan los objetos | Stacking, swap, división de stacks, transferencia rápida, selección múltiple |
| Las reglas de tu juego | Aplicar las reglas que declares y rechazar los drops que las incumplan |

Dos clases se sitúan en la línea entre las columnas:

- un **adaptador** (`IItemAdapter`) — uno por objeto, guarda una referencia a tus datos y expone
  un id, un icono y un nombre
- un **DataBinding** — uno por inventario, indica dónde viven tus objetos y escribe los cambios de
  vuelta cuando el jugador mueve algo

## Tus datos son la fuente de verdad

El asset nunca copia tus objetos a un almacenamiento propio. Cuando una transferencia se confirma,
el binding llama a tu código: `AddToData` en el lado receptor, `RemoveFromData` en el emisor, y la
UI es una vista del resultado.

De ahí la única regla que hay que recordar: **si cambias los datos por tu cuenta, avisa a la UI**.
Un objeto concedido por un script de loot, una partida cargada, la recompensa de una misión: nada de
eso pasa por el asset, así que llama a `ReloadUI()` en el binding después. Una UI que muestra
objetos desactualizados casi siempre significa un cambio de datos que se saltó este paso.

## ¿Puedo mantener mi propio sistema de inventario?

Sí, si es él quien posee los datos. Apunta un DataBinding hacia él, escribe un adaptador para su
tipo de objeto y conservarás tus definiciones de objetos, reglas de stack, guardado y networking tal
como están: el asset solo los dibuja y los mueve.

Puede haber conflicto si el otro sistema también posee el **arrastre**: un segundo gestor de drag
and drop, su propio manejo del puntero sobre los slots o su propio enrutado de eventos de UI. Dos
gestores peleándose por el mismo puntero es la única combinación que no funciona. Todo lo demás
—definiciones de objetos, contenedores de inventario, persistencia— convive sin problemas.

## Lo que el asset deliberadamente no hace

- definir qué es un objeto ni generar assets de objetos
- guardar ni cargar nada
- decidir cuántas unidades tienes; muestra lo que digan tus datos
- crear ni destruir tus objetos, más allá de llamar a tu binding cuando una transferencia se confirma

Si necesitas algo de esa lista, vive en tu proyecto, y el DataBinding es donde ambos se encuentran.

Ver también:

- [Data Binding](data-binding.md) — ciclo de vida, overrides y puntos de extensión
- [Plantillas de DataBinding](binding-templates.md) — bindings listos para formas de datos comunes
- [Inicio rápido](../getting-started/quick-start.md) — la configuración mínima funcional

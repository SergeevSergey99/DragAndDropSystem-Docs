# Обновление

## На 1.1 с 1.0.x

В версии 1.1 форма ячеек сеточного инвентаря стала тем, что задаёт проект, и это изменило
несколько контрактов. Большинства проектов касается только первый пункт.

### Размеры сетки нужно задать заново

Раньше сеточный инвентарь хранил свои размеры в поле `Grid Topology` на `UniversalInventory`.
Теперь он держит **Placement Topology** — объект, который *является* решёткой и несёт свои
настройки, включая размеры.

Автоматической миграции нет. Инвентарь, настроенный в 1.0.x, загружается без решётки и падает
на прямоугольную сетку 1×1, поэтому предметы перестают помещаться.

**Что делать:** откройте каждую сцену и префаб, где включён **Use Grid Topology**, выберите
`RectGridPlacementTopology` в выпадающем списке **Placement Topology** и задайте **Columns** и
**Rows** такими, какими они были. См. [Сетки и предметы сложной формы](../systems/grids.md).

### Форма предмета выбирается под решётку

`IItemPlacementShapeProvider.PlacementShape` стал методом:

```csharp
// 1.0.x
public IPlacementShape PlacementShape => new RectPlacementShape(2, 3);

// 1.1
public IPlacementShape GetPlacementShape(IInventoryTopology targetTopology)
    => new RectPlacementShape(2, 3);
```

Если ваши предметы везде одной формы — игнорируйте аргумент. Он существует, чтобы предмет мог
занимать разные клетки на разных решётках, и может быть `null`, когда получатель ещё неизвестен.

`PlacementShapeVariant`, `IPlacementShapeVariants` и `VariantPlacementShape` удалены: предмет
теперь выбирает форму под получателя, а не регистрирует варианты под строковыми ключами.

### У своих топологий стало больше членов

`IInventoryTopology` получил члены, позволяющие решётке проецировать форму от якоря
(`GetPlacementCells`, `TryResolveAnchorCell`, `GetGrabOffset`, `ProjectGrabOffset`,
`ProjectRelativeCell`), и объявляет каждый член без реализации по умолчанию — поэтому своя
топология из 1.0.x не соберётся, пока их не реализует.

Для решётки, у которой клетки переносятся сдвигом, каждый из них — одна строка-переадресация в
`InventoryTopologyDefaults`. См. [Свои решётки](../architecture/custom-topologies.md).

`PlacementGrabUtility` и `PlacementProjectionUtility` объединены в `InventoryTopologyDefaults`.

### CoveredOffsets описывает фактическое размещение

`Placement.CoveredOffsets` теперь хранит клетки, которые размещение действительно занимает,
относительно своего якоря, а не канонические локальные координаты формы. На квадратной сетке это
одно и то же; они расходятся там, где проекция зависит от якоря. Локальные координаты формы
берутся из `IInventoryTopology.GetPlacementOffsets`.

### Удалённые вспомогательные члены

`UniversalInventory.UsesHexGridTopology` и `UniversalInventory.HexOffsetLayout` удалены. Читайте
решётку через `PlacementTopology` и проверяйте её тип либо берите `GridDimensions` для заданных
колонок и строк.

### Требования

Ассету теперь нужна **Unity 2021.3 LTS или новее** (используется C# 9).

Полный список изменений — в `CHANGELOG.md` в корне пакета.

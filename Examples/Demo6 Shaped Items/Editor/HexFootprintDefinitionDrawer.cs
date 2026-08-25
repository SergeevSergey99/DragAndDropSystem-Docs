using System.Collections.Generic;
using UDND.Core;
using UDND.Examples.ShapedItems;
using UnityEditor;
using UnityEngine;

namespace UDND.Examples.ShapedItems.Editor
{
    /// <summary>
    /// Inspector for <see cref="HexFootprintDefinition"/>: a clickable staggered grid of hexagons
    /// that toggles occupied cells, drawn over the item's icon so the footprint can be matched to
    /// the artwork. The grid maps 1:1 to the serialized row-major mask (cell 0 = top-left), which is
    /// the same order the inventory indexes its hex slots in.
    /// </summary>
    [CustomPropertyDrawer(typeof(HexFootprintDefinition))]
    public sealed class HexFootprintDefinitionDrawer : PropertyDrawer
    {
        private const float PointyCellWidth = 46f;
        private const float CellGap = 3f;

        private static readonly Color EmptyTint = new Color(0f, 0f, 0f, 0.6f);
        private static readonly Color OutlineColor = new Color(0f, 0f, 0f, 0.75f);

        private static readonly GUIContent InsetsLabel = new GUIContent(
            "Sprite Insets (cells)",
            "Trims the box the sprite is drawn into, per edge, in cells. 0.5 on the left starts the artwork at the middle of the leftmost cell.");

        private static readonly GUIContent[] InsetSubLabels =
        {
            new GUIContent("L"), new GUIContent("R"), new GUIContent("T"), new GUIContent("B")
        };

        public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
        {
            float height = EditorGUIUtility.singleLineHeight + EditorGUIUtility.standardVerticalSpacing;
            if (!property.isExpanded)
                return height;

            var overrideProp = property.FindPropertyRelative("_overrideFootprint");
            float lineStep = EditorGUIUtility.singleLineHeight + EditorGUIUtility.standardVerticalSpacing;

            height += GetFieldHeight(property, "_overrideFootprint");
            // Both corrections show in either mode; a derived footprint needs them most.
            height += GetFieldHeight(property, "_spriteAngleOffset");
            height += GetInsetsFieldHeight();
            height += GetFieldHeight(property, "_sheetLayout");

            if (overrideProp.boolValue)
            {
                height += GetFieldHeight(property, "_columns");
                height += GetFieldHeight(property, "_rows");
            }

            height += lineStep; // section label

            var gridSize = overrideProp.boolValue
                ? GetGridSize(property)
                : GetDerivedFootprint(property).GridSize;

            // Deliberately not a function of the artwork corrections: the row must not resize while
            // the angle or the nudge is being dragged, or the whole preview would shuffle about.
            height += GetBandHeight(gridSize) + EditorGUIUtility.standardVerticalSpacing;
            return height;
        }

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            var line = new Rect(position.x, position.y, position.width, EditorGUIUtility.singleLineHeight);

            property.isExpanded = EditorGUI.Foldout(line, property.isExpanded, label, true);
            AdvanceLine(ref line);
            if (!property.isExpanded)
                return;

            using (new EditorGUI.IndentLevelScope())
            {
                var overrideProp = property.FindPropertyRelative("_overrideFootprint");
                DrawField(ref line, property, "_overrideFootprint");

                // Both corrections apply to derived footprints too — in fact those need them most,
                // since a square-grid rectangle always lands diagonally on a hex grid.
                DrawField(ref line, property, "_spriteAngleOffset");
                DrawInsetsField(ref line, property);

                // The sheet layout shapes the derived footprint as well as the authored one: it is
                // what the rectangle's cells are read through, so it stays visible either way.
                DrawField(ref line, property, "_sheetLayout");

                var layout = (HexOffsetLayout)property.FindPropertyRelative("_sheetLayout").enumValueIndex;
                var spriteTransform = GetSpriteTransform(property);
                var icon = ResolveIcon(property);

                if (!overrideProp.boolValue)
                {
                    EditorGUI.LabelField(
                        line,
                        "Derived from the rectangular size (read-only)",
                        EditorStyles.boldLabel);
                    AdvanceLine(ref line);

                    var derived = GetDerivedFootprint(property);
                    DrawFootprint(
                        ReservePreviewBand(line, derived.GridSize),
                        layout,
                        derived,
                        icon,
                        spriteTransform);
                    return;
                }

                var columnsProp = property.FindPropertyRelative("_columns");
                var rowsProp = property.FindPropertyRelative("_rows");
                int previousColumns = Mathf.Max(1, columnsProp.intValue);
                int previousRows = Mathf.Max(1, rowsProp.intValue);

                DrawField(ref line, property, "_columns");
                DrawField(ref line, property, "_rows");

                var cellsProp = property.FindPropertyRelative("_cells");
                int columns = Mathf.Max(1, columnsProp.intValue);
                int rows = Mathf.Max(1, rowsProp.intValue);
                EnsureMaskSize(cellsProp, previousColumns, previousRows, columns, rows);
                property.FindPropertyRelative("_maskColumns").intValue = columns;
                property.FindPropertyRelative("_maskRows").intValue = rows;

                EditorGUI.LabelField(line, "Hex footprint (click cells to toggle)", EditorStyles.boldLabel);
                AdvanceLine(ref line);

                var gridSize = GetGridSize(layout, columns, rows);
                DrawGrid(
                    ReservePreviewBand(line, gridSize),
                    layout,
                    columns,
                    rows,
                    cellsProp,
                    icon,
                    spriteTransform);
            }
        }

        /// <summary>
        /// Draws one field at its real height and moves the cursor past it. Heights are asked for
        /// rather than assumed because a Vector2 takes two lines in a narrow inspector, and a fixed
        /// line step would let the preview below it overlap the field.
        /// </summary>
        private static void DrawField(ref Rect line, SerializedProperty property, string relativeName)
        {
            var field = property.FindPropertyRelative(relativeName);
            line.height = EditorGUI.GetPropertyHeight(field, true);
            EditorGUI.PropertyField(line, field, true);
            line.y += line.height + EditorGUIUtility.standardVerticalSpacing;
            line.height = EditorGUIUtility.singleLineHeight;
        }

        /// <summary>
        /// Draws the four edge insets on one row. Unity would otherwise stack the struct's fields
        /// vertically, which buries a set of values that only makes sense read together.
        /// </summary>
        private static void DrawInsetsField(ref Rect line, SerializedProperty property)
        {
            var insets = property.FindPropertyRelative("_spriteInsets");
            var values = new[]
            {
                insets.FindPropertyRelative("_left").floatValue,
                insets.FindPropertyRelative("_right").floatValue,
                insets.FindPropertyRelative("_top").floatValue,
                insets.FindPropertyRelative("_bottom").floatValue
            };

            EditorGUI.BeginChangeCheck();
            EditorGUI.MultiFloatField(line, InsetsLabel, InsetSubLabels, values);
            if (EditorGUI.EndChangeCheck())
            {
                insets.FindPropertyRelative("_left").floatValue = values[0];
                insets.FindPropertyRelative("_right").floatValue = values[1];
                insets.FindPropertyRelative("_top").floatValue = values[2];
                insets.FindPropertyRelative("_bottom").floatValue = values[3];
            }

            AdvanceLine(ref line);
        }

        // The insets are drawn as one MultiFloatField row rather than the struct's four stacked
        // fields, so their height is a single line and not the serialized property's own.
        private static float GetInsetsFieldHeight()
            => EditorGUIUtility.singleLineHeight + EditorGUIUtility.standardVerticalSpacing;

        private static PlacementSpriteInsets GetInsets(SerializedProperty property)
        {
            var insets = property.FindPropertyRelative("_spriteInsets");
            return new PlacementSpriteInsets(
                insets.FindPropertyRelative("_left").floatValue,
                insets.FindPropertyRelative("_right").floatValue,
                insets.FindPropertyRelative("_top").floatValue,
                insets.FindPropertyRelative("_bottom").floatValue);
        }

        private static float GetFieldHeight(SerializedProperty property, string relativeName)
            => EditorGUI.GetPropertyHeight(property.FindPropertyRelative(relativeName), true) +
               EditorGUIUtility.standardVerticalSpacing;

        private static void AdvanceLine(ref Rect line)
        {
            line.y += EditorGUIUtility.singleLineHeight + EditorGUIUtility.standardVerticalSpacing;
            line.height = EditorGUIUtility.singleLineHeight;
        }

        /// <summary>
        /// The band the preview is drawn in. Its height depends only on the sheet, never on the
        /// artwork corrections, so the band and the cells inside it hold still while the angle and
        /// the nudge are dialled in — only the icon moves, which is the whole point of the preview.
        /// Anything the icon pushes past the band is clipped rather than allowed to grow the row.
        /// </summary>
        private static Rect ReservePreviewBand(Rect line, Vector2 gridSize)
        {
            var indented = EditorGUI.IndentedRect(line);
            return new Rect(indented.x, line.y, Mathf.Max(gridSize.x, indented.width), GetBandHeight(gridSize));
        }

        /// <summary>
        /// Tall enough for the sheet turned to any angle: the diagonal is the largest box a rotated
        /// rectangle ever sweeps, so one constant height covers every orientation.
        /// </summary>
        private static float GetBandHeight(Vector2 gridSize)
            => Mathf.Max(gridSize.y, new Vector2(gridSize.x, gridSize.y).magnitude);

        /// <summary>
        /// Where the sheet sits inside the band, in band-local coordinates. Centred vertically and
        /// flush left, and independent of the corrections so the cells never drift.
        /// </summary>
        private static Rect GetGridRectInBand(Rect band, Vector2 gridSize)
            => new Rect(0f, (band.height - gridSize.y) * 0.5f, gridSize.x, gridSize.y);

        private static void DrawGrid(
            Rect band,
            HexOffsetLayout layout,
            int columns,
            int rows,
            SerializedProperty cellsProp,
            Sprite icon,
            PlacementSpriteTransform spriteTransform)
        {
            // Everything below is band-local; the clip keeps a far-nudged icon off the neighbouring
            // controls and moves Event.current.mousePosition with it, so cell clicks still line up.
            GUI.BeginClip(band);
            try
            {
                DrawGridContents(band, layout, columns, rows, cellsProp, icon, spriteTransform);
            }
            finally
            {
                GUI.EndClip();
            }
        }

        private static void DrawGridContents(
            Rect band,
            HexOffsetLayout layout,
            int columns,
            int rows,
            SerializedProperty cellsProp,
            Sprite icon,
            PlacementSpriteTransform spriteTransform)
        {
            var gridRect = GetGridRectInBand(band, GetGridSize(layout, columns, rows));

            // Icon spans the whole sheet so painted cells line up with the artwork.
            DrawRotatedIcon(gridRect, layout, icon, spriteTransform);

            var cellSize = GetCellSize(layout);
            var step = HexCoordinateUtility.GetCellStep(layout, cellSize, new Vector2(CellGap, CellGap));
            Event evt = Event.current;

            for (int row = 0; row < rows; row++)
            {
                for (int column = 0; column < columns; column++)
                {
                    int index = row * columns + column;
                    if (index >= cellsProp.arraySize)
                        continue;

                    SerializedProperty cell = cellsProp.GetArrayElementAtIndex(index);
                    var offset = HexCoordinateUtility.GetCellPosition(new Vector2Int(column, row), layout, step);
                    var cellRect = new Rect(gridRect.x + offset.x, gridRect.y + offset.y, cellSize.x, cellSize.y);

                    if (evt.type == EventType.MouseDown &&
                        evt.button == 0 &&
                        HexFootprintGUI.ContainsPoint(cellRect, layout, evt.mousePosition))
                    {
                        cell.boolValue = !cell.boolValue;
                        evt.Use();
                    }

                    if (evt.type != EventType.Repaint)
                        continue;

                    // Occupied cells stay transparent so the icon shows through, exactly like the
                    // rectangular footprint editor.
                    if (!cell.boolValue)
                        HexFootprintGUI.DrawHex(cellRect, layout, EmptyTint);

                    HexFootprintGUI.DrawHexOutline(cellRect, layout, OutlineColor);
                }
            }
        }

        private readonly struct DerivedFootprint
        {
            public DerivedFootprint(List<Vector2Int> cells, Vector2 gridSize)
            {
                Cells = cells;
                GridSize = gridSize;
            }

            public List<Vector2Int> Cells { get; }
            public Vector2 GridSize { get; }
        }

        /// <summary>
        /// The footprint an item without an authored mask actually gets, read straight off the item
        /// through <see cref="ShapedItemExampleSO.GetHexOccupiedCells"/> rather than re-deriving it
        /// here, so the preview cannot drift from what the game places.
        /// </summary>
        private static DerivedFootprint GetDerivedFootprint(SerializedProperty property)
        {
            var layout = (HexOffsetLayout)property.FindPropertyRelative("_sheetLayout").enumValueIndex;
            var cells = new List<Vector2Int>();

            if (property.serializedObject.targetObject is ShapedItemExampleSO item)
            {
                var axialCells = item.GetHexOccupiedCells();
                for (int i = 0; i < axialCells.Count; i++)
                    cells.Add(HexCoordinateUtility.ToOffset(axialCells[i], layout));
            }

            if (cells.Count == 0)
                cells.Add(Vector2Int.zero);

            return new DerivedFootprint(cells, NormalizeToSheet(cells, layout));
        }

        /// <summary>
        /// Shifts the cells so the sheet starts at the origin, and returns the size they span.
        /// The staggered axis is shifted by an even number of lines only: moving a footprint by one
        /// line flips which of its cells sit half a step over, which would redraw it as a different
        /// shape than the one the item really occupies.
        /// </summary>
        private static Vector2 NormalizeToSheet(List<Vector2Int> cells, HexOffsetLayout layout)
        {
            int minColumn = int.MaxValue;
            int minRow = int.MaxValue;
            for (int i = 0; i < cells.Count; i++)
            {
                minColumn = Mathf.Min(minColumn, cells[i].x);
                minRow = Mathf.Min(minRow, cells[i].y);
            }

            bool pointyTop = HexCoordinateUtility.IsPointyTop(layout);
            int columnShift = pointyTop ? minColumn : FloorToEven(minColumn);
            int rowShift = pointyTop ? FloorToEven(minRow) : minRow;

            int columns = 1;
            int rows = 1;
            for (int i = 0; i < cells.Count; i++)
            {
                cells[i] -= new Vector2Int(columnShift, rowShift);
                columns = Mathf.Max(columns, cells[i].x + 1);
                rows = Mathf.Max(rows, cells[i].y + 1);
            }

            return GetGridSize(layout, columns, rows);
        }

        // Largest even number that is still <= value, negatives included.
        private static int FloorToEven(int value) => value - (value & 1);

        private static void DrawFootprint(
            Rect band,
            HexOffsetLayout layout,
            DerivedFootprint footprint,
            Sprite icon,
            PlacementSpriteTransform spriteTransform)
        {
            if (Event.current.type != EventType.Repaint)
                return;

            GUI.BeginClip(band);
            try
            {
                var gridRect = GetGridRectInBand(band, footprint.GridSize);
                DrawRotatedIcon(gridRect, layout, icon, spriteTransform);

                var cellSize = GetCellSize(layout);
                var step = HexCoordinateUtility.GetCellStep(layout, cellSize, new Vector2(CellGap, CellGap));
                var cells = footprint.Cells;

                for (int i = 0; i < cells.Count; i++)
                {
                    var offset = HexCoordinateUtility.GetCellPosition(cells[i], layout, step);
                    var cellRect = new Rect(gridRect.x + offset.x, gridRect.y + offset.y, cellSize.x, cellSize.y);
                    HexFootprintGUI.DrawHexOutline(cellRect, layout, OutlineColor);
                }
            }
            finally
            {
                GUI.EndClip();
            }
        }

        /// <summary>
        /// Cells stay put and only the icon moves, matching the game: slots sit on the lattice while
        /// the artwork is trimmed and turned over them. The insets shrink the icon's box the same
        /// way <see cref="UDND.UI.PlacementOverlay"/> shrinks the covered-cell box in play mode.
        /// </summary>
        private static void DrawRotatedIcon(
            Rect gridRect,
            HexOffsetLayout layout,
            Sprite icon,
            PlacementSpriteTransform spriteTransform)
        {
            if (icon == null)
                return;

            var cellSize = GetCellSize(layout);
            var insets = spriteTransform.Insets;
            var reduction = insets.GetSizeReduction(cellSize);
            // IMGUI has Y pointing down, so both the rotation and the vertical shift are negated
            // against the values the game applies in a Y-up canvas.
            var shift = insets.GetCenterShift(cellSize);
            var iconRect = new Rect(
                gridRect.x + shift.x + reduction.x * 0.5f,
                gridRect.y - shift.y + reduction.y * 0.5f,
                gridRect.width - reduction.x,
                gridRect.height - reduction.y);

            var previousMatrix = GUI.matrix;
            if (!Mathf.Approximately(spriteTransform.AngleDegrees, 0f))
                GUIUtility.RotateAroundPivot(-spriteTransform.AngleDegrees, iconRect.center);

            HexFootprintGUI.DrawSprite(iconRect, icon);
            GUI.matrix = previousMatrix;
        }

        private static PlacementSpriteTransform GetSpriteTransform(SerializedProperty property)
            => new PlacementSpriteTransform(
                property.FindPropertyRelative("_spriteAngleOffset").floatValue,
                GetInsets(property));

        private static Sprite ResolveIcon(SerializedProperty property)
        {
            var iconProp = property.serializedObject.FindProperty("_icon");
            return iconProp != null ? iconProp.objectReferenceValue as Sprite : null;
        }

        private static Vector2 GetGridSize(SerializedProperty property)
        {
            var layout = (HexOffsetLayout)property.FindPropertyRelative("_sheetLayout").enumValueIndex;
            int columns = Mathf.Max(1, property.FindPropertyRelative("_columns").intValue);
            int rows = Mathf.Max(1, property.FindPropertyRelative("_rows").intValue);
            return GetGridSize(layout, columns, rows);
        }

        private static Vector2 GetGridSize(HexOffsetLayout layout, int columns, int rows)
            => HexCoordinateUtility.GetGridSize(
                layout,
                columns,
                rows,
                GetCellSize(layout),
                new Vector2(CellGap, CellGap));

        // Regular hexagon: the flat-to-flat distance is sqrt(3)/2 of the corner-to-corner one.
        private static Vector2 GetCellSize(HexOffsetLayout layout)
        {
            const float cornerToCorner = PointyCellWidth * 2f / 1.7320508f;
            return HexCoordinateUtility.IsPointyTop(layout)
                ? new Vector2(PointyCellWidth, cornerToCorner)
                : new Vector2(cornerToCorner, PointyCellWidth);
        }

        // Keeps the serialized mask sized to Columns * Rows, defaulting newly exposed cells to
        // occupied so a freshly enabled footprint starts as the full sheet.
        private static void EnsureMaskSize(
            SerializedProperty cellsProp,
            int previousColumns,
            int previousRows,
            int columns,
            int rows)
        {
            int expected = columns * rows;
            if (previousColumns == columns && previousRows == rows && cellsProp.arraySize == expected)
                return;

            var previous = new bool[cellsProp.arraySize];
            for (int i = 0; i < previous.Length; i++)
                previous[i] = cellsProp.GetArrayElementAtIndex(i).boolValue;

            var resized = HexFootprintDefinition.ResizeMask(
                previous,
                previousColumns,
                previousRows,
                columns,
                rows);

            cellsProp.arraySize = resized.Length;
            for (int i = 0; i < resized.Length; i++)
                cellsProp.GetArrayElementAtIndex(i).boolValue = resized[i];
        }
    }
}

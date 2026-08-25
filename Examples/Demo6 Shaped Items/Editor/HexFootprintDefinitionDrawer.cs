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

        public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
        {
            float height = EditorGUIUtility.singleLineHeight + EditorGUIUtility.standardVerticalSpacing;
            if (!property.isExpanded)
                return height;

            var overrideProp = property.FindPropertyRelative("_overrideFootprint");
            float lineStep = EditorGUIUtility.singleLineHeight + EditorGUIUtility.standardVerticalSpacing;
            height += lineStep; // override toggle
            height += lineStep; // sprite angle, which a derived footprint needs just as much
            height += lineStep; // sheet layout, which shapes the derived footprint too
            height += overrideProp.boolValue ? lineStep * 2 : 0f; // columns, rows
            height += lineStep; // section label

            var gridSize = overrideProp.boolValue
                ? GetGridSize(property)
                : GetDerivedFootprint(property).GridSize;

            height += GetPreviewSize(gridSize, GetSpriteAngle(property)).y +
                      EditorGUIUtility.standardVerticalSpacing;
            return height;
        }

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            float lineStep = EditorGUIUtility.singleLineHeight + EditorGUIUtility.standardVerticalSpacing;
            var line = new Rect(position.x, position.y, position.width, EditorGUIUtility.singleLineHeight);

            property.isExpanded = EditorGUI.Foldout(line, property.isExpanded, label, true);
            if (!property.isExpanded)
                return;

            using (new EditorGUI.IndentLevelScope())
            {
                var overrideProp = property.FindPropertyRelative("_overrideFootprint");
                line.y += lineStep;
                EditorGUI.PropertyField(line, overrideProp);

                // Artwork rotation applies to derived footprints too — in fact those need it most,
                // since a square-grid rectangle always lands diagonally on a hex grid.
                line.y += lineStep;
                EditorGUI.PropertyField(line, property.FindPropertyRelative("_spriteAngleOffset"));

                // The sheet layout shapes the derived footprint as well as the authored one: it is
                // what the rectangle's cells are read through, so it stays visible either way.
                var sheetLayoutProp = property.FindPropertyRelative("_sheetLayout");
                line.y += lineStep;
                EditorGUI.PropertyField(line, sheetLayoutProp);

                var layout = (HexOffsetLayout)sheetLayoutProp.enumValueIndex;
                float spriteAngle = property.FindPropertyRelative("_spriteAngleOffset").floatValue;
                var icon = ResolveIcon(property);

                if (!overrideProp.boolValue)
                {
                    line.y += lineStep;
                    EditorGUI.LabelField(
                        line,
                        "Derived from the rectangular size (read-only)",
                        EditorStyles.boldLabel);

                    var derived = GetDerivedFootprint(property);
                    var derivedRect = ReservePreviewRect(line, lineStep, derived.GridSize, spriteAngle);
                    DrawFootprint(derivedRect, layout, derived.Cells, icon, spriteAngle);
                    return;
                }

                var columnsProp = property.FindPropertyRelative("_columns");
                var rowsProp = property.FindPropertyRelative("_rows");
                var cellsProp = property.FindPropertyRelative("_cells");

                line.y += lineStep;
                EditorGUI.PropertyField(line, columnsProp);
                line.y += lineStep;
                EditorGUI.PropertyField(line, rowsProp);

                int columns = Mathf.Max(1, columnsProp.intValue);
                int rows = Mathf.Max(1, rowsProp.intValue);
                EnsureMaskSize(cellsProp, columns, rows);

                line.y += lineStep;
                EditorGUI.LabelField(line, "Hex footprint (click cells to toggle)", EditorStyles.boldLabel);

                var gridSize = GetGridSize(layout, columns, rows);
                var gridRect = ReservePreviewRect(line, lineStep, gridSize, spriteAngle);

                DrawGrid(gridRect, layout, columns, rows, cellsProp, icon, spriteAngle);
            }
        }

        /// <summary>
        /// Places the grid inside the row reserved for it. A turned icon sweeps a larger box than
        /// the sheet, so the row grows and the grid is centred in it, keeping the preview from
        /// spilling over the controls below.
        /// </summary>
        private static Rect ReservePreviewRect(Rect line, float lineStep, Vector2 gridSize, float spriteAngle)
        {
            var previewSize = GetPreviewSize(gridSize, spriteAngle);
            return new Rect(
                EditorGUI.IndentedRect(line).x + (previewSize.x - gridSize.x) * 0.5f,
                line.y + lineStep + (previewSize.y - gridSize.y) * 0.5f,
                gridSize.x,
                gridSize.y);
        }

        private static void DrawGrid(
            Rect gridRect,
            HexOffsetLayout layout,
            int columns,
            int rows,
            SerializedProperty cellsProp,
            Sprite icon,
            float spriteAngle)
        {
            // Icon spans the whole sheet so painted cells line up with the artwork.
            DrawRotatedIcon(gridRect, icon, spriteAngle);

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
            Rect gridRect,
            HexOffsetLayout layout,
            List<Vector2Int> cells,
            Sprite icon,
            float spriteAngle)
        {
            DrawRotatedIcon(gridRect, icon, spriteAngle);

            if (Event.current.type != EventType.Repaint)
                return;

            var cellSize = GetCellSize(layout);
            var step = HexCoordinateUtility.GetCellStep(layout, cellSize, new Vector2(CellGap, CellGap));

            for (int i = 0; i < cells.Count; i++)
            {
                var offset = HexCoordinateUtility.GetCellPosition(cells[i], layout, step);
                var cellRect = new Rect(gridRect.x + offset.x, gridRect.y + offset.y, cellSize.x, cellSize.y);
                HexFootprintGUI.DrawHexOutline(cellRect, layout, OutlineColor);
            }
        }

        // Cells stay put and only the icon turns, matching the game: slots sit on the lattice and
        // the sprite rotates over them.
        private static void DrawRotatedIcon(Rect gridRect, Sprite icon, float spriteAngle)
        {
            if (icon == null)
                return;

            var previousMatrix = GUI.matrix;
            if (!Mathf.Approximately(spriteAngle, 0f))
            {
                // IMGUI has Y pointing down, so a positive GUI rotation reads clockwise on screen —
                // the opposite of the RectTransform Z rotation the game applies.
                GUIUtility.RotateAroundPivot(-spriteAngle, gridRect.center);
            }

            HexFootprintGUI.DrawSprite(gridRect, icon);
            GUI.matrix = previousMatrix;
        }

        private static float GetSpriteAngle(SerializedProperty property)
            => property.FindPropertyRelative("_spriteAngleOffset").floatValue;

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

        /// <summary>
        /// Room the preview needs: the sheet itself, or the box a turned icon sweeps out, whichever
        /// is larger. Both axes of the rotated box are needed because the icon spans the sheet.
        /// </summary>
        private static Vector2 GetPreviewSize(Vector2 gridSize, float spriteAngle)
        {
            if (Mathf.Approximately(spriteAngle, 0f))
                return gridSize;

            float radians = spriteAngle * Mathf.Deg2Rad;
            float cos = Mathf.Abs(Mathf.Cos(radians));
            float sin = Mathf.Abs(Mathf.Sin(radians));
            var rotated = new Vector2(
                gridSize.x * cos + gridSize.y * sin,
                gridSize.x * sin + gridSize.y * cos);

            return Vector2.Max(gridSize, rotated);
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
        private static void EnsureMaskSize(SerializedProperty cellsProp, int columns, int rows)
        {
            int expected = columns * rows;
            if (cellsProp.arraySize == expected)
                return;

            int previous = cellsProp.arraySize;
            cellsProp.arraySize = expected;
            for (int i = previous; i < expected; i++)
                cellsProp.GetArrayElementAtIndex(i).boolValue = true;
        }
    }
}

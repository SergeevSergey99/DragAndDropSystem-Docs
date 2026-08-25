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
            if (!overrideProp.boolValue)
                return height + lineStep; // help box

            height += lineStep * 3; // columns, rows, sheet layout
            height += lineStep; // section label
            height += GetPreviewSize(property).y + EditorGUIUtility.standardVerticalSpacing;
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

                if (!overrideProp.boolValue)
                {
                    line.y += lineStep;
                    EditorGUI.LabelField(
                        line,
                        "Footprint derived from the rectangular size.",
                        EditorStyles.miniLabel);
                    return;
                }

                var columnsProp = property.FindPropertyRelative("_columns");
                var rowsProp = property.FindPropertyRelative("_rows");
                var sheetLayoutProp = property.FindPropertyRelative("_sheetLayout");
                var cellsProp = property.FindPropertyRelative("_cells");

                line.y += lineStep;
                EditorGUI.PropertyField(line, columnsProp);
                line.y += lineStep;
                EditorGUI.PropertyField(line, rowsProp);
                line.y += lineStep;
                EditorGUI.PropertyField(line, sheetLayoutProp);

                int columns = Mathf.Max(1, columnsProp.intValue);
                int rows = Mathf.Max(1, rowsProp.intValue);
                EnsureMaskSize(cellsProp, columns, rows);

                line.y += lineStep;
                EditorGUI.LabelField(line, "Hex footprint (click cells to toggle)", EditorStyles.boldLabel);

                var layout = (HexOffsetLayout)sheetLayoutProp.enumValueIndex;
                var gridSize = GetGridSize(layout, columns, rows);
                float spriteAngle = property.FindPropertyRelative("_spriteAngleOffset").floatValue;

                // A turned icon sweeps a larger box than the sheet; the reserved row grows to fit it
                // so the preview cannot spill over the controls below.
                var previewSize = GetPreviewSize(gridSize, spriteAngle);
                var gridRect = new Rect(
                    EditorGUI.IndentedRect(line).x + (previewSize.x - gridSize.x) * 0.5f,
                    line.y + lineStep + (previewSize.y - gridSize.y) * 0.5f,
                    gridSize.x,
                    gridSize.y);

                DrawGrid(gridRect, layout, columns, rows, cellsProp, ResolveIcon(property), spriteAngle);
            }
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
            // Icon spans the whole sheet so painted cells line up with the artwork. The cells stay
            // put and only the icon turns, matching the game: slots sit on the lattice and the
            // sprite rotates over them.
            if (icon != null)
            {
                var previousMatrix = GUI.matrix;
                if (!Mathf.Approximately(spriteAngle, 0f))
                {
                    // IMGUI has Y pointing down, so a positive GUI rotation reads clockwise on
                    // screen — the opposite of the RectTransform Z rotation the game applies.
                    GUIUtility.RotateAroundPivot(-spriteAngle, gridRect.center);
                }

                HexFootprintGUI.DrawSprite(gridRect, icon);
                GUI.matrix = previousMatrix;
            }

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

        private static Vector2 GetPreviewSize(SerializedProperty property)
            => GetPreviewSize(
                GetGridSize(property),
                property.FindPropertyRelative("_spriteAngleOffset").floatValue);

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

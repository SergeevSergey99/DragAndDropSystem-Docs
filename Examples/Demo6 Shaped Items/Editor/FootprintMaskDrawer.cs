using UDND.Core;
using UnityEditor;
using UnityEngine;

namespace UDND.Examples.ShapedItems.Editor
{
    /// <summary>
    /// Shared inspector for a footprint mask: the sheet's size and artwork corrections as ordinary
    /// fields, then a clickable grid of cells drawn over the item's icon so the footprint can be
    /// matched to the artwork.
    ///
    /// Subclasses only say how a cell is shaped and where it sits. Nothing else differs between the
    /// two lattices.
    /// </summary>
    public abstract class FootprintMaskDrawer : PropertyDrawer
    {
        protected const float CellGap = 2f;

        protected static readonly Color EmptyTint = new Color(0f, 0f, 0f, 0.55f);
        protected static readonly Color OutlineColor = new Color(0f, 0f, 0f, 0.7f);

        /// <summary>Size of one cell on screen.</summary>
        protected abstract Vector2 GetCellSize(SerializedProperty property);

        /// <summary>Size of the whole sheet, which a staggered lattice does not derive from cell counts.</summary>
        protected abstract Vector2 GetSheetSize(SerializedProperty property, int columns, int rows);

        /// <summary>Where a cell sits inside the sheet.</summary>
        protected abstract Vector2 GetCellPosition(SerializedProperty property, int column, int row);

        /// <summary>Whether the pointer is over the cell, which is not the whole rect for a hexagon.</summary>
        protected abstract bool IsPointerOverCell(SerializedProperty property, Rect cellRect, Vector2 pointer);

        /// <summary>Draws one cell. Occupied cells stay clear so the icon shows through them.</summary>
        protected abstract void DrawCell(SerializedProperty property, Rect cellRect, bool occupied);

        public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
        {
            float line = EditorGUIUtility.singleLineHeight + EditorGUIUtility.standardVerticalSpacing;
            if (!property.isExpanded)
                return line;

            float height = line;
            foreach (var name in FieldNames)
                height += FieldHeight(property, name);

            var sheet = GetSheetSize(property, Columns(property), Rows(property));
            return height + line + BandHeight(sheet) + EditorGUIUtility.standardVerticalSpacing;
        }

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            property.FindPropertyRelative("_columns").intValue = Columns(property);
            property.FindPropertyRelative("_rows").intValue = Rows(property);
            var line = new Rect(position.x, position.y, position.width, EditorGUIUtility.singleLineHeight);

            // Only the label toggles: the rest of the row belongs to whoever placed this drawer.
            property.isExpanded = EditorGUI.Foldout(
                new Rect(line.x, line.y, EditorGUIUtility.labelWidth, line.height),
                property.isExpanded, label, true);
            Advance(ref line);
            if (!property.isExpanded)
                return;

            using (new EditorGUI.IndentLevelScope())
            {
                int previousColumns = Columns(property);
                int previousRows = Rows(property);

                foreach (var name in FieldNames)
                    DrawField(ref line, property, name);

                int columns = Columns(property);
                int rows = Rows(property);
                ResizeCells(property, previousColumns, previousRows, columns, rows);

                EditorGUI.LabelField(line, "Footprint (click cells to toggle)", EditorStyles.boldLabel);
                Advance(ref line);

                DrawSheet(property, line, columns, rows);
            }
        }

        private void DrawSheet(SerializedProperty property, Rect line, int columns, int rows)
        {
            var sheet = GetSheetSize(property, columns, rows);

            // Centred in a band tall enough for the sheet turned to any angle, so the cells hold
            // still while the rotation is dialled in and only the artwork moves. Only the indent's
            // x offset is taken from IndentedRect: it also narrows the rect, which would draw the
            // icon into a smaller box than the cells it has to line up with.
            float band = BandHeight(sheet);
            var sheetRect = new Rect(
                EditorGUI.IndentedRect(line).x,
                line.y + (band - sheet.y) * 0.5f,
                sheet.x,
                sheet.y);

            DrawIcon(property, sheetRect);

            var cells = property.FindPropertyRelative("_cells");
            var cellSize = GetCellSize(property);
            var evt = Event.current;

            for (int row = 0; row < rows; row++)
            {
                for (int column = 0; column < columns; column++)
                {
                    var offset = GetCellPosition(property, column, row);
                    var cellRect = new Rect(sheetRect.x + offset.x, sheetRect.y + offset.y, cellSize.x, cellSize.y);
                    var cell = Cell(cells, row * columns + column);

                    if (cell != null &&
                        evt.type == EventType.MouseDown &&
                        evt.button == 0 &&
                        IsPointerOverCell(property, cellRect, evt.mousePosition))
                    {
                        cell.boolValue = !cell.boolValue;
                        evt.Use();
                    }

                    if (evt.type == EventType.Repaint)
                        DrawCell(property, cellRect, cell == null || cell.boolValue);
                }
            }
        }

        /// <summary>
        /// The icon with the mask's corrections applied, so the preview answers the question they
        /// exist for: does the artwork sit on the cells the item covers. IMGUI has Y pointing down,
        /// so the rotation and the vertical shift are negated against what a Y-up canvas applies.
        /// </summary>
        private void DrawIcon(SerializedProperty property, Rect sheetRect)
        {
            var icon = property.serializedObject.targetObject is ShapedItemExampleSO item ? item.Icon : null;
            if (icon == null)
                return;

            var padding = new PlacementSpritePadding(
                Relative(property, "_spritePadding", "_horizontal").vector2Value,
                Relative(property, "_spritePadding", "_vertical").vector2Value);

            var cellSize = GetCellSize(property);
            var reduction = padding.GetSizeReduction(cellSize);
            var shift = padding.GetCenterShift(cellSize);
            var iconRect = new Rect(
                sheetRect.x + shift.x + reduction.x * 0.5f,
                sheetRect.y - shift.y + reduction.y * 0.5f,
                sheetRect.width - reduction.x,
                sheetRect.height - reduction.y);

            float angle = property.FindPropertyRelative("_spriteAngle").floatValue;
            var matrix = GUI.matrix;
            if (!Mathf.Approximately(angle, 0f))
                GUIUtility.RotateAroundPivot(-angle, iconRect.center);

            HexFootprintGUI.DrawSprite(iconRect, icon);
            GUI.matrix = matrix;
        }

        /// <summary>
        /// Resizes the mask, keeping the cells whose row and column survive and switching newly
        /// exposed ones on. The previous dimensions are passed in rather than inferred from the
        /// array's length: 2x3 and 3x2 are both six cells.
        /// </summary>
        private static void ResizeCells(
            SerializedProperty property, int previousColumns, int previousRows, int columns, int rows)
        {
            var cells = property.FindPropertyRelative("_cells");
            if (cells.arraySize == columns * rows && previousColumns == columns && previousRows == rows)
                return;

            var previous = new bool[cells.arraySize];
            for (int i = 0; i < previous.Length; i++)
                previous[i] = cells.GetArrayElementAtIndex(i).boolValue;

            bool tracked = previousColumns * previousRows == previous.Length;
            cells.arraySize = columns * rows;

            for (int row = 0; row < rows; row++)
            {
                for (int column = 0; column < columns; column++)
                {
                    bool occupied = true;
                    if (tracked && row < previousRows && column < previousColumns)
                        occupied = previous[row * previousColumns + column];

                    cells.GetArrayElementAtIndex(row * columns + column).boolValue = occupied;
                }
            }
        }

        protected static float BandHeight(Vector2 sheet) => Mathf.Max(sheet.y, sheet.magnitude);

        protected static int Columns(SerializedProperty property)
            => Mathf.Max(1, property.FindPropertyRelative("_columns").intValue);

        protected static int Rows(SerializedProperty property)
            => Mathf.Max(1, property.FindPropertyRelative("_rows").intValue);

        protected virtual string[] FieldNames { get; } =
            { "_columns", "_rows", "_spriteAngle", "_spritePadding" };

        private static SerializedProperty Cell(SerializedProperty cells, int index)
            => index >= 0 && index < cells.arraySize ? cells.GetArrayElementAtIndex(index) : null;

        private static SerializedProperty Relative(SerializedProperty property, string outer, string inner)
            => property.FindPropertyRelative(outer).FindPropertyRelative(inner);

        private static float FieldHeight(SerializedProperty property, string name)
            => EditorGUI.GetPropertyHeight(property.FindPropertyRelative(name), true) +
               EditorGUIUtility.standardVerticalSpacing;

        private static void DrawField(ref Rect line, SerializedProperty property, string name)
        {
            var field = property.FindPropertyRelative(name);
            line.height = EditorGUI.GetPropertyHeight(field, true);
            EditorGUI.PropertyField(line, field, true);
            line.y += line.height + EditorGUIUtility.standardVerticalSpacing;
            line.height = EditorGUIUtility.singleLineHeight;
        }

        private static void Advance(ref Rect line)
        {
            line.y += EditorGUIUtility.singleLineHeight + EditorGUIUtility.standardVerticalSpacing;
            line.height = EditorGUIUtility.singleLineHeight;
        }
    }
}

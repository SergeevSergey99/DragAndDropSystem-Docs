using UDND.Core;
using UDND.Examples.ShapedItems;
using UnityEditor;
using UnityEngine;

namespace UDND.Examples.ShapedItems.Editor
{
    /// <summary>
    /// Inspector for <see cref="RectFootprintVariant"/>: a clickable <c>Columns x Rows</c> grid that
    /// toggles occupied cells, drawn over the item's icon so the footprint can be matched to the
    /// artwork. The grid maps 1:1 to the serialized row-major mask (top-left cell = index 0).
    ///
    /// Deliberately the square-grid twin of <see cref="HexFootprintVariantDrawer"/>: the two lattices
    /// are authored the same way, in the same list, and neither is the special one. This used to be a
    /// <c>[CustomEditor]</c> on the item, which meant the square grid was authored by one mechanism
    /// and every other lattice by another.
    /// </summary>
    [CustomPropertyDrawer(typeof(RectFootprintVariant))]
    public sealed class RectFootprintVariantDrawer : PropertyDrawer
    {
        private const float CellSize = 48f;
        private const float CellGap = 2f;

        private static readonly Color EmptyTint = new Color(0f, 0f, 0f, 0.55f);
        private static readonly Color GridLineColor = new Color(0f, 0f, 0f, 0.6f);

        private static readonly GUIContent Header = new GUIContent(
            "Square Grid Footprint",
            "Cells this item covers on a square grid, and how its artwork is drawn over them.");

        public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
        {
            float lineStep = EditorGUIUtility.singleLineHeight + EditorGUIUtility.standardVerticalSpacing;
            float height = lineStep;
            if (!property.isExpanded)
                return height;

            height += GetFieldHeight(property, "_authorsFootprint");
            // Both corrections show in either mode: artwork can need a nudge whether the footprint
            // was authored here or taken from the item's size.
            height += GetFieldHeight(property, "_spriteAngleOffset");
            height += GetFieldHeight(property, "_spritePadding");

            bool authorsFootprint = property.FindPropertyRelative("_authorsFootprint").boolValue;
            if (authorsFootprint)
            {
                height += GetFieldHeight(property, "_columns");
                height += GetFieldHeight(property, "_rows");
            }

            height += lineStep; // section label

            // The sheet is drawn in either mode — authored and clickable, or read-only for the
            // item's own size. Hiding it when the footprint is not overridden would leave no way to
            // see what the item actually covers, which is the one thing this drawer exists for.
            var sheet = authorsFootprint
                ? new Vector2Int(
                    Mathf.Max(1, property.FindPropertyRelative("_columns").intValue),
                    Mathf.Max(1, property.FindPropertyRelative("_rows").intValue))
                : GetItemSize(property);

            height += GetBandHeight(sheet) + EditorGUIUtility.standardVerticalSpacing;
            return height;
        }

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            var line = new Rect(position.x, position.y, position.width, EditorGUIUtility.singleLineHeight);

            // The variant names itself rather than echoing whatever label it was handed. In a list
            // the caller's label is a positional "Element 3", which says nothing about which lattice
            // the entry describes — the one thing worth reading at a glance.
            //
            // Only the label area toggles. The rest of this line belongs to whoever placed this
            // drawer — inside the managed-reference list that is the type field, its menu and the
            // reorder buttons, and a full-width foldout would swallow their clicks.
            property.isExpanded = EditorGUI.Foldout(
                new Rect(line.x, line.y, EditorGUIUtility.labelWidth, line.height),
                property.isExpanded,
                Header,
                true);
            AdvanceLine(ref line);
            if (!property.isExpanded)
                return;

            using (new EditorGUI.IndentLevelScope())
            {
                var authorsProp = property.FindPropertyRelative("_authorsFootprint");
                DrawField(ref line, property, "_authorsFootprint");
                DrawField(ref line, property, "_spriteAngleOffset");
                DrawField(ref line, property, "_spritePadding");

                var icon = ResolveIcon(property);

                if (!authorsProp.boolValue)
                {
                    // Read-only: the item's own Width x Height, every cell occupied.
                    var itemSize = GetItemSize(property);
                    EditorGUI.LabelField(
                        line,
                        "Derived from the item's size (read-only)",
                        EditorStyles.boldLabel);
                    AdvanceLine(ref line);

                    DrawGrid(
                        ReserveGrid(line, itemSize.x, itemSize.y),
                        itemSize.x,
                        itemSize.y,
                        null,
                        icon,
                        GetSpriteTransform(property));
                    return;
                }

                var columnsProp = property.FindPropertyRelative("_columns");
                var rowsProp = property.FindPropertyRelative("_rows");
                int previousColumns = Mathf.Max(1, columnsProp.intValue);
                int previousRows = Mathf.Max(1, rowsProp.intValue);

                DrawField(ref line, property, "_columns");
                DrawField(ref line, property, "_rows");

                int columns = Mathf.Max(1, columnsProp.intValue);
                int rows = Mathf.Max(1, rowsProp.intValue);

                var cellsProp = property.FindPropertyRelative("_cells");
                EnsureMaskSize(cellsProp, previousColumns, previousRows, columns, rows);
                property.FindPropertyRelative("_maskColumns").intValue = columns;
                property.FindPropertyRelative("_maskRows").intValue = rows;

                EditorGUI.LabelField(line, "Footprint (click cells to toggle)", EditorStyles.boldLabel);
                AdvanceLine(ref line);

                DrawGrid(
                    ReserveGrid(line, columns, rows),
                    columns,
                    rows,
                    cellsProp,
                    icon,
                    GetSpriteTransform(property));
            }
        }

        /// <summary>
        /// The box the sheet is drawn in.
        ///
        /// Only the indent's x offset is taken from <see cref="EditorGUI.IndentedRect"/>: it also
        /// shrinks the width, which would draw the icon into a narrower box than the cells it is
        /// supposed to line up with, leaving the artwork skewed against its own footprint.
        /// </summary>
        private static Rect ReserveGrid(Rect line, int columns, int rows)
        {
            var sheetSize = GetSheetSize(new Vector2Int(columns, rows));
            // Centred in a band tall enough for the sheet turned to any angle, so the cells hold
            // still while the rotation is dialled in and only the artwork moves.
            float band = GetBandHeight(new Vector2Int(columns, rows));
            return new Rect(
                EditorGUI.IndentedRect(line).x,
                line.y + (band - sheetSize.y) * 0.5f,
                sheetSize.x,
                sheetSize.y);
        }

        private static Vector2 GetSheetSize(Vector2Int sheet)
            => new Vector2(
                sheet.x * CellSize + (sheet.x - 1) * CellGap,
                sheet.y * CellSize + (sheet.y - 1) * CellGap);

        /// <summary>
        /// Tall enough for the sheet turned to any angle: the diagonal is the largest box a rotated
        /// rectangle ever sweeps, so one constant height covers every correction. Deliberately not a
        /// function of the corrections themselves, or the row would resize while they are dragged.
        /// </summary>
        private static float GetBandHeight(Vector2Int sheet)
        {
            var size = GetSheetSize(sheet);
            return Mathf.Max(size.y, size.magnitude);
        }

        /// <summary>Size of the item's own rectangle, which a non-overriding variant covers.</summary>
        private static Vector2Int GetItemSize(SerializedProperty property)
        {
            if (property.serializedObject.targetObject is ShapedItemExampleSO item)
                return item.ShapeSize;

            return Vector2Int.one;
        }

        /// <summary>
        /// Draws the sheet over the icon. A null <paramref name="cellsProp"/> means a read-only
        /// preview: every cell is occupied and clicks are ignored.
        /// </summary>
        private static void DrawGrid(
            Rect gridRect,
            int columns,
            int rows,
            SerializedProperty cellsProp,
            Sprite icon,
            PlacementSpriteTransform spriteTransform)
        {
            // Icon spans the whole bounding box so painted cells line up with the artwork, then the
            // item's own corrections move it off that box exactly as they will in the game.
            DrawCorrectedIcon(gridRect, icon, spriteTransform);

            Event evt = Event.current;

            for (int row = 0; row < rows; row++)
            {
                for (int column = 0; column < columns; column++)
                {
                    int index = row * columns + column;
                    SerializedProperty cell = cellsProp != null && index < cellsProp.arraySize
                        ? cellsProp.GetArrayElementAtIndex(index)
                        : null;

                    if (cellsProp != null && cell == null)
                        continue;

                    var cellRect = new Rect(
                        gridRect.x + column * (CellSize + CellGap),
                        gridRect.y + row * (CellSize + CellGap),
                        CellSize,
                        CellSize);

                    if (cell != null &&
                        evt.type == EventType.MouseDown &&
                        evt.button == 0 &&
                        cellRect.Contains(evt.mousePosition))
                    {
                        cell.boolValue = !cell.boolValue;
                        evt.Use();
                    }

                    if (evt.type != EventType.Repaint)
                        continue;

                    // Occupied cells stay transparent so the icon shows through. Without a mask
                    // every cell is occupied, which is exactly what the item's rectangle means.
                    if (cell != null && !cell.boolValue)
                        EditorGUI.DrawRect(cellRect, EmptyTint);

                    DrawBorder(cellRect, GridLineColor);
                }
            }
        }

        /// <summary>
        /// Draws the icon into the footprint's box with the variant's corrections applied, so the
        /// preview answers the question the corrections exist for: does the artwork sit on the cells
        /// the item actually covers.
        ///
        /// Mirrors what the placement overlay does at runtime, with one difference: IMGUI has Y
        /// pointing down, so the rotation and the vertical shift are negated against the values a
        /// Y-up canvas applies.
        /// </summary>
        private static void DrawCorrectedIcon(Rect gridRect, Sprite icon, PlacementSpriteTransform spriteTransform)
        {
            if (icon == null)
                return;

            var cellSize = new Vector2(CellSize, CellSize);
            var padding = spriteTransform.Padding;
            var reduction = padding.GetSizeReduction(cellSize);
            var shift = padding.GetCenterShift(cellSize);

            var iconRect = new Rect(
                gridRect.x + shift.x + reduction.x * 0.5f,
                gridRect.y - shift.y + reduction.y * 0.5f,
                gridRect.width - reduction.x,
                gridRect.height - reduction.y);

            var previousMatrix = GUI.matrix;
            if (!Mathf.Approximately(spriteTransform.AngleDegrees, 0f))
                GUIUtility.RotateAroundPivot(-spriteTransform.AngleDegrees, iconRect.center);

            DrawSprite(iconRect, icon);
            GUI.matrix = previousMatrix;
        }

        private static PlacementSpriteTransform GetSpriteTransform(SerializedProperty property)
            => new PlacementSpriteTransform(
                property.FindPropertyRelative("_spriteAngleOffset").floatValue,
                new PlacementSpritePadding(
                    property.FindPropertyRelative("_spritePadding")
                        .FindPropertyRelative("_horizontal").vector2Value,
                    property.FindPropertyRelative("_spritePadding")
                        .FindPropertyRelative("_vertical").vector2Value));

        private static void DrawSprite(Rect rect, Sprite sprite)
        {
            Texture texture = sprite.texture;
            if (texture == null)
                return;

            Rect spriteRect = sprite.rect;
            var uv = new Rect(
                spriteRect.x / texture.width,
                spriteRect.y / texture.height,
                spriteRect.width / texture.width,
                spriteRect.height / texture.height);

            var previousColor = GUI.color;
            GUI.color = Color.white;
            GUI.DrawTextureWithTexCoords(rect, texture, uv, true);
            GUI.color = previousColor;
        }

        private static void DrawBorder(Rect rect, Color color)
        {
            EditorGUI.DrawRect(new Rect(rect.x, rect.y, rect.width, 1f), color);
            EditorGUI.DrawRect(new Rect(rect.x, rect.yMax - 1f, rect.width, 1f), color);
            EditorGUI.DrawRect(new Rect(rect.x, rect.y, 1f, rect.height), color);
            EditorGUI.DrawRect(new Rect(rect.xMax - 1f, rect.y, 1f, rect.height), color);
        }

        private static Sprite ResolveIcon(SerializedProperty property)
            => property.serializedObject.targetObject is ShapedItemExampleSO item ? item.Icon : null;

        /// <summary>
        /// Keeps the serialized mask sized to Columns x Rows, preserving the cells whose row and
        /// column survive the resize. The previous dimensions are read from the variant rather than
        /// inferred from the array's length: 2x3 and 3x2 are both six cells.
        /// </summary>
        private static void EnsureMaskSize(
            SerializedProperty cellsProp,
            int previousColumns,
            int previousRows,
            int columns,
            int rows)
        {
            if (cellsProp.arraySize == columns * rows &&
                previousColumns == columns &&
                previousRows == rows)
                return;

            var previousCells = new bool[cellsProp.arraySize];
            for (int i = 0; i < previousCells.Length; i++)
                previousCells[i] = cellsProp.GetArrayElementAtIndex(i).boolValue;

            bool tracked = previousColumns * previousRows == previousCells.Length;
            var resized = CellMaskUtility.Resize(
                previousCells,
                tracked ? previousColumns : 0,
                tracked ? previousRows : 0,
                columns,
                rows);

            cellsProp.arraySize = resized.Length;
            for (int i = 0; i < resized.Length; i++)
                cellsProp.GetArrayElementAtIndex(i).boolValue = resized[i];
        }

        private static void DrawField(ref Rect line, SerializedProperty property, string relativeName)
        {
            var field = property.FindPropertyRelative(relativeName);
            line.height = EditorGUI.GetPropertyHeight(field, true);
            EditorGUI.PropertyField(line, field, true);
            line.y += line.height + EditorGUIUtility.standardVerticalSpacing;
            line.height = EditorGUIUtility.singleLineHeight;
        }

        private static float GetFieldHeight(SerializedProperty property, string relativeName)
            => EditorGUI.GetPropertyHeight(property.FindPropertyRelative(relativeName), true) +
               EditorGUIUtility.standardVerticalSpacing;

        private static void AdvanceLine(ref Rect line)
        {
            line.y += EditorGUIUtility.singleLineHeight + EditorGUIUtility.standardVerticalSpacing;
            line.height = EditorGUIUtility.singleLineHeight;
        }
    }
}

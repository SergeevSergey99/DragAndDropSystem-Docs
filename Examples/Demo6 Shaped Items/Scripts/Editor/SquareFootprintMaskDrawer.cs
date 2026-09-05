using UnityEditor;
using UnityEngine;

namespace UDND.Examples.ShapedItems.Editor
{
    /// <summary>Square-grid footprint sheet: cells in plain rows and columns.</summary>
    [CustomPropertyDrawer(typeof(SquareFootprintMask))]
    public sealed class SquareFootprintMaskDrawer : FootprintMaskDrawer
    {
        private const float Side = 48f;

        protected override Vector2 GetCellSize(SerializedProperty property) => new Vector2(Side, Side);

        protected override Vector2 GetSheetSize(SerializedProperty property, int columns, int rows)
            => new Vector2(
                columns * Side + (columns - 1) * CellGap,
                rows * Side + (rows - 1) * CellGap);

        protected override Vector2 GetCellPosition(SerializedProperty property, int column, int row)
            => new Vector2(column * (Side + CellGap), row * (Side + CellGap));

        protected override bool IsPointerOverCell(SerializedProperty property, Rect cellRect, Vector2 pointer)
            => cellRect.Contains(pointer);

        protected override void DrawCell(SerializedProperty property, Rect cellRect, bool occupied)
        {
            if (!occupied)
                EditorGUI.DrawRect(cellRect, EmptyTint);

            DrawBorder(cellRect, OutlineColor);
        }

        private static void DrawBorder(Rect rect, Color color)
        {
            EditorGUI.DrawRect(new Rect(rect.x, rect.y, rect.width, 1f), color);
            EditorGUI.DrawRect(new Rect(rect.x, rect.yMax - 1f, rect.width, 1f), color);
            EditorGUI.DrawRect(new Rect(rect.x, rect.y, 1f, rect.height), color);
            EditorGUI.DrawRect(new Rect(rect.xMax - 1f, rect.y, 1f, rect.height), color);
        }
    }
}

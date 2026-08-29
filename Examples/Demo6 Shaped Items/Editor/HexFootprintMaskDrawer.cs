using UDND.Core;
using UnityEditor;
using UnityEngine;

namespace UDND.Examples.ShapedItems.Editor
{
    /// <summary>
    /// Hex-grid footprint sheet: interlocking hexagons in staggered lines, laid out by the same
    /// helper the runtime layout component uses, so what is drawn here is what the inventory places.
    /// </summary>
    [CustomPropertyDrawer(typeof(HexFootprintMask))]
    public sealed class HexFootprintMaskDrawer : FootprintMaskDrawer
    {
        private const float PointyWidth = 46f;

        // The staggering decides which cells are neighbours, so it is authored with the sheet.
        protected override string[] FieldNames { get; } =
            { "_columns", "_rows", "_sheetLayout", "_spriteAngle", "_spritePadding" };

        protected override Vector2 GetCellSize(SerializedProperty property) => CellSizeFor(Layout(property));

        protected override Vector2 GetSheetSize(SerializedProperty property, int columns, int rows)
        {
            var layout = Layout(property);
            return HexCoordinateUtility.GetGridSize(
                layout, columns, rows, CellSizeFor(layout), new Vector2(CellGap, CellGap));
        }

        protected override Vector2 GetCellPosition(SerializedProperty property, int column, int row)
        {
            var layout = Layout(property);
            var step = HexCoordinateUtility.GetCellStep(
                layout, CellSizeFor(layout), new Vector2(CellGap, CellGap));
            return HexCoordinateUtility.GetCellPosition(new Vector2Int(column, row), layout, step);
        }

        protected override bool IsPointerOverCell(SerializedProperty property, Rect cellRect, Vector2 pointer)
            => HexFootprintGUI.ContainsPoint(cellRect, Layout(property), pointer);

        protected override void DrawCell(SerializedProperty property, Rect cellRect, bool occupied)
        {
            var layout = Layout(property);
            if (!occupied)
                HexFootprintGUI.DrawHex(cellRect, layout, EmptyTint);

            HexFootprintGUI.DrawHexOutline(cellRect, layout, OutlineColor);
        }

        private static HexOffsetLayout Layout(SerializedProperty property)
            => (HexOffsetLayout)property.FindPropertyRelative("_sheetLayout").enumValueIndex;

        /// <summary>A pointy-top hex is taller than wide; a flat-top one is the other way round.</summary>
        private static Vector2 CellSizeFor(HexOffsetLayout layout)
            => HexCoordinateUtility.IsPointyTop(layout)
                ? new Vector2(PointyWidth, PointyWidth * 2f / Mathf.Sqrt(3f))
                : new Vector2(PointyWidth * 2f / Mathf.Sqrt(3f), PointyWidth);
    }
}

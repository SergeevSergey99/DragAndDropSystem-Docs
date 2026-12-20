using NUnit.Framework;
using UDND.Core;
using UDND.UI;
using UnityEngine;
using UnityEngine.UI;

namespace UDND.Tests.UI
{
    public class HexGridLayoutGroupTests
    {
        private const int Columns = 3;
        private const float Tolerance = 0.001f;

        private GameObject _gridObject;
        private HexGridLayoutGroup _grid;

        [SetUp]
        public void SetUp()
        {
            _gridObject = new GameObject("HexGrid", typeof(RectTransform));
            _grid = _gridObject.AddComponent<HexGridLayoutGroup>();
            _grid.CellSize = new Vector2(80f, 92f);
            _grid.Spacing = new Vector2(4f, 2f);
            _grid.Columns = Columns;
            _grid.padding = new RectOffset(5, 7, 11, 13);
            _grid.childAlignment = TextAnchor.UpperLeft;
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_gridObject);
        }

        [TestCase(HexOffsetLayout.OddRow)]
        [TestCase(HexOffsetLayout.EvenRow)]
        [TestCase(HexOffsetLayout.OddColumn)]
        [TestCase(HexOffsetLayout.EvenColumn)]
        public void LayoutInput_IsGridSizePlusPadding(HexOffsetLayout layout)
        {
            _grid.OffsetLayout = layout;
            AddCells(7);
            Rebuild();

            var gridSize = HexCoordinateUtility.GetGridSize(layout, Columns, 3, _grid.CellSize, _grid.Spacing);
            float width = gridSize.x + _grid.padding.horizontal;
            float height = gridSize.y + _grid.padding.vertical;

            Assert.AreEqual(width, _grid.minWidth, Tolerance);
            Assert.AreEqual(width, _grid.preferredWidth, Tolerance);
            Assert.AreEqual(-1f, _grid.flexibleWidth);
            Assert.AreEqual(height, _grid.minHeight, Tolerance);
            Assert.AreEqual(height, _grid.preferredHeight, Tolerance);
            Assert.AreEqual(-1f, _grid.flexibleHeight);
        }

        [Test]
        public void LayoutInput_WithoutChildren_IsPaddingOnly()
        {
            Rebuild();

            Assert.AreEqual(_grid.padding.horizontal, _grid.preferredWidth, Tolerance);
            Assert.AreEqual(_grid.padding.vertical, _grid.preferredHeight, Tolerance);
        }

#if UDND_UGUI_LAYOUT_MAX_SIZE
        [Test]
        public void LayoutInput_LeavesMaxSizeUnbounded()
        {
            AddCells(4);
            Rebuild();

            Assert.AreEqual(LayoutUtility.DefaultMaxSize, _grid.maxWidth);
            Assert.AreEqual(LayoutUtility.DefaultMaxSize, _grid.maxHeight);
        }
#endif

        [TestCase(HexOffsetLayout.OddRow)]
        [TestCase(HexOffsetLayout.EvenRow)]
        [TestCase(HexOffsetLayout.OddColumn)]
        [TestCase(HexOffsetLayout.EvenColumn)]
        public void Children_AreDrivenToTheirHexCells(HexOffsetLayout layout)
        {
            _grid.OffsetLayout = layout;
            var cells = AddCells(5);
            Rebuild();

            var cellSize = _grid.CellSize;
            var step = HexCoordinateUtility.GetCellStep(layout, cellSize, _grid.Spacing);
            for (int i = 0; i < cells.Length; i++)
            {
                var corner = HexCoordinateUtility.GetCellPosition(new Vector2Int(i % Columns, i / Columns), layout, step);
                var cell = cells[i];
                var expected = new Vector2(
                    _grid.padding.left + corner.x + cellSize.x * cell.pivot.x,
                    -(_grid.padding.top + corner.y) - cellSize.y * (1f - cell.pivot.y));

                Assert.AreEqual(cellSize.x, cell.sizeDelta.x, Tolerance, $"cell {i} width");
                Assert.AreEqual(cellSize.y, cell.sizeDelta.y, Tolerance, $"cell {i} height");
                Assert.AreEqual(expected.x, cell.anchoredPosition.x, Tolerance, $"cell {i} x");
                Assert.AreEqual(expected.y, cell.anchoredPosition.y, Tolerance, $"cell {i} y");
            }
        }

        private RectTransform[] AddCells(int count)
        {
            var cells = new RectTransform[count];
            for (int i = 0; i < count; i++)
            {
                var cell = new GameObject($"Cell {i}", typeof(RectTransform));
                cell.transform.SetParent(_gridObject.transform, false);
                cells[i] = (RectTransform)cell.transform;
            }

            return cells;
        }

        private void Rebuild()
        {
            LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)_gridObject.transform);
        }
    }
}

using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UDND.Interaction;
using UDND.Inventories;
using UDND.Slots;

namespace UDND.Tests.Core
{
    /// <summary>
    /// A slot inside a ScrollRect: uGUI hands the drag gesture to the nearest IDragHandler above the
    /// pressed object, so the slot has to be that handler, or the scroll view takes every item drag.
    /// A gesture that picks nothing up still reaches the parent, so the list stays scrollable by dragging.
    /// </summary>
    [TestFixture]
    public class SlotInputAdapterDragTests
    {
        private GameObject _eventSystemObject;
        private GameObject _routerObject;
        private UniversalInventory _inventory;
        private RecordingDragHandler _parent;

        [SetUp]
        public void SetUp()
        {
            _eventSystemObject = new GameObject("EventSystem");
            _eventSystemObject.AddComponent<EventSystem>();
            _routerObject = new GameObject("InputEventRouter");
            _routerObject.AddComponent<InputEventRouter>();

            _inventory = new InventoryBuilder()
                .WithStrategy(new UniqueItemStrategy())
                .WithFixedSlots(2)
                .WithName("ScrolledInventory")
                .Build();
            _parent = _inventory.SlotContainer.gameObject.AddComponent<RecordingDragHandler>();
        }

        [TearDown]
        public void TearDown()
        {
            if (DragAndDropManager.IsInstanceExist)
            {
                if (DragAndDropManager.Instance.IsDragging)
                    DragAndDropManager.Instance.CancelDrag();
                Object.DestroyImmediate(DragAndDropManager.Instance.gameObject);
            }
            InventoryBuilder.Destroy(_inventory);
            if (_routerObject != null)
                Object.DestroyImmediate(_routerObject);
            if (_eventSystemObject != null)
                Object.DestroyImmediate(_eventSystemObject);
        }

        [Test]
        public void SlotIsItsOwnDragHandler()
        {
            var adapter = AddInputAdapter(_inventory.GetSlot(0));

            Assert.AreSame(
                adapter.gameObject,
                ExecuteEvents.GetEventHandler<IDragHandler>(adapter.gameObject),
                "uGUI would hand the slot's drag to the ScrollRect above it.");
        }

        [Test]
        public void DragThatPicksNothingUp_IsForwardedToParent()
        {
            var adapter = AddInputAdapter(_inventory.GetSlot(0));
            var eventData = LeftButton();

            adapter.OnInitializePotentialDrag(eventData);
            adapter.OnBeginDrag(eventData);
            adapter.OnDrag(eventData);
            adapter.OnDrag(eventData);
            adapter.OnEndDrag(eventData);

            Assert.AreEqual(1, _parent.Initialized);
            Assert.AreEqual(1, _parent.Began);
            Assert.AreEqual(2, _parent.Dragged);
            Assert.AreEqual(1, _parent.Ended);
        }

        [Test]
        public void DragOfPickedUpItem_StaysWithSlot()
        {
            var slot = _inventory.GetSlot(0);
            slot.SetStack(ItemStackBuilder.Unique(1, "gem"));
            var adapter = AddInputAdapter(slot);
            var eventData = LeftButton();
            Assert.IsTrue(DragAndDropManager.AutoCreateInstance.StartDrag(slot), "the item is picked up before the gesture moves, as with press-and-hold");

            adapter.OnBeginDrag(eventData);
            adapter.OnDrag(eventData);
            adapter.OnEndDrag(eventData);

            Assert.AreEqual(0, _parent.Began);
            Assert.AreEqual(0, _parent.Dragged);
            Assert.AreEqual(0, _parent.Ended);
        }

        private static PointerEventData LeftButton() =>
            new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left };

        private static SlotInputAdapter AddInputAdapter(BaseSlot slot)
        {
            var adapter = slot.gameObject.AddComponent<SlotInputAdapter>();
            typeof(SlotInputAdapter)
                .GetField("baseSlot", BindingFlags.Instance | BindingFlags.NonPublic)
                ?.SetValue(adapter, slot);
            return adapter;
        }

        private sealed class RecordingDragHandler : MonoBehaviour,
            IInitializePotentialDragHandler, IBeginDragHandler, IDragHandler, IEndDragHandler
        {
            public int Initialized, Began, Dragged, Ended;

            public void OnInitializePotentialDrag(PointerEventData eventData) => Initialized++;
            public void OnBeginDrag(PointerEventData eventData) => Began++;
            public void OnDrag(PointerEventData eventData) => Dragged++;
            public void OnEndDrag(PointerEventData eventData) => Ended++;
        }
    }
}

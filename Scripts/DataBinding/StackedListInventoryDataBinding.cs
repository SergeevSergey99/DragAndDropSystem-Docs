using System;
using System.Collections.Generic;
using UDND.Core;

namespace UDND.DataBinding
{
    /// <summary>
    /// One entry of a quantity-aware data list: an item together with how many copies of it are stored.
    /// An entry can be described either by a single item plus a count (homogeneous stack) or by the
    /// full list of item instances, so stacks made of distinct instances (items carrying per-instance
    /// state) are preserved without data loss.
    /// </summary>
    public readonly struct StackedItemData<TData>
    {
        private readonly IReadOnlyList<TData> _items;

        /// <summary>
        /// Entry made of distinct item instances. Preserves every instance in the stack.
        /// </summary>
        public StackedItemData(IReadOnlyList<TData> items)
        {
            _items = items;
        }

        /// <summary>
        /// Convenience for homogeneous entries: a single item repeated <paramref name="count"/> times.
        /// Use the list constructor when each item instance must be preserved individually.
        /// </summary>
        public StackedItemData(TData item, int count = 1)
        {
            var items = new TData[Math.Max(0, count)];
            for (int i = 0; i < items.Length; i++)
                items[i] = item;

            _items = items;
        }

        /// <summary>All item instances stored in this entry.</summary>
        public IReadOnlyList<TData> Items => _items ?? Array.Empty<TData>();

        /// <summary>First item instance, for single-item entries.</summary>
        public TData Item => Items.Count > 0 ? Items[0] : default;

        /// <summary>Number of item instances in this entry.</summary>
        public int Count => Items.Count;
    }

    /// <summary>
    /// Template DataBinding for list-based inventories whose data stores an amount per entry
    /// (for example, a List&lt;struct { ItemSO Item; int Count; }&gt;) instead of one element per item.
    /// Same role as <see cref="ListInventoryDataBinding{TData,TAdapter}"/>, but stack-aware:
    /// entries are expanded into a single UI stack on reload, and add/remove callbacks receive the
    /// whole moved stack at once, so the amount is simply <c>adapters.Count</c>.
    ///
    /// Automatically handles ReloadUI, OnItemAdded, and OnItemRemoved.
    /// Derived classes only need to implement 4 primitive methods.
    ///
    /// TData is the data item type (for example, ItemSO or ItemModel)
    /// TAdapter is the adapter type implementing IItemAdapter (for example, ItemAdapterSoAdapter)
    ///
    /// Usage example:
    /// <code>
    /// public class MyBinding : StackedListInventoryDataBinding&lt;ItemSO, ItemAdapterSoAdapter&gt;
    /// {
    ///     [SerializeField] private List&lt;ItemEntry&gt; _entries; // ItemEntry { ItemSO Item; int Count; }
    ///
    ///     protected override IEnumerable&lt;StackedItemData&lt;ItemSO&gt;&gt; GetStacks()
    ///     {
    ///         foreach (var entry in _entries)
    ///             yield return new StackedItemData&lt;ItemSO&gt;(entry.Item, entry.Count);
    ///     }
    ///
    ///     protected override ItemAdapterSoAdapter CreateAdapter(ItemSO item) => new(item);
    ///     protected override void AddToData(IReadOnlyList&lt;ItemAdapterSoAdapter&gt; adapters)
    ///         => _data.AddItem(adapters[0].item, adapters.Count);
    ///     protected override void RemoveFromData(IReadOnlyList&lt;ItemAdapterSoAdapter&gt; adapters)
    ///         => _data.RemoveItem(adapters[0].item, adapters.Count);
    /// }
    /// </code>
    /// </summary>
    public abstract class StackedListInventoryDataBinding<TData, TAdapter> : InventoryDataBindingBase
        where TAdapter : class, IItemAdapter
    {
        /// <summary>
        /// Get the current data entries for display in the UI.
        /// Each entry becomes one stack (it may spill into several slots when the entry
        /// exceeds the inventory max stack size).
        /// May return null, in which case the UI stays empty.
        /// </summary>
        protected abstract IEnumerable<StackedItemData<TData>> GetStacks();

        /// <summary>
        /// Create an adapter (IItemAdapter) from a data item.
        /// Called once per item instance when data is loaded into the UI (ReloadUI),
        /// so every element of a stack gets its own adapter instance.
        /// </summary>
        protected abstract TAdapter CreateAdapter(TData item);

        /// <summary>
        /// Add items to the external data source.
        /// Called once per stack added to the UI via drag&amp;drop.
        /// The list contains every adapter in the added stack, so the amount is adapters.Count.
        /// </summary>
        protected abstract void AddToData(IReadOnlyList<TAdapter> adapters);

        /// <summary>
        /// Remove items from the external data source.
        /// Called once per stack removed from the UI via drag&amp;drop.
        /// The list contains every adapter in the removed stack, so the amount is adapters.Count.
        /// </summary>
        protected abstract void RemoveFromData(IReadOnlyList<TAdapter> adapters);

        protected override void OnReloadUI()
        {
            var entries = GetStacks();
            if (entries == null) return;

            foreach (var entry in entries)
            {
                var items = entry.Items;
                if (items.Count == 0) continue;

                var adapters = new List<IItemAdapter>(items.Count);
                foreach (var item in items)
                {
                    if (item == null) continue;

                    var adapter = CreateAdapter(item);
                    if (adapter != null)
                        adapters.Add(adapter);
                }

                if (adapters.Count == 0) continue;

                AddToUIQuiet(adapters);
            }
        }

        protected override void OnItemAddedToUI(InventoryItemEventContext context)
        {
            var adapters = CollectAdapters(context?.Stack);
            if (adapters.Count == 0) return;

            AddToData(adapters);
        }

        protected override void OnItemRemovedFromUI(InventoryItemEventContext context)
        {
            var adapters = CollectAdapters(context?.Stack);
            if (adapters.Count == 0) return;

            RemoveFromData(adapters);
        }

        private static List<TAdapter> CollectAdapters(ItemStack stack)
        {
            var result = new List<TAdapter>();
            if (stack?.Adapters == null)
                return result;

            for (int i = 0; i < stack.Adapters.Count; i++)
            {
                if (stack.Adapters[i] is TAdapter adapter)
                    result.Add(adapter);
            }

            return result;
        }
    }
}

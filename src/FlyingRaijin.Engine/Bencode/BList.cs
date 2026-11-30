using System.Collections;
using System.Collections.Generic;
namespace FlyingRaijin.Bencode
{
    public sealed class BList : BValue, IReadOnlyList<BValue>
    {
        private readonly List<BValue> _items;
        internal BList(List<BValue> items) { _items = items; }
        public int Count => _items.Count;
        public BValue this[int index] => _items[index];
        public IEnumerator<BValue> GetEnumerator() { return _items.GetEnumerator(); }
        IEnumerator IEnumerable.GetEnumerator() { return GetEnumerator(); }
    }
}
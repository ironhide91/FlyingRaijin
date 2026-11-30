using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
namespace FlyingRaijin.Bencode;

public sealed class BDictionary : BValue, IReadOnlyCollection<KeyValuePair<BString, BValue>>
{
    private readonly List<KeyValuePair<BString, BValue>> _entries;
    internal BDictionary(List<KeyValuePair<BString, BValue>> entries) { _entries = entries; }
    public int Count => _entries.Count;
    public BValue this[string key]
    {
        get
        {
            if (!TryGetValue(key, out BValue value)) { throw new KeyNotFoundException(key); }
            return value;
        }
    }
    public bool TryGetValue(string key, out BValue value)
    {
        if (key == null) { throw new ArgumentNullException(nameof(key)); }
        int maxBytes = Encoding.UTF8.GetMaxByteCount(key.Length);
        Span<byte> buffer = maxBytes <= 256 ? stackalloc byte[maxBytes] : new byte[maxBytes];
        ReadOnlySpan<byte> bytes = buffer.Slice(0, Encoding.UTF8.GetBytes(key, buffer));
        for (int i = 0; i < _entries.Count; i++)
        {
            if (_entries[i].Key.Bytes.Span.SequenceEqual(bytes))
            {
                value = _entries[i].Value;
                return true;
            }
        }
        value = null;
        return false;
    }
    public IEnumerator<KeyValuePair<BString, BValue>> GetEnumerator() { return _entries.GetEnumerator(); }
    IEnumerator IEnumerable.GetEnumerator() { return GetEnumerator(); }
}
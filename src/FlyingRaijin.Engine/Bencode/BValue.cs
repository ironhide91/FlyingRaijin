using System;
using System.Text;
namespace FlyingRaijin.Bencode
{
    public abstract class BValue { }
    public sealed class BInteger : BValue
    {
        public BInteger(long value) { Value = value; }
        public long Value { get; }
    }
    public sealed class BString : BValue
    {
        private readonly ReadOnlyMemory<byte> _bytes;
        internal BString(ReadOnlyMemory<byte> bytes) { _bytes = bytes; }
        public ReadOnlyMemory<byte> Bytes => _bytes;
        public string GetString(Encoding encoding)
        {
            if (encoding == null) { throw new ArgumentNullException(nameof(encoding)); }
            return encoding.GetString(_bytes.Span);
        }
        public string Utf8String => Encoding.UTF8.GetString(_bytes.Span);
    }
}
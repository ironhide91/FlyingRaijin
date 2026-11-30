using System;
using System.Security.Cryptography;
namespace FlyingRaijin.Bencode
{
    public sealed class BencodeDocument
    {
        private readonly byte[] _buffer;
        internal BencodeDocument(byte[] buffer, BValue root, int infoOffset, int infoLength)
        {
            _buffer = buffer;
            Root = root;
            InfoOffset = infoOffset;
            InfoLength = infoLength;
        }
        public BValue Root { get; }
        public int InfoOffset { get; }
        public int InfoLength { get; }
        public bool HasInfoDictionary => InfoOffset >= 0;
        public ReadOnlyMemory<byte> GetEncodedInfoDictionary()
        {
            if (!HasInfoDictionary) { throw new InvalidOperationException("The document does not contain an info dictionary."); }
            return new ReadOnlyMemory<byte>(_buffer, InfoOffset, InfoLength);
        }
        public byte[] ComputeInfoHash() { return SHA1.HashData(GetEncodedInfoDictionary().Span); }
    }
}
using System;
namespace FlyingRaijin.Bencode
{
    public sealed class BencodeParseException : FormatException
    {
        public BencodeParseException(string message, int offset) : base(message + " (offset " + offset + ").")
        {
            Offset = offset;
        }
        public int Offset { get; }
    }
}
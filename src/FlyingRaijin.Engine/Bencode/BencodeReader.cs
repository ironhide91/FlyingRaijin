using System;
using System.Buffers.Text;
using System.Collections.Generic;
namespace FlyingRaijin.Bencode
{
    public static class BencodeReader
    {
        public static BencodeDocument Parse(ReadOnlyMemory<byte> data)
        {
            if (data.Length == 0) { throw new BencodeParseException("Input is empty", 0); }
            byte[] buffer = data.ToArray();
            Parser parser = new Parser(buffer);
            BValue root = parser.ParseValue();
            if (parser.Position != buffer.Length) { throw new BencodeParseException("Trailing data after the root value", parser.Position); }
            return new BencodeDocument(buffer, root, parser.InfoOffset, parser.InfoLength);
        }

        public static bool TryParse(ReadOnlyMemory<byte> data, out BencodeDocument document, out BencodeParseException error)
        {
            try
            {
                document = Parse(data);
                error = null;
                return true;
            }
            catch (BencodeParseException exception)
            {
                document = null;
                error = exception;
                return false;
            }
        }

        private sealed class Parser
        {
            private readonly byte[] _data;

            public Parser(byte[] data)
            {
                _data = data;
            }

            public int Position { get; private set; }
            public int InfoOffset { get; private set; } = -1;
            public int InfoLength { get; private set; }

            public BValue ParseValue()
            {
                if (Position >= _data.Length) { throw Error("Unexpected end of input"); }
                byte token = _data[Position];
                if (token == (byte)'i') { return ParseInteger(); }
                if (token == (byte)'l') { return ParseList(); }
                if (token == (byte)'d') { return ParseDictionary(); }
                if (token >= (byte)'0' && token <= (byte)'9') { return ParseString(); }
                throw Error("Unexpected token");
            }

            private BInteger ParseInteger()
            {
                Position++;
                int start = Position;
                while (Position < _data.Length && _data[Position] != (byte)'e') { Position++; }
                if (Position >= _data.Length || Position == start) { throw Error("Invalid integer"); }
                int length = Position - start;
                bool negative = _data[start] == (byte)'-';
                int digitStart = negative ? start + 1 : start;
                if (digitStart == Position || (Position - digitStart > 1 && _data[digitStart] == (byte)'0') ||
                    (negative && Position - digitStart == 1 && _data[digitStart] == (byte)'0'))
                {
                    throw new BencodeParseException("Non-canonical integer", start);
                }
                for (int i = digitStart; i < Position; i++)
                {
                    if (_data[i] < (byte)'0' || _data[i] > (byte)'9') { throw new BencodeParseException("Invalid integer digit", i); }
                }
                if (!Utf8Parser.TryParse(_data.AsSpan(start, length), out long value, out int consumed) || consumed != length)
                {
                    throw new BencodeParseException("Integer is outside Int64 range", start);
                }
                Position++;
                return new BInteger(value);
            }

            private BString ParseString()
            {
                int start = Position;
                long length = 0;
                while (Position < _data.Length && _data[Position] != (byte)':')
                {
                    byte digit = _data[Position];
                    if (digit < (byte)'0' || digit > (byte)'9') { throw Error("Invalid string length"); }
                    if (Position > start && _data[start] == (byte)'0') { throw new BencodeParseException("Non-canonical string length", start); }
                    length = (length * 10) + digit - (byte)'0';
                    if (length > int.MaxValue) { throw new BencodeParseException("String length is too large", start); }
                    Position++;
                }
                if (Position >= _data.Length || Position == start) { throw Error("Invalid string length"); }
                Position++;
                if (length > _data.Length - Position) { throw Error("String extends beyond end of input"); }
                ReadOnlyMemory<byte> bytes = new ReadOnlyMemory<byte>(_data, Position, (int)length);
                Position += (int)length;
                return new BString(bytes);
            }

            private BList ParseList()
            {
                Position++;
                List<BValue> items = new List<BValue>();
                while (true)
                {
                    if (Position >= _data.Length) { throw Error("Unterminated list"); }
                    if (_data[Position] == (byte)'e')
                    {
                        Position++;
                        return new BList(items);
                    }
                    items.Add(ParseValue());
                }
            }

            private BDictionary ParseDictionary()
            {
                Position++;
                List<KeyValuePair<BString, BValue>> entries = new List<KeyValuePair<BString, BValue>>();
                while (true)
                {
                    if (Position >= _data.Length) { throw Error("Unterminated dictionary"); }
                    if (_data[Position] == (byte)'e')
                    {
                        Position++;
                        return new BDictionary(entries);
                    }
                    if (_data[Position] < (byte)'0' || _data[Position] > (byte)'9') { throw Error("Dictionary key must be a byte string"); }
                    BString key = ParseString();
                    bool infoKey = key.Bytes.Span.SequenceEqual("info"u8);
                    int valueStart = Position;
                    BValue value = ParseValue();
                    if (infoKey && value is BDictionary && InfoOffset < 0)
                    {
                        InfoOffset = valueStart;
                        InfoLength = Position - valueStart;
                    }
                    entries.Add(new KeyValuePair<BString, BValue>(key, value));
                }
            }

            private BencodeParseException Error(string message)
            {
                return new BencodeParseException(message, Position);
            }
        }
    }
}
